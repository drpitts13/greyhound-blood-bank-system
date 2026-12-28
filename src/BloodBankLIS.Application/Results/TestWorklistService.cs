using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.Rules.Config;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Application.Results;

/// <summary>
/// Queries order-driven test work items for patient tabs and the global pending worklist.
/// </summary>
public sealed class TestWorklistService
{
    private readonly IRepository<Order> _orders;
    private readonly IRepository<OrderLine> _orderLines;
    private readonly IRepository<OrderSpecimen> _orderSpecimens;
    private readonly IRepository<Specimen> _specimens;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<PatientBloodTypeHistory> _bloodTypes;
    private readonly IRepository<AntibodyHistory> _antibodies;
    private readonly IRepository<TestResult> _results;
    private readonly IRepository<TestDefinition> _testDefinitions;
    private readonly IRepository<SpecimenTypeDefinition> _specimenTypes;
    private readonly IClock _clock;
    private readonly ElectronicCrossmatchEligibilityService? _eligibility;
    private readonly IRepository<AntibodyIdentificationWorkup>? _workups;
    private readonly FacilityPolicyService? _policy;
    private readonly IRepository<BenchAssignment>? _assignments;

    private readonly Inventory.ReagentQcService? _reagentQc;

    private readonly Inventory.EquipmentService? _equipmentService;

    public TestWorklistService(
        IRepository<Order> orders,
        IRepository<OrderLine> orderLines,
        IRepository<OrderSpecimen> orderSpecimens,
        IRepository<Specimen> specimens,
        IRepository<Patient> patients,
        IRepository<PatientBloodTypeHistory> bloodTypes,
        IRepository<AntibodyHistory> antibodies,
        IRepository<TestResult> results,
        IRepository<TestDefinition> testDefinitions,
        IRepository<SpecimenTypeDefinition> specimenTypes,
        IClock clock,
        ElectronicCrossmatchEligibilityService? eligibility = null,
        IRepository<AntibodyIdentificationWorkup>? workups = null,
        FacilityPolicyService? policy = null,
        IRepository<BenchAssignment>? assignments = null,
        Inventory.ReagentQcService? reagentQc = null,
        Inventory.EquipmentService? equipment = null)
    {
        _equipmentService = equipment;
        _reagentQc = reagentQc;
        _orders = orders;
        _orderLines = orderLines;
        _orderSpecimens = orderSpecimens;
        _specimens = specimens;
        _patients = patients;
        _bloodTypes = bloodTypes;
        _antibodies = antibodies;
        _results = results;
        _testDefinitions = testDefinitions;
        _specimenTypes = specimenTypes;
        _clock = clock;
        _eligibility = eligibility;
        _workups = workups;
        _policy = policy;
        _assignments = assignments;
    }

    public Task<IReadOnlyList<TestWorkItemDto>> ListForPatientAsync(
        long patientId,
        TestWorklistFilter filter = TestWorklistFilter.Pending,
        string? search = null,
        CancellationToken ct = default) =>
        ListInternalAsync(patientId, specimenId: null, filter, pendingOnly: false, search, ct);

    public Task<IReadOnlyList<TestWorkItemDto>> ListForSpecimenAsync(
        long specimenId,
        TestWorklistFilter filter = TestWorklistFilter.All,
        CancellationToken ct = default) =>
        ListInternalAsync(patientId: null, specimenId, filter, pendingOnly: false, search: null, ct);

    public Task<IReadOnlyList<TestWorkItemDto>> ListPendingGlobalAsync(CancellationToken ct = default) =>
        ListInternalAsync(patientId: null, specimenId: null, TestWorklistFilter.Pending, pendingOnly: true, search: null, ct);

    /// <summary>Pending tests past their turnaround time. Skips the electronic crossmatch check, so a scan can run it often.</summary>
    public async Task<IReadOnlyList<TestWorkItemDto>> ListOverdueAsync(CancellationToken ct = default) =>
        (await ListInternalAsync(null, null, TestWorklistFilter.Pending, pendingOnly: true, search: null, ct, withEligibility: false))
        .Where(i => i.Overdue).ToList();

