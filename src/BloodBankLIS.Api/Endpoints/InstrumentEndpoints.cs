using BloodBankLIS.Application.Common;
using System.Text.Json;
using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Admin;
using BloodBankLIS.Astm.Framing;
using BloodBankLIS.Astm.Messaging;
using BloodBankLIS.Astm.Simulator;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Api.Endpoints;

public static class InstrumentEndpoints
{
    public static void MapInstrumentEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/instruments").WithTags("Instrument Interfaces")
            .RequireAuthenticatedUser()
            .RequirePermission(PermissionCodes.InstrumentManage);

        group.MapGet("/status", async (
            IInstrumentInterfaceRepository interfaces,
            IInstrumentRuntimeStatus status,
            IRepository<InstrumentMessageLog> messages,
            CancellationToken ct) =>
        {
            var items = await interfaces.ListWithChildrenAsync(ct);
            var lastMessage = (await messages.ListAsync(m => m.Direction == Hl7Direction.Inbound, ct))
                .GroupBy(m => m.InterfaceId)
                .ToDictionary(g => g.Key, g => g.Max(m => m.ReceivedUtc));
            return Results.Ok(items.Select(i =>
            {
                var snap = status.Get(i.Id);
                var conn = i.Connection;
                return new InstrumentStatusDto(
                    i.Id, i.Name, i.IsEnabled, conn?.IsServer ?? true, conn?.IpAddress, conn?.Port ?? 0,
                    i.IsEnabled ? snap.State : "Disabled", snap.Detail, snap.LastEventUtc,
                    lastMessage.TryGetValue(i.Id, out var last) ? last : null);
            }).ToList());
        });

        group.MapGet("/logs", async (long? interfaceId, IRepository<InstrumentInterfaceLog> logs, CancellationToken ct) =>
            Results.Ok((await logs.PageAsync(
                    q => q.Where(l => interfaceId == null || l.InterfaceId == interfaceId).OrderByDescending(l => l.OccurredUtc).ThenByDescending(l => l.Id), 0, 200, ct))
                .Select(l => new InstrumentLogDto(l.Id, l.InterfaceId, l.OccurredUtc, l.Level, l.EventType, l.Message))
                .ToList()));

        // Pass 109: QC samples the instruments reported, for the tech recording reagent QC.
        group.MapGet("/qc-samples", async (int? hours, IRepository<InstrumentMessageLog> messages, IRepository<InstrumentInterface> interfaces, IClock clock, CancellationToken ct) =>
        {
            var since = clock.UtcNow.AddHours(-Math.Clamp(hours ?? 24, 1, 168));
            var rows = await messages.ListAsync(m => m.Status == BloodBankLIS.Domain.Enums.InstrumentMessageStatus.QualityControl && m.ReceivedUtc >= since, ct);
            var names = (await interfaces.ListAsync(ct)).ToDictionary(i => i.Id, i => i.Name);
            return Results.Ok(rows
                .OrderByDescending(m => m.ReceivedUtc)
                .ThenByDescending(m => m.Id)
                .Select(m => new InstrumentQcSampleDto(
                    m.Id,
                    names.GetValueOrDefault(m.InterfaceId) ?? $"Instrument {m.InterfaceId}",
                    m.SpecimenId ?? string.Empty,
                    m.ReceivedUtc,
                    InstrumentQcSampleSummary.Results(m.RawMessage)))
                .ToList());
        });

        // Pass 97: a specimen or patient id, or anything in the message, finds older messages.
        group.MapGet("/messages", async (long? interfaceId, string? search, int? skip, int? take, IRepository<InstrumentMessageLog> messages, CancellationToken ct) =>
        {
            var (from, size) = PagedResult<InstrumentMessageSummaryDto>.Clamp(skip, take);
            IQueryable<InstrumentMessageLog> Matching(IQueryable<InstrumentMessageLog> q) => q.Where(BloodBankLIS.Domain.Instruments.InstrumentMessageSearch.Filter(interfaceId, search));
            var rows = await messages.PageAsync(q => Matching(q).OrderByDescending(m => m.ReceivedUtc).ThenByDescending(m => m.Id), from, size, ct);
            return Results.Ok(new PagedResult<InstrumentMessageSummaryDto>(rows.Select(ToSummary).ToList(), await messages.CountAsync(Matching, ct), from, size));
        });

