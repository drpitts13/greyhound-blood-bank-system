using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.HL7.Messaging;

/// <summary>How each outbound connection is doing, and a way to put stopped messages back in the queue.</summary>
public sealed class InterfaceHealthService(
    IRepository<Hl7MessageLog> logs, IRepository<InterfaceEndpoint> endpoints, IRepository<InterfaceErrorQueueItem> errors, FacilityPolicyService policy, IAuditWriter audit, IUnitOfWork unitOfWork, IClock clock) : IInterfaceHealth
{
    public async Task<IReadOnlyList<InterfaceProblem>> ListProblemsAsync(CancellationToken ct = default) =>
        (await GetAsync(ct)).Where(h => h.Problem is not null).Select(h => new InterfaceProblem(h.EndpointId, h.Name, h.Problem!)).ToList();

    public async Task<IReadOnlyList<InterfaceHealthDto>> GetAsync(CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var dayAgo = now.AddDays(-1);
        var alertAfter = await policy.GetInterfaceQueueAlertMinutesAsync(ct);
        var all = (await endpoints.ListAsync(e => e.Direction == Hl7Direction.Outbound, ct)).ToDictionary(e => e.Id);
        var open = await logs.ListAsync(m => m.Direction == Hl7Direction.Outbound && (m.Status == Hl7MessageStatus.Received || m.Status == Hl7MessageStatus.Sending || m.Status == Hl7MessageStatus.Errored || m.Status == Hl7MessageStatus.Nacked), ct);
        var recent = await logs.ListAsync(m => m.Direction == Hl7Direction.Outbound && m.Status == Hl7MessageStatus.Acked && m.ProcessedUtc >= dayAgo, ct);
        var openIds = open.Select(m => m.Id).ToList();
        var next = (await errors.ListAsync(e => !e.Resolved && openIds.Contains(e.Hl7MessageId), ct)).GroupBy(e => e.Hl7MessageId).ToDictionary(g => g.Key, g => g.Max(e => e.NextRetryUtc));

        InterfaceHealthDto Row(long? id, InterfaceEndpoint? endpoint)
        {
            var mine = open.Where(m => m.EndpointId == id && !Hl7OutboundSender.IsWithheld(m)).ToList();
            var refused = mine.Where(m => m.Status == Hl7MessageStatus.Nacked).ToList();
            var gaveUp = mine.Except(refused).Where(m => Hl7OutboundSender.RetriesExhausted(m.Direction, m.RetryCount, endpoint)).ToList();
            var queue = mine.Except(refused).Except(gaveUp).ToList();
            var retrying = queue.Where(m => m.Status == Hl7MessageStatus.Errored).ToList();
            var oldest = queue.Count == 0 ? (DateTime?)null : queue.Min(m => m.ReceivedUtc);
            var sent = recent.Where(m => m.EndpointId == id).ToList();
            var problem = gaveUp.Count > 0 ? $"{gaveUp.Count} out of tries"
                : refused.Count > 0 ? $"{refused.Count} refused by the other system"
                : endpoint is { IsEnabled: false } && queue.Count > 0 ? "Messages are waiting for a connection that is turned off"
                : id is null && all.Count == 0 && queue.Count > 0 ? $"No outgoing connection is set up, and {queue.Count} {(queue.Count == 1 ? "message is" : "messages are")} waiting for one"
                : alertAfter > 0 && oldest <= now.AddMinutes(-alertAfter) ? $"A message has waited since {oldest.FacilityStamp()}"
                : null;
            return new(id, endpoint?.Name ?? "Not sent yet", endpoint?.IsEnabled ?? true, queue.Count, retrying.Count, gaveUp.Count, refused.Count, oldest,
                retrying.Select(m => next.GetValueOrDefault(m.Id)).Where(t => t is not null).Min(), sent.Count == 0 ? null : sent.Max(m => m.ProcessedUtc), sent.Count,
                mine.Where(m => m.Status != Hl7MessageStatus.Received).OrderByDescending(m => m.ProcessedUtc).FirstOrDefault()?.ErrorDetail, problem);
        }

        var rows = all.Values.OrderBy(e => e.Name).Select(e => Row(e.Id, e)).ToList();
        if (open.Any(m => m.EndpointId is null)) rows.Add(Row(null, null));
        return rows;
    }

    /// <summary>Puts messages that ran out of tries, or were refused, back in the queue with a fresh set of tries.</summary>
    public async Task<OperationResult<int>> SendAgainAsync(long? endpointId, CancellationToken ct = default)
    {
        var endpoint = endpointId is null ? null : await endpoints.GetByIdAsync(endpointId.Value, ct);
        var stopped = (await logs.ListAsync(m => m.Direction == Hl7Direction.Outbound && m.EndpointId == endpointId && (m.Status == Hl7MessageStatus.Errored || m.Status == Hl7MessageStatus.Nacked), ct))
            .Where(m => !Hl7OutboundSender.IsWithheld(m) && (m.Status == Hl7MessageStatus.Nacked || Hl7OutboundSender.RetriesExhausted(m.Direction, m.RetryCount, endpoint))).Select(m => m.Id).ToList();
        if (stopped.Count == 0) return OperationResult<int>.Fail("Nothing has stopped on this connection.");
        foreach (var id in stopped)
        {
            var row = (await logs.GetByIdAsync(id, ct))!;
            (row.Status, row.RetryCount) = (Hl7MessageStatus.Received, 0);
            foreach (var error in await errors.ListAsync(e => e.Hl7MessageId == id && !e.Resolved, ct))
            {
                if (await errors.GetByIdAsync(error.Id, ct) is { } tracked) (tracked.NextRetryUtc, tracked.RetryCount) = (null, 0);
            }
        }

        audit.Record(AuditEventType.Update, nameof(InterfaceEndpoint), endpointId, newValue: new { Messages = stopped }, reason: "Stopped messages put back in the queue.");
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<int>.Ok(stopped.Count);
    }
}
