using BloodBankLIS.Application.Common;
using BloodBankLIS.Api.Auth;
using BloodBankLIS.Api.Interfaces;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.HL7.Messaging;
using BloodBankLIS.HL7.Parsing;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>Read model for a persisted HL7 message (raw text excluded from list views).</summary>
public sealed record Hl7MessageDto(
    long Id,
    Hl7Direction Direction,
    string MessageType,
    string? TriggerEvent,
    string MessageControlId,
    Hl7MessageStatus Status,
    DateTime ReceivedUtc,
    DateTime? ProcessedUtc,
    string? AckCode,
    string? ErrorDetail,
    string? PatientMrn = null,
    string? PatientDisplayName = null,
    string? PlacerOrderNumber = null,
    string? TestCode = null,
    string? UnitNumber = null,
    long? PatientId = null,
    long? EndpointId = null,
    bool? ReplayAllowed = null,
    int? RetryCount = null,
    bool? RetriesExhausted = null,
    bool? ControlAlreadyApplied = null,
    // End-user testing pass 286: the inbound message that applied this control id, so an errored copy says which one.
    long? AppliedByMessageId = null)
{
    public static Hl7MessageDto From(Hl7MessageLog m, long? patientId = null, bool? replayAllowed = null)
    {
        Hl7MessageIdentity.TryRead(m.RawMessage, out var identity);
        return new(
            m.Id, m.Direction, m.MessageType, m.TriggerEvent, m.MessageControlId,
            m.Status, m.ReceivedUtc, m.ProcessedUtc, m.AckCode, m.ErrorDetail,
            identity.MedicalRecordNumber, identity.DisplayName,
            identity.PlacerOrderNumber, identity.TestCode, identity.UnitNumber,
            patientId, m.EndpointId, replayAllowed, m.RetryCount);
    }
}

public sealed record Hl7ErrorDto(
    long Id,
    long Hl7MessageId,
    string ErrorType,
    string ErrorDetail,
    int RetryCount,
    DateTime? NextRetryUtc,
    bool Resolved,
    string? MessageControlId = null,
    string? MessageType = null,
    string? TriggerEvent = null,
    string? AckCode = null,
    string? PatientMrn = null,
    string? PatientDisplayName = null,
    Hl7Direction? Direction = null,
    string? PlacerOrderNumber = null,
    string? TestCode = null,
    string? UnitNumber = null,
    long? PatientId = null,
    long? EndpointId = null,
    bool? ReplayAllowed = null,
    bool? RetriesExhausted = null,
    bool? ControlAlreadyApplied = null,
    string? ResolvedBy = null,
    DateTime? ResolvedUtc = null,
    string? ResolutionNote = null,
    // When the error was queued, so the queue and the home card say how long it has waited.
    DateTime? QueuedUtc = null,
    // End-user testing pass 286: the inbound message that applied this control id, so an errored copy says which one.
    long? AppliedByMessageId = null)
{
    public static Hl7ErrorDto From(
        InterfaceErrorQueueItem e,
        Hl7MessageLog? message = null,
        long? patientId = null,
        bool? replayAllowed = null)
    {
        Hl7MessageIdentity.TryRead(message?.RawMessage, out var identity);
        return new Hl7ErrorDto(
            e.Id, e.Hl7MessageId, e.ErrorType, e.ErrorDetail, message?.RetryCount ?? e.RetryCount, e.NextRetryUtc, e.Resolved,
            message?.MessageControlId, message?.MessageType, message?.TriggerEvent, message?.AckCode,
            identity.MedicalRecordNumber, identity.DisplayName,
            message?.Direction, identity.PlacerOrderNumber, identity.TestCode, identity.UnitNumber,
            patientId, message?.EndpointId, replayAllowed)
            with { ResolvedBy = e.ResolvedBy, ResolvedUtc = e.ResolvedUtc, ResolutionNote = e.ResolutionNote, QueuedUtc = e.CreatedUtc };
    }
}