        // Failed messages nobody has replayed successfully or resolved yet, oldest first.
        group.MapGet("/messages/failed", async (IRepository<InstrumentMessageLog> messages, CancellationToken ct) =>
            Results.Ok((await messages.ListAsync(m => m.Status == Domain.Enums.InstrumentMessageStatus.Failed && m.ResolvedUtc == null, ct))
                .OrderBy(m => m.ReceivedUtc)
                .Select(ToSummary)
                .ToList()));

        group.MapGet("/messages/{id:long}", async (
            long id,
            IRepository<InstrumentMessageLog> messages,
            IInstrumentInterfaceRepository interfaces,
            IRepository<Specimen> specimens,
            IClock clock,
            CancellationToken ct) =>
        {
            var message = await messages.GetByIdAsync(id, ct);
            if (message is null)
            {
                return Results.NotFound();
            }

            var iface = await interfaces.GetWithChildrenAsync(message.InterfaceId, ct);
            var view = InstrumentMessageViewBuilder.Build(message.RawMessage, iface);
            return Results.Ok(new InstrumentMessageDetailDto(
                ToSummary(message),
                view.RawDisplay,
                view.ParsedFields,
                view.MappedValues,
                FormatRuleTrace(message.RuleTraceJson))
            {
                // Pass 284: say when the specimen has expired, so the next step does not send the bench to order and replay.
                SpecimenExpiredUtc = await SpecimenExpiredAsync(specimens, message.SpecimenId, clock.UtcNow, ct)
            });
        });

        group.MapPost("/messages/{id:long}/replay", async (long id, AstmInboundProcessor processor, CancellationToken ct) =>
        {
            var outcome = await processor.ReplayAsync(id, ct);
            return outcome is null
                ? Results.NotFound(new { error = $"Message {id} not found." })
                : outcome.Refused
                    ? Results.UnprocessableEntity(new { error = string.Join(" ", outcome.Notes) })
                    : Results.Ok(new { accepted = outcome.Accepted, notes = outcome.Notes, logId = outcome.Log.Id });
        });

        // Posting a flagged result is a review decision: it takes result verification as well as instrument access.
        group.MapPost("/messages/{id:long}/release", async (long id, ReasonBody body, AstmInboundProcessor processor, CancellationToken ct) =>
        {
            var outcome = await processor.ReleaseHeldAsync(id, body.Reason, ct);
            return outcome is null
                ? Results.NotFound(new { error = $"Message {id} not found." })
                : outcome.Refused || !outcome.Accepted
                    ? Results.UnprocessableEntity(new { error = string.Join(" ", outcome.Notes) })
                    : Results.Ok(new { accepted = outcome.Accepted, notes = outcome.Notes, logId = outcome.Log.Id });
        }).RequirePermission(PermissionCodes.ResultVerify);

        group.MapPost("/messages/{id:long}/resolve", async (long id, ReasonBody body, AstmInboundProcessor processor, CancellationToken ct) =>
        {
            var (message, error) = await processor.ResolveAsync(id, body.Reason, ct);
            return message is null
                ? Results.UnprocessableEntity(new { error })
                : Results.Ok(ToSummary(message));
        });

        app.MapPost("/api/instruments/inbound/{interfaceId:long}", async (
            long interfaceId,
            HttpRequest request,
            AstmInboundProcessor processor,
            CancellationToken ct) =>
        {
            using var reader = new StreamReader(request.Body);
            var raw = await reader.ReadToEndAsync(ct);
            var outcome = await processor.ProcessAsync(raw, interfaceId, isReplay: false, ct);
            return Results.Json(new { accepted = outcome.Accepted, notes = outcome.Notes, logId = outcome.Log.Id, reply = outcome.ReplyMessage },
                statusCode: outcome.Accepted ? 200 : 422);
        }).WithTags("Instruments").RequireKeyOrPermission(AccessKeyRule.InstrumentInbound, PermissionCodes.InstrumentManage);

