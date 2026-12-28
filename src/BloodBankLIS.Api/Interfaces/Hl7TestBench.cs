using BloodBankLIS.Domain.Audit;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Interfaces;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.HL7.Messaging;
using BloodBankLIS.HL7.Parsing;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Api.Interfaces;

public sealed record TryHl7Request(string? Message, long? EndpointId);

/// <param name="Action">Add, Change, or Remove.</param>
public sealed record Hl7TrialChange(string Record, string Action, IReadOnlyList<FieldDifference> Differences);

/// <param name="AlreadyReceived">A message with this control id was applied before, so a real one would be acknowledged and skipped.</param>
public sealed record Hl7TrialDto(bool Accepted, string? Problem, string Ack, string? MessageType, string? Connection, bool AlreadyReceived, IReadOnlyList<Hl7ReadField> Fields, IReadOnlyList<Hl7TrialChange> Changes);

/// <summary>
/// Runs a message through the same code a real one takes, inside a transaction that is always rolled back. It says what
/// would happen and leaves nothing behind: no patient, order, log row, error, or audit row.
/// </summary>
public sealed class Hl7TestBench(IServiceScopeFactory scopes)
{
    public const int MaxLength = 200_000;

    public async Task<Hl7TrialDto> TryAsync(TryHl7Request request, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BloodBankDbContext>();
        var processor = scope.ServiceProvider.GetRequiredService<Hl7InboundProcessor>();
        await using var work = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var raw = request.Message ?? string.Empty;
            IReadOnlyList<Hl7ReadField> fields = [];
            string? connection = null;
            var seen = false;
            if (Hl7Parser.TryParse(raw, out var message, out _))
            {
                (var endpointId, fields) = await processor.ReadFieldsAsync(message!, request.EndpointId, ct);
                connection = endpointId is long id ? await db.Set<InterfaceEndpoint>().Where(e => e.Id == id).Select(e => e.Name).FirstOrDefaultAsync(ct) : null;
                seen = await db.Hl7Messages.AnyAsync(m => m.MessageControlId == message!.MessageControlId && m.Direction == Hl7Direction.Inbound && (m.Status == Hl7MessageStatus.Processed || m.Status == Hl7MessageStatus.Acked), ct);
            }

            var last = await db.AuditEvents.MaxAsync(a => (long?)a.Id, ct) ?? 0;
            Hl7ProcessResult outcome;
            try
            {
                // Tried like a replay, so a control id that was used before is still worked through.
                outcome = await processor.ProcessAsync(raw, request.EndpointId, isReplay: true, ct);
            }
            catch (DbUpdateException ex)
            {
                return new Hl7TrialDto(false, "The record could not be saved. " + (ex.InnerException?.Message ?? ex.Message), string.Empty, message?.MessageType, connection, seen, fields, []);
            }

            var changes = await db.AuditEvents.AsNoTracking()
                .Where(a => a.Id > last && (a.EventType == AuditEventType.Create || a.EventType == AuditEventType.Update || a.EventType == AuditEventType.Delete)
                    && a.EntityType != nameof(Hl7MessageLog) && a.EntityType != nameof(InterfaceErrorQueueItem))
                .OrderBy(a => a.Id).ToListAsync(ct);
            return new Hl7TrialDto(outcome.Accepted, outcome.Accepted ? null : outcome.Log.ErrorDetail, outcome.AckMessage, message is null ? null : $"{message.MessageType}^{message.TriggerEvent}", connection, seen, fields,
                outcome.Accepted ? changes.Select(a => new Hl7TrialChange(HeldChangeRule.Label(a.EntityType), a.EventType switch { AuditEventType.Create => "Add", AuditEventType.Update => "Change", _ => "Remove" }, Differences(a))).Where(c => c.Differences.Count > 0).ToList() : []);
        }
        finally
        {
            await work.RollbackAsync(CancellationToken.None);
        }
    }

    private static List<FieldDifference> Differences(AuditEvent a) =>
        HeldChangeRule.Compare(a.OldValueJson, a.NewValueJson).Where(d => !d.Field.EndsWith("Id", StringComparison.Ordinal) && d.Field is not ("RowVersion" or "Id"))
            .Select(d => d with { Field = HeldChangeRule.Label(d.Field) }).ToList();
}
