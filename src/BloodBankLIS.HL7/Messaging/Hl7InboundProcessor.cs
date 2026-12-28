using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Admin;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Issuing;
using BloodBankLIS.Application.Patients;
using BloodBankLIS.Application.PatientWorkspace;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Interfaces;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.HL7.Parsing;

namespace BloodBankLIS.HL7.Messaging;

/// <summary>Outcome of processing one inbound message: the response to send and the persisted log.</summary>
/// <param name="Sent">What the message holds.</param>
/// <param name="Value">After the translation table.</param>
public sealed record Hl7ReadField(string Name, string Path, bool Required, string Sent, string Value);

public sealed record Hl7ProcessResult(string AckMessage, string AckCode, Hl7MessageLog Log)
{
    public bool Accepted => AckCode == Parsing.AckCode.Accept;
}

/// <summary>
/// The inbound HL7 pipeline (docs/hl7-design.md section 3): persist the raw message,
/// parse, map, execute the matching Application action, and build an ACK/NAK — all in
/// one transaction. Clinical actions run through the same domain logic as the API, so
/// safety rules always apply. Idempotent on MSH-10 control id so replays do not
/// duplicate patients or orders.
/// </summary>
public sealed class Hl7InboundProcessor
{
    public const string ReplayDisabledMessage = "Replay is turned off for this interface.";
    public const string AlreadyAppliedMessage = "This message already applied and was not replayed.";
    public const string ResolveReasonRequired = "A reason is required to resolve an interface error without replaying it.";
    private readonly InterfaceValueSets? _valueSets;
    private readonly InterfaceUnmappedValueService? _unmapped;
    private readonly IRepository<Hl7MessageLog> _logs;
    private readonly IRepository<InterfaceErrorQueueItem> _errors;
    private readonly IRepository<Patient> _patients;
    private readonly PatientHistoricalAliasWriter? _aliasWriter;
    private readonly IRepository<Order> _orders;
    private readonly IRepository<OrderingLocation> _locationRepo;
    private readonly EncounterService _encounters;
    private readonly OrderService _ordersService;
    private readonly OrderingProviderService _orderingProviders;
    private readonly OrderingLocationService _orderingLocationCatalog;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly IRepository<InterfaceEndpoint>? _endpoints;
    private readonly IInterfaceFieldMappingRepository? _mappings;
    private readonly IInterfaceValueTranslationRepository? _translations;
    private readonly InterfaceTransfusionService? _bpam;
    private readonly InterfaceDispenseRequestService? _dispenseRequests;
    private readonly PatientMergeService? _merges;
    private readonly ResultService? _results;
    private readonly IRepository<OrderSpecimen>? _orderSpecimens;
    private readonly IRepository<Specimen>? _specimens;
    private readonly ICurrentUser? _currentUser;
    private readonly LabValueService? _labValues;
    private readonly IAuditWriter? _audit;
    private readonly BloodBankLIS.Application.Compliance.AlertService? _alerts;

    private readonly BloodBankLIS.Application.Abstractions.IFacilityTimeZone? _facilityZone;
    private readonly IRepository<Allocation>? _allocations;
    private readonly IRepository<BloodUnit>? _units;
    private readonly IRepository<ProductType>? _products;
    private readonly BloodBankLIS.Application.Compliance.FacilityPolicyService? _policy;

    public Hl7InboundProcessor(
        IRepository<Hl7MessageLog> logs,
        IRepository<InterfaceErrorQueueItem> errors,
        IRepository<Patient> patients,
        IRepository<Order> orders,
        IRepository<OrderingLocation> locationRepo,
        EncounterService encounters,
        OrderService ordersService,
        OrderingProviderService orderingProviders,
        OrderingLocationService orderingLocationCatalog,
        IUnitOfWork unitOfWork,
        IClock clock,
        IRepository<InterfaceEndpoint>? endpoints = null,
        IInterfaceFieldMappingRepository? mappings = null,
        InterfaceTransfusionService? bpam = null,
        IInterfaceValueTranslationRepository? translations = null,
        PatientMergeService? merges = null,
        ResultService? results = null,
        IRepository<OrderSpecimen>? orderSpecimens = null,
        IRepository<Specimen>? specimens = null,
        ICurrentUser? currentUser = null,
        IAuditWriter? audit = null,
        PatientHistoricalAliasWriter? aliasWriter = null,
        InterfaceDispenseRequestService? dispenseRequests = null,
        InterfaceValueSets? valueSets = null,
        InterfaceUnmappedValueService? unmapped = null,
        BloodBankLIS.Application.Compliance.AlertService? alerts = null,
        BloodBankLIS.Application.Abstractions.IFacilityTimeZone? facilityZone = null,
        IRepository<Allocation>? allocations = null,
        IRepository<BloodUnit>? units = null,
        IRepository<ProductType>? products = null,
        BloodBankLIS.Application.Compliance.FacilityPolicyService? policy = null,
        LabValueService? labValues = null)
    {
        _labValues = labValues;
        _products = products;
        _policy = policy;
        _allocations = allocations;
        _units = units;
        _facilityZone = facilityZone;
        _alerts = alerts;
        _valueSets = valueSets;
        _unmapped = unmapped;
        _dispenseRequests = dispenseRequests;
        _logs = logs;
        _errors = errors;
        _patients = patients;
        _aliasWriter = aliasWriter;
        _orders = orders;
        _locationRepo = locationRepo;
        _encounters = encounters;
        _ordersService = ordersService;
        _orderingProviders = orderingProviders;
        _orderingLocationCatalog = orderingLocationCatalog;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _endpoints = endpoints;
        _mappings = mappings;
        _bpam = bpam;
        _translations = translations;
        _merges = merges;
        _results = results;
        _orderSpecimens = orderSpecimens;
        _specimens = specimens;
        _currentUser = currentUser;
        _audit = audit;
    }

    /// <summary>
    /// Clears one error-queue row after staff have handled it outside replay.
    /// Does not reprocess the stored message.
    /// </summary>
    public async Task<OperationResult<InterfaceErrorQueueItem>> ResolveQueueItemAsync(
        long errorId, string? reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return OperationResult<InterfaceErrorQueueItem>.Fail(ResolveReasonRequired);
        }

        var item = await _errors.GetByIdAsync(errorId, ct);
        if (item is null)
        {
            return OperationResult<InterfaceErrorQueueItem>.Fail("Interface error not found.");
        }

        if (item.Resolved)
        {
            return OperationResult<InterfaceErrorQueueItem>.Fail("This interface error is already resolved.");
        }