        group.MapGet("/simulator/assays", () => Results.Ok(EchoResultSimulator.Assays));

        group.MapPost("/simulator/preview", (EchoSimulatorPreviewRequest req) =>
            Results.Ok(ToPreview(EchoResultSimulator.Generate(ToSim(req)))));

        group.MapPost("/simulator/send", async (
            EchoSimulatorSendRequest req,
            IInstrumentInterfaceRepository interfaces,
            AstmInboundProcessor processor,
            CancellationToken ct) =>
        {
            var raw = string.IsNullOrWhiteSpace(req.RawMessage)
                ? EchoResultSimulator.Generate(ToSim(req.Preview)).RawMessage
                : EchoSimulatorSendRequest.ToWire(req.RawMessage);
            var iface = await interfaces.GetWithChildrenAsync(req.InterfaceId, ct);
            if (iface?.Connection is null)
            {
                return Results.NotFound(new { error = "Instrument interface not found." });
            }

            if (iface.Connection.IsServer)
            {
                try
                {
                    var sent = await AstmSession.SendToAsync("127.0.0.1", iface.Connection.Port, raw, null, ct);
                    return Results.Ok(new EchoSimulatorSendResultDto(
                        sent.Completed, sent.Error, null, InstrumentMessageViewBuilder.FormatRaw(raw)));
                }
                catch (Exception ex)
                {
                    var outcome = await processor.ProcessAsync(raw, req.InterfaceId, isReplay: false, ct);
                    return Results.Ok(new EchoSimulatorSendResultDto(
                        outcome.Accepted,
                        ex.Message + " Processed locally instead.",
                        outcome.Log.Id,
                        InstrumentMessageViewBuilder.FormatRaw(raw)));
                }
            }

            var local = await processor.ProcessAsync(raw, req.InterfaceId, isReplay: false, ct);
            return Results.Ok(new EchoSimulatorSendResultDto(
                local.Accepted, local.Log.ErrorDetail, local.Log.Id, InstrumentMessageViewBuilder.FormatRaw(raw)));
        });
    }

    private static InstrumentMessageSummaryDto ToSummary(InstrumentMessageLog m) =>
        new(m.Id, m.InterfaceId, m.Direction, m.MessageKind, m.Status, m.ReceivedUtc, m.ProcessedUtc, m.SpecimenId, m.PatientId, m.ErrorDetail,
            m.ResolvedUtc, m.ResolvedBy, m.ResolutionNote);

    private static EchoSimulatorRequest ToSim(EchoSimulatorPreviewRequest req) =>
        new(req.Assay, req.SpecimenId, req.PatientId, req.LastName, req.FirstName, req.DateOfBirth, req.Sex, req.Seed);

    private static EchoSimulatorPreviewDto ToPreview(EchoSimulatorResult result) =>
        new(result.Assay, InstrumentMessageViewBuilder.FormatRaw(result.RawMessage), result.Records);

    private static async Task<DateTime?> SpecimenExpiredAsync(IRepository<Specimen> specimens, string? accession, DateTime nowUtc, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(accession))
        {
            return null;
        }

        var key = accession.Trim();
        var specimen = await specimens.FirstOrDefaultAsync(s => s.AccessionNumber == key, ct);
        return specimen?.ExpiresUtc is DateTime expires && expires <= nowUtc ? expires : null;
    }

    private static string? FormatRuleTrace(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return json;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return JsonSerializer.Serialize(document, new JsonSerializerOptions(ClinicalJson.WebOptions)
            {
                WriteIndented = true
            });
        }
        catch (JsonException)
        {
            return json;
        }
    }
}