public static class Hl7Endpoints
{
    public static void MapHl7Endpoints(this WebApplication app)
    {
        // HTTP inbound is an operational/management surface: session + hl7.manage.
        // A connected system can use an access key made only for this route instead of a session.
        // MLLP and file-drop inbound trust the transport (OCD-034 / gap 5). Do not
        // invent a shared interface secret on those adapters.
        var group = app.MapGroup("/api/hl7").WithTags("HL7 Interface")
            .RequireAuthenticatedUser()
            .RequirePermission(PermissionCodes.Hl7Manage);

        // Accepts a raw HL7 v2.x message (text/plain) and returns the ACK/NAK as text.
        app.MapPost("/api/hl7/inbound", async (HttpRequest request, Hl7InboundProcessor processor, CancellationToken ct) =>
        {
            using var reader = new StreamReader(request.Body);
            var raw = await reader.ReadToEndAsync(ct);
            var outcome = await processor.ProcessAsync(raw, endpointId: null, isReplay: false, ct);
            return Results.Text(outcome.AckMessage, "text/plain", statusCode: outcome.Accepted ? 200 : 422);
        }).WithTags("HL7 Interface").RequireKeyOrPermission(AccessKeyRule.Hl7Inbound, PermissionCodes.Hl7Manage);

        // Nothing is saved, so this can be tried on the live system.
        group.MapPost("/test", async (TryHl7Request request, Hl7TestBench bench, CancellationToken ct) =>
            string.IsNullOrWhiteSpace(request.Message) ? Results.BadRequest(new { error = "Paste a message." })
            : request.Message.Length > Hl7TestBench.MaxLength ? Results.BadRequest(new { error = "The message is too long to try here." })
            : Results.Ok(await bench.TryAsync(request, ct)));
        group.MapGet("/test/connections", async (IRepository<InterfaceEndpoint> endpoints, CancellationToken ct) =>
            Results.Ok((await endpoints.ListAsync(e => e.Direction == Hl7Direction.Inbound, ct)).OrderBy(e => e.Name).Select(e => new { e.Id, name = e.IsEnabled ? e.Name : e.Name + " (off)" })));

        // Newest first, one page at a time. The text matches the control id or anything in the message, such as an MRN.
        group.MapGet("/messages", async (
            string? search,
            string? type,
            Hl7Direction? direction,
            Hl7MessageStatus? status,
            int? skip,
            int? take,
            IRepository<Hl7MessageLog> repo,
            IRepository<Patient> patients,
            IRepository<InterfaceEndpoint> endpoints,
            CancellationToken ct) =>
        {
            var (from, size) = PagedResult<Hl7MessageDto>.Clamp(skip, take);
            var filter = BloodBankLIS.Domain.Interfaces.Hl7MessageSearch.Filter(search, type, direction, status);
            IQueryable<Hl7MessageLog> Matching(IQueryable<Hl7MessageLog> rows) => rows.Where(filter);
            var messages = await repo.PageAsync(rows => Matching(rows).OrderByDescending(m => m.ReceivedUtc).ThenByDescending(m => m.Id), from, size, ct);
            var dtos = messages.Select(m => Hl7MessageDto.From(m)).ToList();

            // The row that applied a control id may be on another page, so it is looked up rather than read from this one.
            var controls = messages.Where(m => m.Direction == Hl7Direction.Inbound && m.MessageControlId != "").Select(m => m.MessageControlId).Distinct().ToList();
            var applied = (await repo.ListAsync(m =>
                    m.Direction == Hl7Direction.Inbound && controls.Contains(m.MessageControlId)
                    && (m.Status == Hl7MessageStatus.Processed || m.Status == Hl7MessageStatus.Acked || m.Status == Hl7MessageStatus.Replayed), ct))
                .GroupBy(m => m.MessageControlId, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Max(m => m.Id), StringComparer.Ordinal);

            return Results.Ok(new PagedResult<Hl7MessageDto>(
                MarkControlAlreadyApplied(await AttachPatientIdsAsync(
                    await AttachRetriesExhaustedAsync(await AttachReplayAllowedAsync(dtos, endpoints, ct), endpoints, ct),
                    patients,
                    ct), applied),
                await repo.CountAsync(Matching, ct), from, size));
        });

        group.MapGet("/messages/{id:long}", async (long id, IRepository<Hl7MessageLog> repo, CancellationToken ct) =>
        {
            var message = await repo.GetByIdAsync(id, ct);
            return message is null
                ? Results.NotFound()
                : Results.Ok(new
                {
                    message = Hl7MessageDto.From(message),
                    raw = message.RawMessage
                });
        });

        group.MapPost("/messages/{id:long}/replay", async (long id, Hl7InboundProcessor processor, CancellationToken ct) =>
        {
            var outcome = await processor.ReplayAsync(id, ct);
            if (outcome is null)
            {
                return Results.NotFound(new { error = $"Inbound message {id} not found." });
            }

            if (outcome.AckMessage == Hl7InboundProcessor.ReplayDisabledMessage)
            {
                return Results.Conflict(new { error = outcome.AckMessage });
            }

            return Results.Ok(new { ackCode = outcome.AckCode, ack = outcome.AckMessage, logId = outcome.Log.Id });
        });

        group.MapPost("/errors/{id:long}/resolve", async (long id, ReasonBody request, Hl7InboundProcessor processor, CancellationToken ct) =>
            EndpointResults.From(await processor.ResolveQueueItemAsync(id, request.Reason, ct), e => Hl7ErrorDto.From(e)));

        // Recently closed errors with who closed them and why, for review (newest first).
        group.MapGet("/errors/resolved", async (IRepository<InterfaceErrorQueueItem> repo, IRepository<Hl7MessageLog> logs, int? take, CancellationToken ct) =>
        {
            var limit = Math.Clamp(take ?? 50, 1, 200);
            var resolved = (await repo.ListAsync(e => e.Resolved, ct))
                .OrderByDescending(e => e.ResolvedUtc)
                .ThenByDescending(e => e.Id)
                .Take(limit)
                .ToList();
            var ids = resolved.Select(e => e.Hl7MessageId).Distinct().ToList();
            var messages = ids.Count == 0 ? [] : await logs.ListAsync(m => ids.Contains(m.Id), ct);
            var byId = messages.ToDictionary(m => m.Id);
            return Results.Ok(resolved.Select(e => Hl7ErrorDto.From(e, byId.GetValueOrDefault(e.Hl7MessageId))).ToList());
        });

        group.MapGet("/errors", async (
            IRepository<InterfaceErrorQueueItem> repo,
            IRepository<Hl7MessageLog> logs,
            IRepository<Patient> patients,
            IRepository<InterfaceEndpoint> endpoints,
            CancellationToken ct) =>
        {
            var errors = await repo.ListAsync(e => !e.Resolved, ct);
            var messageIds = errors.Select(e => e.Hl7MessageId).Distinct().ToList();
            var messages = messageIds.Count == 0
                ? []
                : await logs.ListAsync(m => messageIds.Contains(m.Id), ct);
            var byId = messages.ToDictionary(m => m.Id);
            var controlIds = messages
                .Select(m => m.MessageControlId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();
            var appliedControls = controlIds.Count == 0
                ? new Dictionary<string, long>(StringComparer.Ordinal)
                : (await logs.ListAsync(
                    m => m.Direction == Hl7Direction.Inbound
                         && controlIds.Contains(m.MessageControlId)
                         && (m.Status == Hl7MessageStatus.Processed
                             || m.Status == Hl7MessageStatus.Acked
                             || m.Status == Hl7MessageStatus.Replayed),
                    ct))
                    .GroupBy(m => m.MessageControlId, StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => g.Max(m => m.Id), StringComparer.Ordinal);
            var dtos = errors
                .OrderByDescending(e => e.Id)
                .Select(e =>
                {
                    var message = byId.GetValueOrDefault(e.Hl7MessageId);
                    var dto = Hl7ErrorDto.From(e, message);
                    if (message is not null
                        && message.Direction == Hl7Direction.Inbound
                        && !string.IsNullOrWhiteSpace(message.MessageControlId)
                        && appliedControls.TryGetValue(message.MessageControlId, out var appliedBy))
                    {
                        dto = dto with { ControlAlreadyApplied = true, AppliedByMessageId = appliedBy };
                    }

                    return dto;
                })
                .ToList();
            return Results.Ok(await AttachPatientIdsAsync(
                await AttachRetriesExhaustedAsync(await AttachReplayAllowedAsync(dtos, endpoints, ct), endpoints, ct),
                patients,
                ct));
        });

        // Queues an outbound ORU for a verified result (transport handled by the sender).
        group.MapPost("/outbound/results/{resultId:long}", async (long resultId, Hl7OutboundService service, CancellationToken ct) =>
            EndpointResults.Created(await service.QueueResultMessageAsync(resultId, ct),
                m => ($"/api/hl7/messages/{m.Id}", (object)Hl7MessageDto.From(m))));

        // Outbound results and charges still waiting to go, with why (Cycle 660).
        group.MapGet("/outbound/waiting", async (Hl7OutboundSender sender, CancellationToken ct) =>
            Results.Ok(await sender.ListWaitingAsync(ct)));

        group.MapPost("/messages/{id:long}/send", async (long id, Hl7OutboundSender sender, CancellationToken ct) =>
            EndpointResults.From(await sender.SendOneAsync(id, ct), m => Hl7MessageDto.From(m)));

        group.MapPost("/outbound/flush", async (Hl7OutboundSender sender, CancellationToken ct) =>
        {
            var sent = await sender.SendPendingAsync(ignoreWaits: true, ct: ct);
            return Results.Ok(new { sent });
        });

        group.MapPost("/file-drop/poll", async (Hl7FileDropInboundPoller poller, CancellationToken ct) =>
        {
            var processed = await poller.PollAsync(ct: ct);
            return Results.Ok(new { processed });
        });
    }

    private static async Task<IReadOnlyList<T>> AttachReplayAllowedAsync<T>(
        IReadOnlyList<T> rows,
        IRepository<InterfaceEndpoint> endpoints,
        CancellationToken ct)
    {
        long? EndpointIdOf(T row) => row switch
        {
            Hl7MessageDto message => message.EndpointId,
            Hl7ErrorDto error => error.EndpointId,
            _ => null
        };
        T WithReplay(T row, bool allowed) => row switch
        {
            Hl7MessageDto message => (T)(object)(message with { ReplayAllowed = allowed }),
            Hl7ErrorDto error => (T)(object)(error with { ReplayAllowed = allowed }),
            _ => row
        };

        var ids = rows.Select(EndpointIdOf).Where(id => id is > 0).Select(id => id!.Value).Distinct().ToList();
        if (ids.Count == 0)
        {
            return rows.ToList();
        }

        var matches = await endpoints.ListAsync(e => ids.Contains(e.Id), ct);
        var byId = matches.ToDictionary(e => e.Id, e => e.ReplayAllowed);
        return rows
            .Select(row =>
                EndpointIdOf(row) is long id && byId.TryGetValue(id, out var allowed)
                    ? WithReplay(row, allowed)
                    : row)
            .ToList();
    }

    private static async Task<IReadOnlyList<T>> AttachRetriesExhaustedAsync<T>(
        IReadOnlyList<T> rows,
        IRepository<InterfaceEndpoint> endpoints,
        CancellationToken ct)
    {
        var configured = await endpoints.ListAsync(ct);
        return rows
            .Select(row => row switch
            {
                Hl7MessageDto message => (T)(object)(message with
                {
                    RetriesExhausted = Hl7OutboundSender.RetriesExhausted(
                        message.Direction,
                        message.RetryCount ?? 0,
                        EndpointFor(message.EndpointId, configured))
                }),
                Hl7ErrorDto error when error.Direction == Hl7Direction.Outbound => (T)(object)(error with
                {
                    RetriesExhausted = Hl7OutboundSender.RetriesExhausted(
                        Hl7Direction.Outbound,
                        error.RetryCount,
                        EndpointFor(error.EndpointId, configured))
                }),
                _ => row
            })
            .ToList();
    }

    private static InterfaceEndpoint? EndpointFor(long? endpointId, IReadOnlyList<InterfaceEndpoint> endpoints)
    {
        if (endpointId is long id)
        {
            return endpoints.FirstOrDefault(e => e.Id == id);
        }

        return endpoints
            .Where(e => e.IsEnabled && e.Direction == Hl7Direction.Outbound && CanSend(e))
            .OrderBy(e => e.Transport == InterfaceTransport.Mllp ? 0 : 1)
            .ThenBy(e => e.Name, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    private static IReadOnlyList<Hl7MessageDto> MarkControlAlreadyApplied(IReadOnlyList<Hl7MessageDto> rows, IReadOnlyDictionary<string, long> applied) =>
        rows
            .Select(m => m.Direction == Hl7Direction.Inbound
                && m.Status is not (Hl7MessageStatus.Processed or Hl7MessageStatus.Acked or Hl7MessageStatus.Replayed)
                && !string.IsNullOrWhiteSpace(m.MessageControlId)
                && applied.TryGetValue(m.MessageControlId, out var appliedBy)
                    ? m with { ControlAlreadyApplied = true, AppliedByMessageId = appliedBy }
                    : m)
            .ToList();

    private static bool CanSend(InterfaceEndpoint endpoint) => endpoint.Transport switch
    {
        InterfaceTransport.Mllp => !string.IsNullOrWhiteSpace(endpoint.Host) && endpoint.Port is > 0,
        InterfaceTransport.File => !string.IsNullOrWhiteSpace(endpoint.Path),
        _ => false
    };

    private static async Task<IReadOnlyList<T>> AttachPatientIdsAsync<T>(
        IReadOnlyList<T> rows,
        IRepository<Patient> patients,
        CancellationToken ct,
        Func<T, string?>? getMrn = null,
        Func<T, long, T>? withPatientId = null)
    {
        getMrn ??= row => row switch
        {
            Hl7MessageDto message => message.PatientMrn,
            Hl7ErrorDto error => error.PatientMrn,
            _ => null
        };
        withPatientId ??= (row, patientId) => row switch
        {
            Hl7MessageDto message => (T)(object)(message with { PatientId = patientId }),
            Hl7ErrorDto error => (T)(object)(error with { PatientId = patientId }),
            _ => row
        };

        var mrns = rows
            .Select(getMrn)
            .Where(mrn => !string.IsNullOrWhiteSpace(mrn))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (mrns.Count == 0)
        {
            return rows.ToList();
        }

        var matches = await patients.ListAsync(p => mrns.Contains(p.MedicalRecordNumber), ct);
        var byMrn = matches
            .GroupBy(p => p.MedicalRecordNumber, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderBy(p => p.Id).First().Id, StringComparer.OrdinalIgnoreCase);

        return rows
            .Select(row =>
                getMrn(row) is string mrn && byMrn.TryGetValue(mrn, out var patientId)
                    ? withPatientId(row, patientId)
                    : row)
            .ToList();
    }
}