    private async Task<IReadOnlyList<TestWorkItemDto>> ListInternalAsync(
        long? patientId,
        long? specimenId,
        TestWorklistFilter filter,
        bool pendingOnly,
        string? search,
        CancellationToken ct,
        bool withEligibility = true)
    {
        if (specimenId is > 0)
        {
            var specimen = await _specimens.GetByIdAsync(specimenId.Value, ct);
            if (specimen is null)
            {
                return Array.Empty<TestWorkItemDto>();
            }

            patientId ??= specimen.PatientId;
            if (specimen.PatientId != patientId)
            {
                return Array.Empty<TestWorkItemDto>();
            }
        }

        var orders = patientId.HasValue
            ? await _orders.ListAsync(o => o.PatientId == patientId.Value, ct)
            : await _orders.ListAsync(ct);

        if (specimenId is > 0)
        {
            var linkedOrderIds = (await _orderSpecimens.ListAsync(os => os.SpecimenId == specimenId.Value, ct))
                .Select(os => os.OrderId)
                .ToHashSet();
            orders = orders.Where(o => linkedOrderIds.Contains(o.Id)).ToList();
        }

        if (filter == TestWorklistFilter.Pending)
        {
            orders = orders
                .Where(o => o.Status is not (OrderStatus.Cancelled or OrderStatus.Discontinued))
                .ToList();
        }

        if (pendingOnly)
        {
            orders = orders
                .Where(o => o.Status is not (OrderStatus.Completed or OrderStatus.Cancelled or OrderStatus.Discontinued or OrderStatus.OnHold))
                .ToList();
        }

        var orderIds = orders.Select(o => o.Id).ToList();
        if (orderIds.Count == 0)
        {
            return Array.Empty<TestWorkItemDto>();
        }

        var lines = await _orderLines.ListAsync(
            l => orderIds.Contains(l.OrderId) && l.IsActive && l.LineCategory == OrderCategory.Test, ct);
        var links = await _orderSpecimens.ListAsync(os => orderIds.Contains(os.OrderId), ct);
        var specimenIds = links.Select(l => l.SpecimenId).Distinct().ToList();
        if (specimenId is > 0 && !specimenIds.Contains(specimenId.Value))
        {
            specimenIds.Add(specimenId.Value);
        }
        var specimens = specimenIds.Count == 0
            ? new Dictionary<long, Specimen>()
            : (await _specimens.ListAsync(s => specimenIds.Contains(s.Id), ct)).ToDictionary(s => s.Id);

        var patientIds = orders.Select(o => o.PatientId).Distinct().ToList();
        var patients = (await _patients.ListAsync(p => patientIds.Contains(p.Id), ct))
            .ToDictionary(p => p.Id);
        var currentTypes = (await _bloodTypes.ListAsync(h => patientIds.Contains(h.PatientId) && h.IsCurrent, ct))
            .GroupBy(h => h.PatientId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(h => h.Id).First());
        var antibodyRows = (await _antibodies.ListAsync(a => patientIds.Contains(a.PatientId), ct))
            .GroupBy(a => a.PatientId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.IsActive).ThenBy(a => a.AntibodySpecificity).ToList());
        var openWorkupIds = _workups is null
            ? new Dictionary<long, long>()
            : (await _workups.ListAsync(
                    w => patientIds.Contains(w.PatientId)
                         && (w.Status == AntibodyWorkupStatus.InProgress
                             || w.Status == AntibodyWorkupStatus.PendingInterpretation
                             || w.Status == AntibodyWorkupStatus.PendingSupervisorReview),
                    ct))
                .GroupBy(w => w.PatientId)
                .ToDictionary(g => g.Key, g => g.OrderBy(w => w.Id).First().Id);
        var eligibility = new Dictionary<long, ElectronicCrossmatchEligibilityDto>();
        if (_eligibility is not null && withEligibility)
        {
            foreach (var id in patientIds)
            {
                var assessed = await _eligibility.AssessAsync(id, ct);
                if (assessed is not null)
                {
                    eligibility[id] = assessed;
                }
            }
        }