        item.Resolved = true;
        item.ResolvedBy = string.IsNullOrWhiteSpace(_currentUser?.UserName) ? "system" : _currentUser.UserName;
        item.ResolvedUtc = _clock.UtcNow;
        item.ResolutionNote = Truncate(reason.Trim());
        _errors.Update(item);
        _audit?.Record(
            AuditEventType.Interface,
            nameof(InterfaceErrorQueueItem),
            item.Id,
            oldValue: new { Resolved = false, item.Hl7MessageId },
            newValue: new { item.Resolved, item.ResolvedBy, item.Hl7MessageId, item.ResolutionNote },
            reason: reason.Trim());
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<InterfaceErrorQueueItem>.Ok(item);
    }

    /// <summary>
    /// Re-submits a stored inbound message that has not yet applied. A message that
    /// already processed, acknowledged, or replayed is left as it is, and so is an
    /// errored copy once another inbound message with the same control id has applied.
    /// Any other errored message can still be replayed; that replay is a new log.
    /// </summary>
    public async Task<Hl7ProcessResult?> ReplayAsync(long messageId, CancellationToken ct = default)
    {
        var original = await _logs.GetByIdAsync(messageId, ct);
        if (original is null || original.Direction != Hl7Direction.Inbound)
        {
            return null;
        }

        if (original.EndpointId is long endpointId && _endpoints is not null)
        {
            var endpoint = await _endpoints.GetByIdAsync(endpointId, ct);
            if (endpoint is not null && !endpoint.ReplayAllowed)
            {
                return new Hl7ProcessResult(ReplayDisabledMessage, AckCode.Reject, original);
            }
        }

        if (original.Status is Hl7MessageStatus.Processed or Hl7MessageStatus.Acked or Hl7MessageStatus.Replayed)
        {
            return new Hl7ProcessResult(AlreadyAppliedMessage, AckCode.Reject, original);
        }

        if (!string.IsNullOrWhiteSpace(original.MessageControlId))
        {
            var siblingApplied = await _logs.AnyAsync(
                l => l.Id != original.Id
                     && l.Direction == Hl7Direction.Inbound
                     && l.MessageControlId == original.MessageControlId
                     && (l.Status == Hl7MessageStatus.Processed
                         || l.Status == Hl7MessageStatus.Acked
                         || l.Status == Hl7MessageStatus.Replayed),
                ct);
            if (siblingApplied)
            {
                return new Hl7ProcessResult(AlreadyAppliedMessage, AckCode.Reject, original);
            }
        }

        var outcome = await ProcessAsync(original.RawMessage, original.EndpointId, isReplay: true, ct);
        if (outcome.Accepted)
        {
            await ResolveErrorsAsync(messageId, ct);
        }

        return outcome;
    }

    private async Task ResolveErrorsAsync(long messageId, CancellationToken ct)
    {
        var open = await _errors.ListAsync(e => e.Hl7MessageId == messageId && !e.Resolved, ct);
        if (open.Count == 0)
        {
            return;
        }

        var now = _clock.UtcNow;
        var resolvedBy = string.IsNullOrWhiteSpace(_currentUser?.UserName) ? "replay" : _currentUser.UserName;
        foreach (var item in open)
        {
            item.Resolved = true;
            item.ResolvedBy = resolvedBy;
            item.ResolvedUtc = now;
            item.ResolutionNote = ReplayResolutionNote;
            _errors.Update(item);
            _audit?.Record(
                AuditEventType.Interface,
                nameof(InterfaceErrorQueueItem),
                item.Id,
                oldValue: new { Resolved = false, item.Hl7MessageId },
                newValue: new { item.Resolved, item.ResolvedBy, item.Hl7MessageId, item.ResolutionNote },
                reason: ReplayResolutionNote);
        }

        await _unitOfWork.SaveChangesAsync(ct);
    }

    public const string ReplayResolutionNote = "Resolved by a successful replay of the stored message.";

    private static string Truncate(string value) => value.Length <= 500 ? value : value[..500];

    public async Task<Hl7ProcessResult> ProcessAsync(string rawMessage, long? endpointId = null, bool isReplay = false, CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        var ackControlId = now.ToString("yyyyMMddHHmmssfff");

        if (!Hl7Parser.TryParse(rawMessage, out var message, out var parseError))
        {
            var errorLog = new Hl7MessageLog
            {
                EndpointId = endpointId,
                Direction = Hl7Direction.Inbound,
                MessageType = "UNKNOWN",
                MessageControlId = string.Empty,
                RawMessage = rawMessage ?? string.Empty,
                Status = Hl7MessageStatus.Errored,
                ReceivedUtc = now,
                AckCode = AckCode.Reject,
                ErrorDetail = parseError
            };
            await _logs.AddAsync(errorLog, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            var nak = Hl7AckBuilder.BuildParseNak(null, parseError ?? "Parse error", ackControlId, now);
            return new Hl7ProcessResult(nak, AckCode.Reject, errorLog);
        }

        var log = new Hl7MessageLog
        {
            EndpointId = endpointId,
            Direction = Hl7Direction.Inbound,
            MessageType = message!.MessageType,
            TriggerEvent = message.TriggerEvent,
            MessageControlId = message.MessageControlId,
            RawMessage = rawMessage!,
            Status = isReplay ? Hl7MessageStatus.Replayed : Hl7MessageStatus.Received,
            ReceivedUtc = now
        };
        await _logs.AddAsync(log, ct);

        var alreadyProcessed = await _logs.AnyAsync(
            l => l.MessageControlId == message.MessageControlId
                 && l.Direction == Hl7Direction.Inbound
                 && l.Id != log.Id
                 && (l.Status == Hl7MessageStatus.Processed || l.Status == Hl7MessageStatus.Acked), ct);

        if (alreadyProcessed && !isReplay)
        {
            log.Status = Hl7MessageStatus.Processed;
            log.AckCode = AckCode.Accept;
            log.ProcessedUtc = now;
            log.ErrorDetail = "Duplicate control id; acknowledged without reprocessing.";
            await _unitOfWork.SaveChangesAsync(ct);
            return new Hl7ProcessResult(
                Hl7AckBuilder.BuildAck(message, AckCode.Accept, "Duplicate; not reprocessed.", ackControlId, now),
                AckCode.Accept,
                log);
        }

        Hl7FieldMap? usedMap = null;
        try
        {
            var (map, resolvedId, enabled) = await ResolveInboundAsync(message.MessageType, endpointId, ct);
            log.EndpointId ??= resolvedId;
            // Translations for all interfaces apply when no interface endpoint is set up for the sender, as they do on an
            // enabled one (end-user testing, 2026-11-12: with no endpoint none applied, so an order coded LAB10117,
            // translated to TNS for all interfaces, was refused as unknown). A disabled endpoint still translates nothing.
            if (enabled || log.EndpointId is null)
            {
                map.Translator = await LoadTranslatorAsync(log.EndpointId, ct);
            }

            usedMap = map;
            var text = await DispatchAsync(message, map, ct);
            log.Status = isReplay ? Hl7MessageStatus.Replayed : Hl7MessageStatus.Processed;
            log.AckCode = AckCode.Accept;
            log.ProcessedUtc = now;
            await _unitOfWork.SaveChangesAsync(ct);
            await RecordMissesAsync(usedMap.Translator, log.EndpointId, message.MessageControlId, ct);
            return new Hl7ProcessResult(
                Hl7AckBuilder.BuildAck(message, AckCode.Accept, text, ackControlId, now),
                AckCode.Accept,
                log);
        }
        catch (Hl7MappingException ex)
        {
            log.Status = Hl7MessageStatus.Errored;
            log.AckCode = AckCode.ApplicationError;
            log.ErrorDetail = ex.Message;
            log.ProcessedUtc = now;
            await _errors.AddAsync(new InterfaceErrorQueueItem
            {
                Hl7Message = log,
                ErrorType = "Mapping",
                ErrorDetail = ex.Message,
                NextRetryUtc = now.AddMinutes(5),
                RetryCount = 0,
                Resolved = false
            }, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            if (usedMap is not null)
            {
                await RecordMissesAsync(usedMap.Translator, log.EndpointId, message.MessageControlId, ct);
            }

            return new Hl7ProcessResult(
                Hl7AckBuilder.BuildAck(message, AckCode.ApplicationError, ex.Message, ackControlId, now),
                AckCode.ApplicationError,
                log);
        }
    }

    private async Task<string> DispatchAsync(Hl7Message message, Hl7FieldMap map, CancellationToken ct) =>
        message.MessageType switch
        {
            "ADT" => await HandleAdtAsync(message, map, ct),
            "ORM" or "OML" => await HandleOrmAsync(message, map, ct),
            "RAS" or "BPS" => await HandleBpamAsync(message, map, ct),
            "OMB" => await HandleDispenseRequestAsync(message, map, ct),
            "ORU" => await HandleOruAsync(message, map, ct),
            _ => throw new Hl7MappingException($"Unsupported message type '{message.MessageType}'.")
        };

    private async Task<string> HandleAdtAsync(Hl7Message message, Hl7FieldMap map, CancellationToken ct)
    {
        var data = Hl7AdtMapper.Map(message, map);
        if (string.IsNullOrWhiteSpace(data.Mrn))
        {
            throw new Hl7MappingException("ADT message has no patient identifier (PID-3).");
        }

        if (data.TriggerEvent is "A18" or "A40")
        {
            return await HandleAdtMergeAsync(data, ct);
        }

        var patient = _merges is not null
            ? await _merges.FindByMrnAsync(data.Mrn, followMerge: true, ct)
            : await _patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == data.Mrn, ct);
        patient = await PatientMergeFollow.ResolveClinicalRecordAsync(_patients, patient, ct);
        if (patient is not null)
        {
            var clinical = PatientMergeRule.EvaluateClinicalUse(patient.Status);
            if (clinical.Severity == RuleSeverity.HardStop)
            {
                throw new Hl7MappingException(clinical.Message);
            }
        }

        // Before anything is applied: a visit number that is another patient's visit is refused (pass 60).
        if (await _encounters.VisitOwnerConflictAsync(patient?.Id, data.VisitNumber, data.Mrn, ct) is { } visitConflict)
        {
            throw new Hl7MappingException(visitConflict);
        }

        var created = false;
        if (patient is null)
        {
            patient = new Patient
            {
                MedicalRecordNumber = data.Mrn,
                LastName = data.LastName,
                FirstName = data.FirstName,
                MiddleName = data.MiddleName,
                DateOfBirth = data.DateOfBirth ?? default,
                Sex = data.Sex,
                Race = data.Race,
                Ethnicity = data.Ethnicity
            };
            await _patients.AddAsync(patient, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            created = true;
        }
        else
        {
            await ApplyPresentDemographicsAsync(patient, data, ct);
            _patients.Update(patient);
        }

        // An identifier already on another chart is a possible duplicate; the sender is told in the acknowledgment.
        string? duplicateNote = null;
        if (_aliasWriter is not null && data.OtherIdentifiers is { Count: > 0 } others)
        {
            var recorded = await _aliasWriter.RecordExternalIdentifiersAsync(
                patient.Id,
                patient.MedicalRecordNumber,
                others.Select(o => (o.Id, o.AssigningAuthority, o.TypeCode)),
                async (id, token) => (await _patients.GetByIdAsync(id, token))?.MedicalRecordNumber,
                ct);
            if (recorded.Added.Count > 0)
            {
                _audit?.Record(
                    AuditEventType.Update,
                    nameof(Patient),
                    patient.Id,
                    newValue: new { patient.MedicalRecordNumber, ExternalIdentifiers = recorded.Added },
                    reason: recorded.Conflicts.Count == 0
                        ? $"External identifiers recorded from ADT^{data.TriggerEvent} PID-3."
                        : $"External identifiers recorded from ADT^{data.TriggerEvent} PID-3; possible duplicate of {string.Join(", ", recorded.Conflicts.Select(c => c.OtherMrn).Distinct())}.");
                await _unitOfWork.SaveChangesAsync(ct);
            }

            if (recorded.Conflicts.Count > 0)
            {
                duplicateNote = $"Possible duplicate: {string.Join("; ", recorded.Conflicts.Select(c => $"{c.Value} is also on {c.OtherMrn}"))}; review on Possible duplicates.";
            }
        }

        var motherNote = await LinkMotherFromAdtAsync(patient, data, ct);
        var deathNote = await ApplyDeathAsync(patient, data, ct);
        motherNote = deathNote is null ? motherNote : motherNote is null ? deathNote : $"{motherNote} {deathNote}";

        var visitNote = await _encounters.UpsertVisitFromHl7Async(
            patient.Id,
            data.VisitNumber ?? string.Empty,
            data.AccountNumber,
            data.AdmitUtc,
            data.DischargeUtc,
            data.CurrentLocation,
            data.AttendingProviderId,
            data.AttendingProviderName,
            data.TriggerEvent,
            ct,
            data.PatientClass);

        var outcome = visitNote is not null
            ? (created ? $"Patient {data.Mrn} created. {visitNote}" : $"Patient {data.Mrn} updated. {visitNote}")
            : (created ? $"Patient {data.Mrn} created." : $"Patient {data.Mrn} updated.");
        outcome = motherNote is null ? outcome : $"{outcome} {motherNote}";
        return duplicateNote is null ? outcome : $"{outcome} {duplicateNote}";
    }

    /// <summary>
    /// PID-21 names the newborn's mother: link the infant's chart to hers when it has no mother yet and the link passes
    /// <see cref="MotherInfantLinkRule"/>. A different existing link is never replaced; an unknown mother or a refused link
    /// only adds a note to the message log. The message is never failed for it.
    /// </summary>
    private async Task<string?> LinkMotherFromAdtAsync(Patient infant, Hl7PatientData data, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(data.MotherMrn))
        {
            return null;
        }

        var motherMrn = data.MotherMrn.Trim();
        var mother = _merges is not null
            ? await _merges.FindByMrnAsync(motherMrn, followMerge: true, ct)
            : await _patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == motherMrn, ct);
        if (infant.MotherPatientId is long linked)
        {
            return mother is not null && mother.Id == linked
                ? null
                : $"PID-21 names mother {motherMrn}, but the chart is linked to another mother; check the link on the chart.";
        }

        if (mother is null)
        {
            return $"Mother {motherMrn} (PID-21) is not registered here; link her from the infant's chart once she is.";
        }

        var check = MotherInfantLinkRule.Evaluate(infant.Id, infant.Status, infant.DateOfBirth, mother.Id, mother.Status, mother.DateOfBirth, mother.MotherPatientId);
        if (check.Severity == RuleSeverity.HardStop)
        {
            return $"Mother {motherMrn} (PID-21) not linked: {check.Message}";
        }

        infant.MotherPatientId = mother.Id;
        _patients.Update(infant);
        _audit?.Record(
            AuditEventType.Update,
            nameof(Patient),
            infant.Id,
            oldValue: new { MotherPatientId = (long?)null },
            newValue: new { MotherPatientId = mother.Id, MotherMrn = mother.MedicalRecordNumber },
            reason: $"Mother linked from ADT^{data.TriggerEvent} PID-21: {mother.MedicalRecordNumber}.");
        await _unitOfWork.SaveChangesAsync(ct);
        return $"Mother {mother.MedicalRecordNumber} linked.";
    }

    private async Task<string> HandleAdtMergeAsync(Hl7PatientData data, CancellationToken ct)
    {
        if (_merges is null)
        {
            throw new Hl7MappingException("Patient merge is not configured for this inbound processor.");
        }

        if (string.IsNullOrWhiteSpace(data.PriorMrn))
        {
            throw new Hl7MappingException("ADT merge message has no prior patient identifier (MRG-1).");
        }

        if (string.Equals(data.Mrn, data.PriorMrn, StringComparison.OrdinalIgnoreCase))
        {
            throw new Hl7MappingException("ADT merge cannot use the same MRN for survivor and prior records.");
        }

        var survivor = await _merges.FindByMrnAsync(data.Mrn, followMerge: true, ct);
        if (survivor is null)
        {
            survivor = new Patient
            {
                MedicalRecordNumber = data.Mrn,
                LastName = data.LastName,
                FirstName = data.FirstName,
                MiddleName = data.MiddleName,
                DateOfBirth = data.DateOfBirth ?? default,
                Sex = data.Sex
            };
            await _patients.AddAsync(survivor, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }
        else
        {
            await ApplyPresentDemographicsAsync(survivor, data, ct);
            _patients.Update(survivor);
        }

        var duplicate = await _merges.FindByMrnAsync(data.PriorMrn, followMerge: false, ct);
        if (duplicate is null)
        {
            throw new Hl7MappingException($"Prior patient '{data.PriorMrn}' was not found; merge was not applied.");
        }

        var merged = await _merges.MergeFromHl7Async(
            survivor.Id,
            duplicate.Id,
            $"HL7 ADT^{data.TriggerEvent} merge of {data.PriorMrn} into {data.Mrn}.",
            ct);
        if (!merged.Succeeded)
        {
            throw new Hl7MappingException(merged.Error ?? "Patient merge failed.");
        }

        var visitNote = await _encounters.UpsertVisitFromHl7Async(
            merged.Value!.Id,
            data.VisitNumber ?? string.Empty,
            data.AccountNumber,
            data.AdmitUtc,
            data.DischargeUtc,
            data.CurrentLocation,
            data.AttendingProviderId,
            data.AttendingProviderName,
            data.TriggerEvent,
            ct,
            data.PatientClass);

        return visitNote is null
            ? $"Patient {data.PriorMrn} merged into {data.Mrn}."
            : $"Patient {data.PriorMrn} merged into {data.Mrn}. {visitNote}";
    }

    /// <summary>
    /// A later ADT may omit name, date of birth, or sex. Those blanks do not
    /// replace a value already on the chart. A stated value still updates it.
    /// When a stated name differs from the chart name, the previous display name
    /// is retained as <see cref="IdentityTokenType.PriorFullName"/>.
    /// </summary>
    /// <summary>
    /// See <see cref="PatientDeathRule"/> (pass 107): PID-30/PID-29 record or clear the patient's death on the chart,
    /// audited; a recorded death is raised to the blood bank with the units still reserved for the patient.
    /// </summary>
    private async Task<string?> ApplyDeathAsync(Patient patient, Hl7PatientData data, CancellationToken ct)
    {
        if (data.Deceased is not bool deceased
            || (deceased == patient.Deceased && (!deceased || data.DeceasedUtc is null || data.DeceasedUtc == patient.DeceasedUtc)))
        {
            return null;
        }

        var old = new { patient.Deceased, patient.DeceasedUtc };
        var newlyDeceased = deceased && !patient.Deceased;
        patient.Deceased = deceased;
        patient.DeceasedUtc = deceased ? data.DeceasedUtc ?? patient.DeceasedUtc : null;
        _patients.Update(patient);
        _audit?.Record(
            AuditEventType.Update,
            nameof(Patient),
            patient.Id,
            oldValue: old,
            newValue: new { patient.Deceased, patient.DeceasedUtc },
            reason: deceased ? $"Death recorded from ADT^{data.TriggerEvent} PID-29/PID-30." : $"Death cleared by ADT^{data.TriggerEvent} PID-30 = N.");
        await _unitOfWork.SaveChangesAsync(ct);

        if (!deceased)
        {
            return "Death cleared on the chart (PID-30 N).";
        }

        var reserved = new List<string>();
        if (_allocations is not null)
        {
            var unitIds = (await _allocations.ListAsync(a => a.PatientId == patient.Id && a.Status == AllocationStatus.Reserved, ct))
                .Select(a => a.BloodProductId).ToList();
            reserved = _units is null || unitIds.Count == 0
                ? unitIds.Select(id => $"unit {id}").ToList()
                : (await _units.ListAsync(u => unitIds.Contains(u.Id), ct)).Select(u => u.UnitNumber).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        }

        if (newlyDeceased && _alerts is not null)
        {
            await _alerts.RaiseAsync(PatientDeathRule.Alert(
                patient.Id, patient.MedicalRecordNumber, $"{patient.LastName}, {patient.FirstName}", patient.DeceasedUtc, reserved,
                $"{_clock.UtcNow:yyyyMMddHHmmss}"), ct);
        }

        return reserved.Count == 0
            ? "Death recorded on the chart."
            : $"Death recorded on the chart; {reserved.Count} reserved {(reserved.Count == 1 ? "unit" : "units")} to release.";
    }

    /// <summary>See <see cref="PatientIdentityChangeRule"/>: a changed date of birth or sex is raised to the blood bank.</summary>
    private async Task AlertIdentityChangeAsync(Patient patient, DateOnly oldBirth, Sex oldSex, CancellationToken ct)
    {
        if (_alerts is null || patient.Id == 0)
        {
            return;
        }

        var changes = PatientIdentityChangeRule.Changes(oldBirth, patient.DateOfBirth, oldSex.ToString(), patient.Sex.ToString());
        if (changes.Count == 0)
        {
            return;
        }

        var now = _clock.UtcNow;
        var tubes = _specimens is null
            ? []
            : (await _specimens.ListAsync(s => s.PatientId == patient.Id
                    && (s.Status == SpecimenStatus.Accepted || s.Status == SpecimenStatus.Received || s.Status == SpecimenStatus.Collected)
                    && (s.ExpiresUtc == null || s.ExpiresUtc > now), ct))
                .OrderBy(s => s.CollectedUtc)
                .Select(s => s.AccessionNumber)
                .ToList();
        await _alerts.RaiseAsync(PatientIdentityChangeRule.Alert(
            patient.Id, patient.MedicalRecordNumber, $"{patient.LastName}, {patient.FirstName}", changes, tubes,
            $"{now:yyyyMMddHHmmss}"), ct);
    }

    private async Task ApplyPresentDemographicsAsync(
        Patient patient,
        Hl7PatientData data,
        CancellationToken ct)
    {
        var nextLast = !string.IsNullOrWhiteSpace(data.LastName) ? data.LastName.Trim() : patient.LastName;
        var nextFirst = !string.IsNullOrWhiteSpace(data.FirstName) ? data.FirstName.Trim() : patient.FirstName;
        var nextMiddle = !string.IsNullOrWhiteSpace(data.MiddleName) ? data.MiddleName.Trim() : patient.MiddleName;

        if (_aliasWriter is not null)
        {
            var archived = await _aliasWriter.ArchivePriorNameIfChangedAsync(
                patient.Id,
                patient.LastName, patient.FirstName, patient.MiddleName,
                nextLast, nextFirst, nextMiddle,
                ct);
            if (archived is not null)
            {
                _audit?.Record(
                    AuditEventType.PatientAccess,
                    nameof(Patient),
                    patient.Id,
                    oldValue: new { patient.LastName, patient.FirstName, patient.MiddleName },
                    newValue: new
                    {
                        LastName = nextLast,
                        FirstName = nextFirst,
                        MiddleName = nextMiddle,
                        ArchivedPriorName = archived
                    },
                    reason: PatientHistoricalAliasRule.AdtArchiveReason);
            }
        }

        if (!string.IsNullOrWhiteSpace(data.LastName))
        {
            patient.LastName = data.LastName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(data.FirstName))
        {
            patient.FirstName = data.FirstName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(data.MiddleName))
        {
            patient.MiddleName = data.MiddleName.Trim();
        }

        var (oldBirth, oldSex) = (patient.DateOfBirth, patient.Sex);
        if (data.DateOfBirth is not null)
        {
            patient.DateOfBirth = data.DateOfBirth.Value;
        }

        if (data.Sex != Sex.Unknown)
        {
            patient.Sex = data.Sex;
        }

        await AlertIdentityChangeAsync(patient, oldBirth, oldSex, ct);

        // Like sex, a message without (or with an unmapped) race or ethnicity keeps what is on file.
        if (data.Race is not null)
        {
            patient.Race = data.Race;
        }

        if (data.Ethnicity is not null)
        {
            patient.Ethnicity = data.Ethnicity;
        }
    }

    public const string OrderPlacerOtherPatientCode = "ORM-PLACER-OTHER-PATIENT";

    private async Task<string> HandleOrmAsync(Hl7Message message, Hl7FieldMap map, CancellationToken ct)
    {
        var data = Hl7OrmMapper.Map(message, map);
        if (string.IsNullOrWhiteSpace(data.PlacerOrderId))
        {
            throw new Hl7MappingException("Order message has no placer order id (ORC-2/OBR-2).");
        }

        var patient = _merges is not null
            ? await _merges.FindByMrnAsync(data.Mrn, followMerge: true, ct)
            : await _patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == data.Mrn, ct);
        patient = await PatientMergeFollow.ResolveClinicalRecordAsync(_patients, patient, ct);
        if (patient is null)
        {
            throw new Hl7MappingException($"No patient found for MRN '{data.Mrn}'; order cannot be created.");
        }

        var clinical = PatientMergeRule.EvaluateClinicalUse(patient.Status);
        if (clinical.Severity == RuleSeverity.HardStop)
        {
            throw new Hl7MappingException(clinical.Message);
        }

        var existing = await _orders.FirstOrDefaultAsync(o => o.OrderNumber == data.PlacerOrderId, ct);

        // End-user testing pass 61: a cancel naming another patient's order number cancelled it, and a new order reusing
        // one was acknowledged as "already exists" while the new patient's order was never created. Results already check
        // this; orders now do, before anything is applied.
        if (existing is not null && existing.PatientId != patient.Id)
        {
            var owner = await _patients.GetByIdAsync(existing.PatientId, ct);
            var ownerText = owner is null ? $"patient {existing.PatientId}" : $"{owner.LastName}, {owner.FirstName} ({owner.MedicalRecordNumber})";
            throw new Hl7MappingException(
                $"{OrderPlacerOtherPatientCode}: Order '{data.PlacerOrderId}' belongs to {ownerText}, but this message is for {data.Mrn}. "
                + "Nothing was applied. Have the EHR send the order with its own number for this patient, or correct the patient, then replay.");
        }

        if (!OrderControlRule.IsNewOrder(data.OrderControl))
        {
            if (existing is null)
            {
                throw new Hl7MappingException($"Order control {data.OrderControl} for unknown order '{data.PlacerOrderId}'.");
            }

            // CA/DC take the same checks as a cancel on the chart (end-user testing pass 27): units still reserved for
            // the order refuse it, only test lines not yet verified are cancelled, and ORC-16 is kept as the reason.
            var applied = await _ordersService.ApplyInterfaceOrderControlAsync(existing, data.OrderControl, data.ControlReason, ct);
            if (!applied.Succeeded)
            {
                throw new Hl7MappingException(applied.Error ?? "Order control could not be applied.");
            }

            return $"Order {data.PlacerOrderId}: {applied.Value}";
        }

        if (existing is not null)
        {
            return $"Order {data.PlacerOrderId} already exists; not duplicated.";
        }

        var encounter = await _encounters.EnsureEncounterForHl7OrderAsync(patient.Id, data.VisitNumber, ct);
        var location = await _orderingLocationCatalog.EnsureFromHl7Async(
                data.OrderingLocationCode,
                // An order carries only the location code: passing it as the name would rename the ward to its code.
                name: null,
                department: null,
                ct)
            ?? await _locationRepo.FirstOrDefaultAsync(l => l.IsActive, ct)
            ?? await _locationRepo.FirstOrDefaultAsync(l => l.Code == "LEGACY", ct)
            ?? throw new Hl7MappingException("No ordering location configured; cannot create HL7 order.");

        var provider = await _orderingProviders.EnsureFromHl7Async(
            data.OrderingProviderId,
            data.OrderingProviderName,
            specialty: null,
            location: null,
            "HL7",
            ct);

        var testCode = string.IsNullOrWhiteSpace(data.TestCode)
            ? data.OrderType.ToString()
            : data.TestCode.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(data.TestCode) && _valueSets is not null)
        {
            var known = await _valueSets.ForAsync(InterfaceDataItemKeys.OrderTestCode, ct);
            if (!known.Any(k => string.Equals(k.Value, testCode, StringComparison.OrdinalIgnoreCase)))
            {
                // Listed for the interface team; the message goes to the error queue to be reprocessed once mapped.
                map.Translator.RecordMiss(InterfaceDataItemKeys.OrderTestCode, data.TestCode.Trim(), InterfaceTranslationDirection.Inbound);
                throw new Hl7MappingException(TestCodeTranslationRule.UnknownOrderCodeMessage(data.TestCode.Trim()));
            }

            // Pass 147: the code is the LIS's own test, grouper or product code, used as it came: not unmapped.
            map.Translator.ForgetMiss(InterfaceDataItemKeys.OrderTestCode, data.TestCode.Trim());
            if (_unmapped is not null)
            {
                await _unmapped.ResolveUsedAsIsAsync(InterfaceDataItemKeys.OrderTestCode, data.TestCode.Trim(), ct);
            }
        }
        // Pass 119: a code that is a blood product (and not a test or grouper) is a transfusion request: product lines,
        // one per unit, or one line for a volume in mL.
        IReadOnlyList<OrderLineInputDto> lines = [new OrderLineInputDto(OrderCategory.Test, testCode, null)];
        var product = _products is null ? null
            : await _products.FirstOrDefaultAsync(p => p.IsActive && p.ProductCode.ToUpper() == testCode, ct);
        var isTest = _valueSets is not null && (await _valueSets.ForAsync(InterfaceDataItemKeys.OrderTestCode, ct))
            .Any(k => k.Kind is "Test" or "Grouper" && string.Equals(k.Value, testCode, StringComparison.OrdinalIgnoreCase));
        if (product is not null && !isTest)
        {
            var (units, volumeMl, quantityError) = ProductOrderQuantityRule.Read(data.Quantity, data.QuantityUnits);
            if (quantityError is not null)
            {
                throw new Hl7MappingException(quantityError);
            }

            lines = Enumerable.Range(0, units)
                .Select(_ => new OrderLineInputDto(OrderCategory.Product, null, product.Id, RequestedVolumeMl: volumeMl))
                .ToList();
        }

        var createResult = await _ordersService.CreateFromHl7Async(patient.Id, new CreateOrderRequest(
            encounter.Id,
            location.Id,
            data.PlacerOrderId,
            lines,
            data.Priority,
            _clock.UtcNow,
            provider?.Id,
            OrderSource.Hl7,
            "HL7",
            null,
            NeededByUtc: data.NeededByUtc), ct);

        if (!createResult.Succeeded)
        {
            throw new Hl7MappingException(createResult.Error ?? "Failed to create HL7 order.");
        }

        // A repeat of an open test is said in the acknowledgment to the EHR too (the bench gets an alert, Cycle 654).
        var duplicate = createResult.Warnings.FirstOrDefault(w => w.Code == DuplicateTestOrderRule.Code);
        return duplicate is null
            ? $"Order {data.PlacerOrderId} created."
            : $"Order {data.PlacerOrderId} created. {duplicate.Message}";
    }

    /// <summary>
    /// A message holding only the facility's laboratory values (hemoglobin, platelets) for an
    /// order that is not ours is kept for display. Null means it is an ordinary result message.
    /// </summary>
    private async Task<string?> TryLabValuesAsync(Hl7Message message, Hl7FieldMap map, CancellationToken ct)
    {
        if (_labValues is null) return null;
        var codes = await _labValues.CodesAsync(ct);
        var rows = message.AllSegments("OBX").Select(o => (Code: First(o.Field(3)), Value: First(o.Field(5)), Unit: First(o.Field(6)), Status: o.Field(11).Trim().ToUpperInvariant(), Taken: o.Field(14))).ToList();
        if (rows.Count == 0 || codes.Count == 0 || rows.Any(r => !codes.ContainsKey(r.Code))) return null;
        var data = Hl7OruMapper.Map(message, map);
        if (data.PlacerOrderId is { } placer && await _orders.AnyAsync(o => o.OrderNumber == placer, ct)) return null;
        if (string.IsNullOrWhiteSpace(data.Mrn)) throw new Hl7MappingException("ORU message has no patient identifier (PID-3).");

        var patient = _merges is not null
            ? await _merges.FindByMrnAsync(data.Mrn, followMerge: true, ct)
            : await _patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == data.Mrn, ct);
        patient = await PatientMergeFollow.ResolveClinicalRecordAsync(_patients, patient, ct)
            ?? throw new Hl7MappingException($"No patient found for MRN '{data.Mrn}'; laboratory values cannot be kept.");
        var collected = Hl7AdtMapper.ParseHl7DateTime(message.Segment("OBR")?.Field(7) ?? string.Empty);
        var kept = 0;
        foreach (var row in rows)
        {
            // Only final and corrected values. A preliminary or withdrawn value is not shown to staff.
            if (row.Status is not ("" or "F" or "C") || !LabValueRule.TryValue(row.Value, out var value)) continue;
            var taken = Hl7AdtMapper.ParseHl7DateTime(row.Taken) ?? collected ?? throw new Hl7MappingException("The message gives no collection time (OBX-14 or OBR-7).");
            await _labValues.RecordFromInterfaceAsync(patient.Id, row.Code, codes[row.Code], value, row.Unit, taken, message.MessageControlId, ct);
            kept++;
        }

        return $"{kept} of {rows.Count} laboratory value(s) kept on the chart.";

        static string First(string field) => field.Split('^', 2)[0].Trim();
    }

    private async Task<string> HandleOruAsync(Hl7Message message, Hl7FieldMap map, CancellationToken ct)
    {
        if (await TryLabValuesAsync(message, map, ct) is { } kept) return kept;

        if (_results is null)
        {
            throw new Hl7MappingException("Interface result posting is not configured.");
        }

        var data = Hl7OruMapper.Map(message, map);
        if (string.IsNullOrWhiteSpace(data.Mrn))
        {
            throw new Hl7MappingException("ORU message has no patient identifier (PID-3).");
        }

        if (string.IsNullOrWhiteSpace(data.TestCode))
        {
            throw new Hl7MappingException("ORU message has no test code (OBR-4/OBX-3).");
        }

        if (string.IsNullOrWhiteSpace(data.Value))
        {
            throw new Hl7MappingException("ORU message has no result value (OBX-5).");
        }

        // OCD-019, a facility setting: which OBX-11 statuses post.
        var statusGate = InterfaceResultAcceptanceRule.Evaluate(data.ObxStatus,
            _policy is null ? null : await _policy.GetInboundResultStatusesAsync(ct));
        if (statusGate.Severity == RuleSeverity.HardStop)
        {
            throw new Hl7MappingException(statusGate.Message);
        }

        if (string.IsNullOrWhiteSpace(data.PlacerOrderId))
        {
            throw new Hl7MappingException("ORU message has no placer order id (ORC-2/OBR-2).");
        }

        var patient = _merges is not null
            ? await _merges.FindByMrnAsync(data.Mrn, followMerge: true, ct)
            : await _patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == data.Mrn, ct);
        patient = await PatientMergeFollow.ResolveClinicalRecordAsync(_patients, patient, ct);
        if (patient is null)
        {
            throw new Hl7MappingException($"No patient found for MRN '{data.Mrn}'; result cannot be posted.");
        }

        var clinical = PatientMergeRule.EvaluateClinicalUse(patient.Status);
        if (clinical.Severity == RuleSeverity.HardStop)
        {
            throw new Hl7MappingException(clinical.Message);
        }

        var order = await _orders.FirstOrDefaultAsync(o => o.OrderNumber == data.PlacerOrderId, ct);
        if (order is null)
        {
            throw new Hl7MappingException($"Order '{data.PlacerOrderId}' was not found; result cannot be posted.");
        }

        if (order.PatientId != patient.Id)
        {
            throw new Hl7MappingException(
                $"Order '{data.PlacerOrderId}' does not belong to patient '{data.Mrn}'.");
        }

        var orderGate = InterfaceResultAcceptanceRule.EvaluateOrder(order.Status);
        if (orderGate.Severity == RuleSeverity.HardStop)
        {
            throw new Hl7MappingException(orderGate.Message);
        }

        var specimen = await ResolveAcceptedSpecimenAsync(order.Id, patient.Id, ct);
        if (specimen is null && !string.IsNullOrWhiteSpace(data.SpecimenAccession))
        {
            specimen = await LinkNamedAcceptedSpecimenAsync(order.Id, patient.Id, data.SpecimenAccession, ct);
        }

        if (specimen is null)
        {
            throw new Hl7MappingException(
                $"Order '{data.PlacerOrderId}' has no accepted specimen; result cannot be posted.");
        }

        var posted = await _results.EnterFromInterfaceAsync(
            specimen.Id,
            order.Id,
            data.TestCode,
            data.Value,
            data.Units,
            data.Interpretation,
            message.MessageControlId,
            ct);
        if (!posted.Succeeded)
        {
            throw new Hl7MappingException(posted.Error ?? "Interface result could not be posted.");
        }

        return $"Result {data.TestCode} posted from interface as {posted.Value!.Status}.";
    }

    private async Task<Specimen?> ResolveAcceptedSpecimenAsync(long orderId, long patientId, CancellationToken ct)
    {
        if (_orderSpecimens is not null && _specimens is not null)
        {
            var links = await _orderSpecimens.ListAsync(l => l.OrderId == orderId, ct);
            var ids = links
                .OrderByDescending(l => l.IsPrimary)
                .Select(l => l.SpecimenId)
                .ToList();
            foreach (var id in ids)
            {
                var linked = await _specimens.GetByIdAsync(id, ct);
                if (linked is not null && linked.PatientId == patientId && linked.Status == SpecimenStatus.Accepted)
                {
                    return linked;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// When the order is not yet linked, an ORU that names an accepted accession for
    /// this patient is linked and used. A missing, foreign, or unaccepted accession
    /// does not post.
    /// </summary>
    private async Task<Specimen?> LinkNamedAcceptedSpecimenAsync(
        long orderId, long patientId, string accession, CancellationToken ct)
    {
        if (_specimens is null || _orderSpecimens is null)
        {
            return null;
        }

        var trimmed = accession.Trim();
        var matches = await _specimens.ListAsync(s => s.AccessionNumber == trimmed, ct);
        var specimen = matches.FirstOrDefault();
        if (specimen is null)
        {
            throw new Hl7MappingException($"Specimen '{trimmed}' was not found; result cannot be posted.");
        }

        if (specimen.PatientId != patientId)
        {
            throw new Hl7MappingException(
                $"Specimen '{trimmed}' does not belong to this patient; result cannot be posted.");
        }

        if (specimen.Status != SpecimenStatus.Accepted)
        {
            throw new Hl7MappingException(
                $"Specimen '{trimmed}' is {specimen.Status}; result cannot be posted.");
        }

        var existing = await _orderSpecimens.ListAsync(
            l => l.OrderId == orderId && l.SpecimenId == specimen.Id, ct);
        if (existing.Count == 0)
        {
            var others = await _orderSpecimens.ListAsync(l => l.OrderId == orderId, ct);
            await _orderSpecimens.AddAsync(new OrderSpecimen
            {
                OrderId = orderId,
                SpecimenId = specimen.Id,
                IsPrimary = others.Count == 0
            }, ct);
        }

        return specimen;
    }

    private async Task<string> HandleBpamAsync(Hl7Message message, Hl7FieldMap map, CancellationToken ct)
    {
        if (_bpam is null)
        {
            throw new Hl7MappingException("BPAM documentation is not configured.");
        }

        var data = Hl7BpamMapper.Map(message, map);

        // End-user testing pass 62: the transfusion was looked up under the MRN as sent, so after a chart merge a message
        // carrying the merged-away MRN found no issued unit, though the unit was issued to the same patient on the
        // surviving chart. Follow merges as every other message does.
        var mrn = data.Mrn;
        string? mergeNote = null;
        if (!string.IsNullOrWhiteSpace(mrn) && _merges is not null)
        {
            var patient = await PatientMergeFollow.ResolveClinicalRecordAsync(_patients, await _merges.FindByMrnAsync(mrn, followMerge: true, ct), ct);
            if (patient is not null)
            {
                var clinical = PatientMergeRule.EvaluateClinicalUse(patient.Status);
                if (clinical.Severity == RuleSeverity.HardStop)
                {
                    throw new Hl7MappingException(clinical.Message);
                }

                if (!string.Equals(patient.MedicalRecordNumber, mrn.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    mergeNote = $" MRN {mrn.Trim()} is merged into {patient.MedicalRecordNumber}; recorded there.";
                    mrn = patient.MedicalRecordNumber;
                }
            }
        }

        try
        {
            return await _bpam.DocumentFromHl7Async(new InterfaceTransfusionRequest(
                mrn,
                data.UnitNumber,
                data.Din,
                data.StartUtc,
                data.StopUtc,
                data.VolumeTransfused,
                data.Location,
                data.Transfusionist,
                data.ReactionSuspected), ct) + mergeNote;
        }
        catch (InvalidOperationException ex)
        {
            throw new Hl7MappingException(ex.Message);
        }
    }

    /// <summary>
    /// OCD-063: an OMB^O27 asks for a reserved unit to be sent now (or cancels that). The patient is found by MRN,
    /// following merges; the unit and the request are handled like a ward request in the LIS. Anything that cannot be
    /// resolved without guessing goes to the error queue with the reason.
    /// </summary>
    private async Task<string> HandleDispenseRequestAsync(Hl7Message message, Hl7FieldMap map, CancellationToken ct)
    {
        if (_dispenseRequests is null)
        {
            throw new Hl7MappingException("Dispense requests from the EHR are not configured.");
        }

        var data = Hl7DispenseRequestMapper.Map(message, map);
        if (string.IsNullOrWhiteSpace(data.Mrn))
        {
            throw new Hl7MappingException("Dispense request has no patient identifier (PID-3).");
        }

        var patient = _merges is not null
            ? await _merges.FindByMrnAsync(data.Mrn, followMerge: true, ct)
            : await _patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == data.Mrn, ct);
        patient = await PatientMergeFollow.ResolveClinicalRecordAsync(_patients, patient, ct);
        if (patient is null)
        {
            throw new Hl7MappingException($"No patient with MRN {data.Mrn}.");
        }

        var clinical = PatientMergeRule.EvaluateClinicalUse(patient.Status);
        if (clinical.Severity == RuleSeverity.HardStop)
        {
            throw new Hl7MappingException(clinical.Message);
        }

        try
        {
            return await _dispenseRequests.HandleAsync(new InterfaceDispenseRequest(
                patient.Id, data.Cancel, data.OrderNumber, data.Din, data.Destination, data.Requester,
                message.Get("MSH-10")), ct);
        }
        catch (InvalidOperationException ex)
        {
            throw new Hl7MappingException(ex.Message);
        }
    }

    private async Task<(Hl7FieldMap Map, long? EndpointId, bool Enabled)> ResolveInboundAsync(
        string messageType,
        long? requestedId,
        CancellationToken ct)
    {
        var fallbackType = messageType switch
        {
            "ADT" => InterfaceType.Adt,
            "ORM" or "OML" => InterfaceType.Orders,
            "RAS" or "BPS" or "OMB" => InterfaceType.Bpam,
            "ORU" => InterfaceType.Results,
            _ => InterfaceType.Adt
        };

        if (_endpoints is null)
        {
            return (Hl7FieldMap.Default(fallbackType, Hl7Direction.Inbound), requestedId, false);
        }

        InterfaceEndpoint? endpoint = null;
        if (requestedId is long id)
        {
            endpoint = await _endpoints.GetByIdAsync(id, ct);
        }

        if (endpoint is null)
        {
            var inbound = await _endpoints.ListAsync(
                e => e.IsEnabled && e.Direction == Hl7Direction.Inbound, ct);
            endpoint = inbound
                .Where(e => InterfaceTypeDefaults.SupportsMessageType(e.InterfaceType, messageType)
                    || e.MessageTypes.Contains(messageType, StringComparison.OrdinalIgnoreCase))
                .OrderBy(e => e.Name)
                .FirstOrDefault();
        }

        if (endpoint is null)
        {
            return (Hl7FieldMap.Default(fallbackType, Hl7Direction.Inbound), requestedId, false);
        }

        if (_mappings is not null)
        {
            var rows = await _mappings.ListAsync(m => m.EndpointId == endpoint.Id, ct);
            endpoint.FieldMappings = rows.ToList();
        }

        var map = Hl7FieldMap.From(endpoint);
        map.TimestampZone = endpoint.TimestampConvention == Hl7TimestampConvention.FacilityLocal ? _facilityZone?.Zone ?? FacilityTime.Zone : null;
        return (map, endpoint.Id, endpoint.IsEnabled);
    }

    /// <summary>What the mapping reads from a message: where each item was looked for, what was there, and what it becomes.</summary>
    public async Task<(long? EndpointId, IReadOnlyList<Hl7ReadField> Fields)> ReadFieldsAsync(Hl7Message message, long? endpointId, CancellationToken ct = default)
    {
        var (map, resolvedId, enabled) = await ResolveInboundAsync(message.MessageType, endpointId, ct);
        var fields = InterfaceDataItemCatalog.For(map.InterfaceType, map.Direction).Select(item => (item, Sent: map.Get(message, item.Key))).ToList();
        if (enabled) map.Translator = await LoadTranslatorAsync(resolvedId, ct);
        return (resolvedId, fields.Select(f => new Hl7ReadField(f.item.DisplayName, map.Path(f.item.Key), f.item.Required, f.Sent, map.Get(message, f.item.Key))).ToList());
    }

    /// <summary>The interface's translations (its overrides over the global rows), a grouper before a test.</summary>
    private async Task<InterfaceValueTranslator> LoadTranslatorAsync(long? endpointId, CancellationToken ct)
    {
        if (_translations is null)
        {
            return InterfaceValueTranslator.Empty;
        }

        var rows = await _translations.ListAsync(ct);
        var groupers = _valueSets is null ? null : await _valueSets.GrouperCodesAsync(ct);
        return InterfaceValueTranslator.From(rows, endpointId, groupers is null ? null : groupers.Contains);
    }

    /// <summary>Lists the values this message needed that had no translation, for the interface team.</summary>
    private async Task RecordMissesAsync(InterfaceValueTranslator translator, long? endpointId, string? controlId, CancellationToken ct)
    {
        if (_unmapped is not null && translator.Misses.Count > 0)
        {
            await _unmapped.RecordAsync(translator.Misses, endpointId, controlId, ct);
        }
    }
}

/// <summary>An application-level mapping/execution failure that yields an AE (retryable) NAK.</summary>
public sealed class Hl7MappingException(string message) : Exception(message);