        var primarySpecimenByOrder = links
            .GroupBy(l => l.OrderId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.IsPrimary).First().SpecimenId);

        var orderById = orders.ToDictionary(o => o.Id);
        var testCodes = lines.Select(l => l.TestCode!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var testDefs = testCodes.Count == 0
            ? new Dictionary<string, TestDefinition>(StringComparer.OrdinalIgnoreCase)
            : (await _testDefinitions.ListAsync(t => t.IsActive && testCodes.Contains(t.Code), ct))
                .GroupBy(t => t.Code, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(t => t.Version).First(), StringComparer.OrdinalIgnoreCase);
        var specimenTypeDefs = (await _specimenTypes.ListAsync(t => t.IsActive && !t.IsDraft, ct))
            .ToDictionary(t => t.Code, StringComparer.OrdinalIgnoreCase);

        var results = await _results.ListAsync(
            r => r.OrderId != null && orderIds.Contains(r.OrderId.Value), ct);
        var currentResults = BuildCurrentResults(results);
        var resultVersions = results.ToDictionary(
            r => r.Id,
            r => new ReflexTriggerChangeRule.ResultVersion(r.Id, r.SupersededByResultId, r.Status, r.Value, r.Interpretation));

        // Same read as ResultService.VerifyAsync, so the Verify button matches what the server allows.
        // Fail closed: a missing policy service still blocks ABO self-verify.
        var blockAboSelfVerify = _policy is null || await _policy.GetBlockAboSelfVerifyAsync(ct);
        var deadlineWindow = TimeSpan.FromHours(_policy is null ? 12 : await _policy.GetNearExpiryWarningHoursAsync(ct));

        var statMinutes = _policy is null ? 0 : await _policy.GetStatTurnaroundMinutesAsync(ct);
        var routineMinutes = _policy is null ? 0 : await _policy.GetRoutineTurnaroundMinutesAsync(ct);
        var lineIds = lines.Select(l => l.Id).ToList();
        var assignedTo = _assignments is null
            ? new Dictionary<long, string>()
            : (await _assignments.ListAsync(a => a.AssignedTo != null && lineIds.Contains(a.OrderLineId), ct))
                .ToDictionary(a => a.OrderLineId, a => a.AssignedTo!);

        var items = new List<TestWorkItemDto>();
        // Facility settings for results on expired specimens (OCD-051, OCD-093, OCD-058; each default on).
        var expirySettings = _policy is null
            ? (Corrections: true, Entered: true, ReactionWorkup: true)
            : (Corrections: await _policy.GetCorrectAfterSpecimenExpiryAsync(ct),
                Entered: await _policy.GetVerifyAfterSpecimenExpiryAsync(ct),
                ReactionWorkup: await _policy.GetReactionWorkupOnExpiredSpecimenAsync(ct));
        // OCD-095 (default on): a specimen type the test does not accept is entered with an override, not refused.
        var specimenTypeOverride = _policy is null || await _policy.GetSpecimenTypeOverrideAsync(ct);
        // OCD-091 (crossmatches revised 2026-12-20): a crossmatch read on paper is not entered on a specimen expired since
        // unless the facility allows it; by default the specimen is extended on the chart first.
        var paperXmOnExpired = _policy is null
            ? ExpiredSpecimenBackEntryRule.DefaultRequirement(ExpiredSpecimenBackEntryRule.Kind.Crossmatch)
            : await _policy.GetPaperResultOnExpiredSpecimenAsync(ExpiredSpecimenBackEntryRule.Kind.Crossmatch, ct);
        foreach (var line in lines.OrderByDescending(l => orderById[l.OrderId].OrderedUtc).ThenBy(l => l.LineNumber))
        {
            if (string.IsNullOrWhiteSpace(line.TestCode))
            {
                continue;
            }

            var order = orderById[line.OrderId];
            patients.TryGetValue(order.PatientId, out var patient);

            long resolvedSpecimenId;
            if (specimenId is > 0)
            {
                resolvedSpecimenId = specimenId.Value;
            }
            else
            {
                primarySpecimenByOrder.TryGetValue(order.Id, out resolvedSpecimenId);
            }

            Specimen? specimen = null;
            if (resolvedSpecimenId > 0)
            {
                specimens.TryGetValue(resolvedSpecimenId, out specimen);
            }

            var resultKey = BuildResultKey(order.Id, line.TestCode, resolvedSpecimenId);
            currentResults.TryGetValue(resultKey, out var current);

            var isPending = current is null
                || current.Status is ResultStatus.Entered or ResultStatus.Corrected or ResultStatus.PendingVerification or ResultStatus.Invalidated;
            var isCompleted = current?.Status == ResultStatus.Verified;
            var orderClosed = order.Status is OrderStatus.Cancelled or OrderStatus.Discontinued;
            if (orderClosed && !isCompleted)
            {
                continue;
            }

            if (filter == TestWorklistFilter.Pending && !isPending)
            {
                continue;
            }

            if (filter == TestWorklistFilter.Completed && !isCompleted)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var q = search.Trim();
                var matches =
                    line.LineName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || line.TestCode.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || order.OrderNumber.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || (specimen?.AccessionNumber.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false);
                if (!matches)
                {
                    continue;
                }
            }

            var (canEnter, blockReason, specimenTypeMismatch) = EvaluateEntryGate(
                specimen,
                line.TestCode!,
                testDefs.GetValueOrDefault(line.TestCode!)?.RequiredSpecimenType,
                specimenTypeDefs,
                VerificationDeadlineRule.AllowsExpiredSpecimen(current?.Status, current?.EnteredUtc, current?.TestedUtc, specimen?.ExpiresUtc,
                        expirySettings.Corrections, expirySettings.Entered)
                    || ReactionWorkupSpecimenRule.AllowsExpiredSpecimen(order.OrderType, expirySettings.ReactionWorkup),
                specimenTypeOverride);
            var expiredOnly = !canEnter && specimen is not null && EvaluateEntryGate(
                specimen, line.TestCode!, testDefs.GetValueOrDefault(line.TestCode!)?.RequiredSpecimenType, specimenTypeDefs, allowExpired: true,
                specimenTypeOverride: specimenTypeOverride).CanEnter;
            var lineIsCrossmatch = string.Equals(line.TestCode, ResultService.CrossmatchTestCode, StringComparison.OrdinalIgnoreCase)
                || (testDefs.GetValueOrDefault(line.TestCode!) is { } xmDef && TestDefinitionValidator.IsCrossmatchResultType(xmDef.ResultValueType));
            if (expiredOnly && lineIsCrossmatch && paperXmOnExpired <= 0)
            {
                expiredOnly = false;
                blockReason = ExpiredSpecimenBackEntryRule.EvaluateTime(ExpiredSpecimenBackEntryRule.Kind.Crossmatch, _clock.UtcNow,
                    specimen!.ExpiresUtc, [], paperXmOnExpired).Message;
            }

            if (OrderControlRule.BlocksResultEntry(order.Status))
            {
                canEnter = false;
                expiredOnly = false;
                specimenTypeMismatch = null;
                blockReason = OrderControlRule.ResultEntryHoldMessage(order.OrderNumber);
            }
            currentTypes.TryGetValue(order.PatientId, out var currentType);
            antibodyRows.TryGetValue(order.PatientId, out var history);
            eligibility.TryGetValue(order.PatientId, out var exm);
            openWorkupIds.TryGetValue(order.PatientId, out var openWorkupId);
            // Pass 123: any test that types the patient (the neonatal type too) is checked against the type on file.
            var lineDef = testDefs.GetValueOrDefault(line.TestCode!);
            var patientTyping = PatientTypingTestRule.Is(line.TestCode, lineDef?.ResultValueType, lineDef?.ContributesToAboRhHistory ?? false);
            var (aboRhDeltaHold, aboRhDeltaDetail) = EvaluateAboRhDelta(patientTyping, current, currentType);
            var due = isPending
                ? TurnaroundRule.Due(TurnaroundRule.ClockStart(specimen?.ReceivedUtc, order.OrderedUtc), order.Priority, statMinutes, routineMinutes)
                : null;
            items.Add(new TestWorkItemDto(
                line.Id,
                order.Id,
                order.PatientId,
                patient is null ? "—" : $"{patient.LastName}, {patient.FirstName}",
                patient?.MedicalRecordNumber ?? "—",
                line.TestCode,
                line.LineName,
                order.OrderNumber,
                order.Priority,
                order.OrderedUtc,
                specimen?.AccessionNumber,
                resolvedSpecimenId > 0 ? resolvedSpecimenId : null,
                specimen?.Status,
                specimen?.ExpiresUtc,
                specimen?.ExpiresUtc is DateTime expires && expires <= _clock.UtcNow,
                currentType?.BloodType.ToString(),
                history is { Count: > 0 },
                FormatAntibodySummary(history),
                current?.Id,
                current?.Status,
                current?.Value,
                current?.Interpretation,
                current?.Source,
                canEnter,
                blockReason,
                exm?.Eligible ?? false,
                exm?.FacilityAllowsElectronicCrossmatch ?? false,
                exm?.BlockingReason,
                exm?.Criteria.FirstOrDefault(c =>
                    !c.Satisfied && c.Code != ElectronicCrossmatchEligibilityRule.FacilityCode)?.Detail,
                openWorkupId > 0,
                openWorkupId > 0 ? openWorkupId : null,
                current?.EnteredBy,
                aboRhDeltaHold,
                aboRhDeltaDetail,
                line.Comment,
                blockAboSelfVerify,
                VerificationDeadlineRule.Notice(current?.Status, specimen?.ExpiresUtc, _clock.UtcNow, deadlineWindow),
                specimen?.Barcode,
                order.OrderType == OrderType.TransfusionReactionWorkup,
                SpecimenStorageLocation: specimen?.StorageLocation,
                CurrentResultSourceDetail: current?.Source is ResultSource.Instrument or ResultSource.Interface or ResultSource.Manual
                    ? ResultSourceDetail.For(current.SourceReference)
                    : null,
                ReflexFrom: TestWorklistView.ReflexLabel(line.ReflexFromTestCode, line.ReflexFromValue),
                ReflexTriggerNotice: line.ReflexFromResultId is long triggerId
                    ? ReflexTriggerChangeRule.Notice(triggerId, line.ReflexFromTestCode, line.ReflexFromValue, line.TestCode, resultVersions)
                    : null,
                DueUtc: due,
                Overdue: due <= _clock.UtcNow,
                AssignedTo: assignedTo.GetValueOrDefault(line.Id)) { SpecimenExpiredOnly = expiredOnly, PatientTyping = patientTyping, SpecimenTypeMismatch = specimenTypeMismatch });
        }

        // The verifier sees the reagent lots a hand-entered result was tested with.
        if (_reagentQc is not null)
        {
            var lots = await _reagentQc.LotLabelsForResultsAsync(items.Where(i => i.CurrentResultId is not null).Select(i => i.CurrentResultId!.Value), ct);
            if (lots.Count > 0)
            {
                items = items.Select(i => i.CurrentResultId is long id && lots.TryGetValue(id, out var labels)
                    ? i with { CurrentResultReagentLots = labels }
                    : i).ToList();
            }
        }

        // Pass 75: and the equipment used, marked when it was out of service or due a check.
        if (_equipmentService is not null)
        {
            var used = await _equipmentService.LabelsForResultsAsync(items.Where(i => i.CurrentResultId is not null).Select(i => i.CurrentResultId!.Value), ct);
            if (used.Count > 0)
            {
                items = items.Select(i => i.CurrentResultId is long id && used.TryGetValue(id, out var labels)
                    ? i with { CurrentResultEquipment = labels }
                    : i).ToList();
            }
        }

        // Rush tests past the facility's STAT target are marked and come first, the longest waiting first. The clock is the
        // one the due time uses: receipt of the specimen, or the order when the test was added later.
        if (_policy is not null && statMinutes <= 0)
        {
            // Pass 324: say the target is not set rather than leave rush work untimed without a word.
            items = items.Select(i => i with { TurnaroundTargetNotSet = true }).ToList();
        }

        items = items.Select(i => i.Overdue && i.DueUtc is DateTime dueAt
            ? i with { TurnaroundNotice = RushTurnaroundRule.Notice(i.Priority, dueAt.AddMinutes(-statMinutes), i.CurrentResultStatus, statMinutes, _clock.UtcNow) }
            : i).ToList();

        // Results that stop being verifiable when their specimen expires come right after rush work.
        return items
            .OrderBy(i => TurnaroundRule.IsRush(i.Priority) ? 0 : 1)
            .ThenBy(i => i.TurnaroundNotice is null ? 1 : 0)
            .ThenBy(i => i.TurnaroundNotice is null ? DateTime.MinValue : i.OrderedUtc)
            .ThenBy(i => i.VerificationDeadlineNotice is null ? 1 : 0)
            .ThenBy(i => i.VerificationDeadlineNotice is null ? DateTime.MaxValue : i.SpecimenExpiresUtc ?? DateTime.MaxValue)
            .ThenByDescending(i => i.OrderedUtc)
            .ThenBy(i => i.TestCode, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static (bool Hold, string? Detail) EvaluateAboRhDelta(
        bool patientTyping,
        TestResult? current,
        PatientBloodTypeHistory? currentType)
    {
        if (!patientTyping
            || current is null
            || !AboRhResultValue.TryParse(current.Value, out var entered))
        {
            return (false, null);
        }

        var delta = AboRhDeltaRule.Evaluate(currentType?.BloodType, entered);
        return delta.Severity == RuleSeverity.Warning
            ? (true, delta.Message)
            : (false, null);
    }

    private (bool CanEnter, string? BlockReason, string? SpecimenTypeMismatch) EvaluateEntryGate(
        Specimen? specimen,
        string testCode,
        string? requiredSpecimenType,
        IReadOnlyDictionary<string, SpecimenTypeDefinition> specimenTypeDefs,
        bool allowExpired = false,
        bool specimenTypeOverride = false)
    {
        if (specimen is null)
        {
            return (false, "No specimen is linked to this order. Accession a specimen and link it before entering results.", null);
        }

        // A rejected or cancelled tube: say why, and that a new specimen is needed (the row offers Accession).
        if (SpecimenRecollectionRule.NeedsRecollection(specimen.Status))
        {
            return (false, SpecimenRecollectionRule.BlockReason(specimen.AccessionNumber, specimen.Status, specimen.RejectionReason), null);
        }

        // Same rule as ResultService: a pending correction is not stopped by expiration (OCD-051).
        if (specimen.Status != SpecimenStatus.Accepted
            && !(allowExpired && specimen.Status == SpecimenStatus.Expired))
        {
            return (false, $"Specimen {specimen.AccessionNumber} is {specimen.Status}; only Accepted specimens allow result entry.", null);
        }

        if (!allowExpired && specimen.ExpiresUtc.HasValue && specimen.ExpiresUtc.Value <= _clock.UtcNow)
        {
            return (false, $"Specimen {specimen.AccessionNumber} has expired.", null);
        }

        var excluded = specimenTypeDefs.TryGetValue(specimen.SpecimenType, out var typeDef)
            ? SpecimenTypeExcludedTests.Parse(typeDef.ExcludedTestCodesJson).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var compatibility = SpecimenTypeCompatibilityRule.Evaluate(
            specimen.SpecimenType,
            testCode,
            requiredSpecimenType,
            excluded);

        if (compatibility.IsHardStopped)
        {
            var mismatch = string.Join(" ", compatibility.HardStops.Select(h => h.Message));
            return specimenTypeOverride ? (true, null, mismatch) : (false, mismatch, null);
        }

        return (true, null, null);
    }

    private static string? FormatAntibodySummary(IReadOnlyList<AntibodyHistory>? history)
    {
        if (history is not { Count: > 0 })
        {
            return null;
        }

        // One wording with the chart header: an antibody known only from another facility's report says so.
        return string.Join(", ", history.Select(a =>
            OutsideAntibodyReportRule.HistoryEntry(a.AntibodySpecificity, a.IsActive, a.ReportingFacility, a.IdentifiedOn, a.ConfirmedUtc is not null)));
    }

    private static string BuildResultKey(long orderId, string testCode, long specimenId) =>
        $"{orderId}|{testCode.ToUpperInvariant()}|{specimenId}";

    private static Dictionary<string, TestResult> BuildCurrentResults(IReadOnlyList<TestResult> results) =>
        results
            .Where(r => r.OrderId.HasValue && r.SupersededByResultId == null)
            .GroupBy(r => BuildResultKey(r.OrderId!.Value, r.TestCode, r.SpecimenId))
            .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.Version).First());
}
