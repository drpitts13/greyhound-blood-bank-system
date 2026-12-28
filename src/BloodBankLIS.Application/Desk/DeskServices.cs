using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Issuing;
using BloodBankLIS.Application.Modifications;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Desk;

// ---- Holds ----

public sealed record HoldDto(long AllocationId, long BloodUnitId, string UnitNumber, string Product, string BloodType, DateTime UnitExpiresUtc, long PatientId, string PatientName, string Mrn, DateTime HeldUtc, string HeldBy, DateTime? EndsUtc, HoldState State);

public sealed record HoldListDto(bool AutoRelease, IReadOnlyList<HoldDto> Holds);

public sealed record ExtendHoldRequest(DateTime UntilUtc);

public sealed class HoldService(
    IRepository<Allocation> allocations, IRepository<BloodUnit> units, IRepository<ProductType> products, IRepository<Patient> patients,
    FacilityPolicyService policy, CompatibilityService compatibility, IUnitOfWork unitOfWork, IClock clock)
{
    /// <summary>Every unit held for a patient, the soonest to end first.</summary>
    public async Task<HoldListDto> ListAsync(CancellationToken ct = default)
    {
        var (hours, notice) = (await policy.GetIntAsync(FacilityPolicyKeys.HoldHours, 72, ct), await policy.GetIntAsync(FacilityPolicyKeys.HoldNoticeHours, 12, ct));
        var held = await allocations.ListAsync(a => a.Status == AllocationStatus.Reserved, ct);
        var unitIds = held.Select(a => a.BloodProductId).Distinct().ToList();
        var patientIds = held.Select(a => a.PatientId).Distinct().ToList();
        var unitById = (await units.ListAsync(u => unitIds.Contains(u.Id), ct)).ToDictionary(u => u.Id);
        var productById = (await products.ListAsync(ct)).ToDictionary(p => p.Id, p => p.Name);
        var people = (await patients.ListAsync(p => patientIds.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        var now = clock.UtcNow;
        var rows = from a in held
                   let ends = HoldRule.EndsUtc(a, hours)
                   let unit = unitById[a.BloodProductId]
                   let p = people[a.PatientId]
                   orderby ends ?? DateTime.MaxValue, a.Id
                   select new HoldDto(a.Id, unit.Id, unit.UnitNumber, productById.GetValueOrDefault(unit.ProductTypeId, "Unknown"), unit.BloodType.ToString(), unit.ExpiresUtc,
                       p.Id, $"{p.LastName}, {p.FirstName}", p.MedicalRecordNumber, a.AllocatedUtc, a.AllocatedBy, ends, HoldRule.State(ends, now, notice));
        return new HoldListDto(await policy.GetBoolAsync(FacilityPolicyKeys.HoldAutoRelease, false, ct), rows.ToList());
    }

    public async Task<OperationResult<Allocation>> ExtendAsync(long id, DateTime untilUtc, CancellationToken ct = default)
    {
        if (await allocations.GetByIdAsync(id, ct) is not { Status: AllocationStatus.Reserved } row) return OperationResult<Allocation>.Fail("This unit is no longer held.");
        var unit = await units.GetByIdAsync(row.BloodProductId, ct);
        if (HoldRule.ExtendProblem(untilUtc, clock.UtcNow, unit!.ExpiresUtc) is { } problem) return OperationResult<Allocation>.Fail(problem);
        row.ExpiresUtc = untilUtc;
        allocations.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Allocation>.Ok(row);
    }

    /// <summary>Runs on the scheduler. Does nothing unless the facility turned automatic release on.</summary>
    public async Task<(int Released, IReadOnlyList<string> Problems)> ReleaseEndedAsync(CancellationToken ct = default)
    {
        if (!await policy.GetBoolAsync(FacilityPolicyKeys.HoldAutoRelease, false, ct)) return (0, []);
        var (released, problems) = (0, new List<string>());
        foreach (var hold in (await ListAsync(ct)).Holds.Where(h => h.State == HoldState.Ended))
        {
            var result = await compatibility.ReleaseEndedHoldAsync(hold.AllocationId, ct);
            if (result.Succeeded) released++;
            else problems.Add($"{hold.UnitNumber}: {result.Error ?? string.Join(" ", result.Evaluation!.Results.Select(r => r.Message))}");
        }

        return (released, problems);
    }
}

// ---- Preparation ----

public sealed record RequestPreparationRequest(long BloodUnitId, ModificationType Type, DateTime NeededByUtc, string? Comment);

public sealed record StartPreparationRequest(int Minutes);

/// <param name="TaskId">Null for work an order asked for, which is finished from the order.</param>
public sealed record PreparationRowDto(
    long? TaskId, long? OrderActionId, long BloodUnitId, string UnitNumber, string Product, string BloodType, ModificationType Type, string? For, DateTime? NeededByUtc, string? Comment,
    string RequestedBy, DateTime RequestedUtc, DateTime? StartedUtc, string? StartedBy, DateTime? ReadyUtc, bool IsLate, string RecordLink);

public sealed record PreparationDoneDto(string UnitNumber, ModificationType Type, DateTime PerformedUtc, string PerformedBy, DateTime? NeededByUtc);

public sealed record PreparationBoardDto(IReadOnlyList<PreparationRowDto> Open, IReadOnlyList<PreparationDoneDto> Done, IReadOnlyDictionary<ModificationType, int> UsualMinutes);

/// <summary>
/// Units waiting to be thawed, washed, irradiated, or divided. The board only times the work. A row leaves
/// when the modification itself is recorded on the unit, so a timer can never stand in for the record.
/// </summary>
public sealed class PreparationService(
    IRepository<PreparationTask> tasks, IRepository<UnitModification> modifications, IRepository<UnitModificationUnit> modified, IRepository<OrderAction> actions, IRepository<ActionDefinition> definitions, IRepository<Order> orders,
    IRepository<BloodUnit> units, IRepository<ProductType> products, IRepository<Allocation> allocations, IRepository<Patient> patients,
    BloodProductModificationService modify, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    public async Task<PreparationBoardDto> GetAsync(CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var since = now.AddDays(-30);
        var asked = await tasks.ListAsync(t => t.CancelledUtc == null && t.RequestedUtc >= since, ct);
        var ordered = await actions.ListAsync(a => a.Status == OrderActionStatus.Pending && a.SourceBloodUnitId != null, ct);
        var types = (await definitions.ListAsync(d => d.ModificationType != null, ct)).ToDictionary(d => d.Id, d => d.ModificationType!.Value);
        ordered = ordered.Where(a => types.ContainsKey(a.ActionDefinitionId)).ToList();
        var unitIds = asked.Select(t => t.BloodUnitId).Concat(ordered.Select(a => a.SourceBloodUnitId!.Value)).Distinct().ToList();
        var unitById = (await units.ListAsync(u => unitIds.Contains(u.Id), ct)).ToDictionary(u => u.Id);
        var productById = (await products.ListAsync(ct)).ToDictionary(p => p.Id, p => p.Name);
        var orderIds = ordered.Select(a => a.OrderId).Distinct().ToList();
        var numbers = (await orders.ListAsync(o => orderIds.Contains(o.Id), ct)).ToDictionary(o => o.Id, o => o.OrderNumber);
        var held = (await allocations.ListAsync(a => a.Status == AllocationStatus.Reserved && unitIds.Contains(a.BloodProductId), ct)).GroupBy(a => a.BloodProductId).ToDictionary(g => g.Key, g => g.First().PatientId);
        var heldFor = held.Values.Distinct().ToList();
        var people = (await patients.ListAsync(p => heldFor.Contains(p.Id), ct)).ToDictionary(p => p.Id, p => $"{p.LastName}, {p.FirstName} ({p.MedicalRecordNumber})");
        var work = await DoneAsync(unitIds, since, ct);

        var open = new List<PreparationRowDto>();
        var done = new List<PreparationDoneDto>();
        foreach (var t in asked)
        {
            var unit = unitById[t.BloodUnitId];
            if (work[(t.BloodUnitId, t.Type)].Where(m => m.PerformedUtc >= t.RequestedUtc).MinBy(m => m.PerformedUtc) is { } record)
            {
                if (record.PerformedUtc >= now.AddHours(-12)) done.Add(new(unit.UnitNumber, t.Type, record.PerformedUtc, record.PerformedBy, t.NeededByUtc));
                continue;
            }

            open.Add(new(t.Id, null, unit.Id, unit.UnitNumber, productById.GetValueOrDefault(unit.ProductTypeId, "Unknown"), unit.BloodType.ToString(), t.Type, For(unit.Id), t.NeededByUtc, t.Comment,
                t.RequestedBy, t.RequestedUtc, t.StartedUtc, t.StartedBy, PreparationRule.ReadyUtc(t), PreparationRule.IsLate(t, now), $"/inventory/modify?unitId={unit.Id}"));
        }

        foreach (var a in ordered)
        {
            var (unit, type) = (unitById[a.SourceBloodUnitId!.Value], types[a.ActionDefinitionId]);
            open.Add(new(null, a.Id, unit.Id, unit.UnitNumber, productById.GetValueOrDefault(unit.ProductTypeId, "Unknown"), unit.BloodType.ToString(), type, For(unit.Id), null, $"Order {numbers.GetValueOrDefault(a.OrderId)}",
                a.CreatedBy, a.CreatedUtc, null, null, null, false, $"/inventory/modify?unitId={unit.Id}&orderActionId={a.Id}&modificationType={type}"));
        }

        var usual = asked.Where(t => t.Minutes is not null).GroupBy(t => t.Type).ToDictionary(g => g.Key, g => g.MaxBy(t => t.StartedUtc)!.Minutes!.Value);
        return new PreparationBoardDto(open.OrderBy(r => r.NeededByUtc ?? DateTime.MaxValue).ThenBy(r => r.RequestedUtc).ToList(), done.OrderByDescending(d => d.PerformedUtc).ToList(), usual);

        string? For(long unitId) => held.TryGetValue(unitId, out var patientId) ? people.GetValueOrDefault(patientId) : null;
    }

    public async Task<OperationResult<PreparationTask>> RequestAsync(RequestPreparationRequest request, CancellationToken ct = default)
    {
        if (await units.GetByIdAsync(request.BloodUnitId, ct) is not { } unit) return OperationResult<PreparationTask>.Fail("Unit not found.");
        if (request.NeededByUtc <= clock.UtcNow) return OperationResult<PreparationTask>.Fail("Choose a needed time in the future.");
        if ((await modify.GetEligibleModificationsAsync(unit.Id, ct)).All(m => m.ModificationType != request.Type))
        {
            return OperationResult<PreparationTask>.Fail($"No active modification rule lets unit {unit.UnitNumber} be changed that way in its present state.");
        }

        if ((await GetAsync(ct)).Open.Any(r => r.BloodUnitId == unit.Id && r.Type == request.Type)) return OperationResult<PreparationTask>.Fail("That work is already on the board for this unit.");
        var row = new PreparationTask { BloodUnitId = unit.Id, Type = request.Type, NeededByUtc = request.NeededByUtc, Comment = Optional.Text(request.Comment), RequestedBy = user.UserName, RequestedUtc = clock.UtcNow };
        await tasks.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<PreparationTask>.Ok(row);
    }

    public async Task<OperationResult<PreparationTask>> StartAsync(long id, int minutes, CancellationToken ct = default)
    {
        if (minutes is < 1 or > 1440) return OperationResult<PreparationTask>.Fail("Enter how many minutes it takes, from 1 to 1440.");
        if (await tasks.GetByIdAsync(id, ct) is not { CancelledUtc: null } row) return OperationResult<PreparationTask>.Fail("Request not found.");
        if (row.StartedUtc is not null) return OperationResult<PreparationTask>.Fail($"{row.StartedBy} already started it.");
        (row.StartedUtc, row.StartedBy, row.Minutes) = (clock.UtcNow, user.UserName, minutes);
        tasks.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<PreparationTask>.Ok(row);
    }

    public async Task<OperationResult<PreparationTask>> CancelAsync(long id, string? reason, CancellationToken ct = default)
    {
        if (Optional.Text(reason) is not { } why) return OperationResult<PreparationTask>.Fail("A reason is required.");
        if (await tasks.GetByIdAsync(id, ct) is not { CancelledUtc: null } row) return OperationResult<PreparationTask>.Fail("Request not found.");
        (row.CancelledUtc, row.CancelledBy, row.CancelReason) = (clock.UtcNow, user.UserName, why);
        tasks.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<PreparationTask>.Ok(row);
    }

    private async Task<ILookup<(long UnitId, ModificationType Type), UnitModification>> DoneAsync(IReadOnlyCollection<long> unitIds, DateTime since, CancellationToken ct)
    {
        var sources = await modified.ListAsync(m => unitIds.Contains(m.BloodProductId) && m.Role == ModificationUnitRole.Source, ct);
        var ids = sources.Select(m => m.UnitModificationId).Distinct().ToList();
        var byId = (await modifications.ListAsync(m => ids.Contains(m.Id) && m.PerformedUtc >= since, ct)).ToDictionary(m => m.Id);
        return sources.Where(m => byId.ContainsKey(m.UnitModificationId)).ToLookup(m => (m.BloodProductId, byId[m.UnitModificationId].ModificationType), m => byId[m.UnitModificationId]);
    }
}

// ---- Ward status ----

public sealed record WardPatientDto(long PatientId, string Name, string Mrn, string? Location, string? BloodType, string? Specimen, DateTime? SpecimenExpiresUtc, int TestsWaiting, IReadOnlyList<WardUnitDto> Units);

public sealed record WardUnitDto(string Product, string Status, bool IsReady);

public sealed record WardStatusDto(IReadOnlyList<string> Locations, IReadOnlyList<WardPatientDto> Patients);

/// <summary>What a ward asks the blood bank by phone: is the specimen good, is the testing done, is blood ready. Read only.</summary>
public sealed class WardStatusService(
    IRepository<Encounter> encounters, IRepository<Patient> patients, IRepository<Specimen> specimens, IRepository<Order> orders, IRepository<PatientBloodTypeHistory> types,
    IRepository<Issue> issues, IRepository<BloodUnit> units, IRepository<ProductType> products, IssuingService issuing, IClock clock)
{
    public const string Ready = "Ready to pick up";

    /// <summary>Patients at one location, or the one patient with a record number. Nothing is listed until one is given.</summary>
    public async Task<WardStatusDto> GetAsync(string? location, string? mrn, CancellationToken ct = default)
    {
        var visits = await encounters.ListAsync(e => e.Status == EncounterStatus.Active, ct);
        var locations = visits.Select(e => Optional.Text(e.CurrentLocation)).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList();
        var place = visits.Where(e => Optional.Text(e.CurrentLocation) is not null).GroupBy(e => e.PatientId).ToDictionary(g => g.Key, g => g.MaxBy(e => e.AdmitUtc ?? DateTime.MinValue)!.CurrentLocation!.Trim());
        IReadOnlyList<Patient> found;
        if (Optional.Text(mrn) is { } number) found = await patients.ListAsync(p => p.MedicalRecordNumber == number, ct);
        else if (Optional.Text(location) is { } where)
        {
            var here = place.Where(p => string.Equals(p.Value, where, StringComparison.OrdinalIgnoreCase)).Select(p => p.Key).ToList();
            found = await patients.ListAsync(p => here.Contains(p.Id), ct);
        }
        else return new WardStatusDto(locations, []);

        found = found.Where(p => PatientMergeRule.EvaluateClinicalUse(p.Status).Severity != RuleSeverity.HardStop).ToList();
        var ids = found.Select(p => p.Id).ToList();
        var now = clock.UtcNow;
        var current = (await specimens.ListAsync(s => ids.Contains(s.PatientId) && s.Status == SpecimenStatus.Accepted && (s.ExpiresUtc == null || s.ExpiresUtc > now), ct)).GroupBy(s => s.PatientId).ToDictionary(g => g.Key, g => g.MaxBy(s => s.CollectedUtc)!);
        var waiting = (await orders.ListAsync(o => ids.Contains(o.PatientId) && o.OrderCategory == OrderCategory.Test && o.Status != OrderStatus.Completed && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Discontinued, ct)).ToLookup(o => o.PatientId);
        var type = (await types.ListAsync(h => ids.Contains(h.PatientId) && h.IsCurrent, ct)).GroupBy(h => h.PatientId).ToDictionary(g => g.Key, g => g.First().BloodType.ToString());
        var reserved = (await issuing.ListReadyToIssueAllocationsAsync(ct)).ToLookup(r => r.PatientId);
        var outRows = await issues.ListAsync(i => ids.Contains(i.PatientId) && i.Status == IssueStatus.Issued, ct);
        var outUnits = outRows.Select(i => i.BloodProductId).ToList();
        var unitProduct = (await units.ListAsync(u => outUnits.Contains(u.Id), ct)).ToDictionary(u => u.Id, u => u.ProductTypeId);
        var productName = (await products.ListAsync(ct)).ToDictionary(p => p.Id, p => p.Name);
        var issued = outRows.ToLookup(i => i.PatientId);

        return new WardStatusDto(locations, found.OrderBy(p => p.LastName, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.FirstName, StringComparer.OrdinalIgnoreCase).Select(p =>
        {
            var specimen = current.GetValueOrDefault(p.Id);
            var rows = reserved[p.Id].Select(r => IsReady(r) ? new WardUnitDto(r.ProductName ?? "Unit", Ready, true) : new WardUnitDto(r.ProductName ?? "Unit", "Held, not ready yet", false))
                .Concat(issued[p.Id].Select(i => new WardUnitDto(productName.GetValueOrDefault(unitProduct.GetValueOrDefault(i.BloodProductId), "Unit"), "Issued, not back", false))).ToList();
            return new WardPatientDto(p.Id, $"{p.LastName}, {p.FirstName}", p.MedicalRecordNumber, place.GetValueOrDefault(p.Id), type.GetValueOrDefault(p.Id), specimen?.AccessionNumber, specimen?.ExpiresUtc, waiting[p.Id].Count(), rows);
        }).ToList());
    }

    /// <summary>Nothing the issue desk lists as a stop. The full check still runs at issue.</summary>
    public static bool IsReady(ReadyToIssueWorkItemDto r) =>
        !(r.NeedsSecondAbo || r.SpecimenBlocksIssue || r.UnitOutdated || r.UnitBlockReason is not null || r.CrossmatchBlocksRoutineIssue || r.AboRhDiscrepancyBlocksIssue
            || r.SpecialRequirementNotice is not null || r.AntigenNotice is not null || r.DonationRestrictionNotice is not null);
}

// ---- Override review ----

public sealed record OverrideReviewRowDto(long Id, OverrideAction Action, string RuleCodes, string Reason, string AuthorizedBy, string EnteredBy, DateTime OverriddenUtc, string What, string? Link, OverrideReviewOutcome? Outcome, string? Comment, long? DeviationId, string? ReviewedBy, DateTime? ReviewedUtc);

public sealed record ReviewOverridesRequest(IReadOnlyList<long> OverrideIds, OverrideReviewOutcome Outcome, string? Comment);

public sealed class OverrideSignOffService(
    IRepository<Override> overrides, IRepository<OverrideReview> reviews, IRepository<Allocation> allocations, IRepository<BloodUnit> units, IRepository<Specimen> specimens, IRepository<TestResult> results, IRepository<Order> orders, IRepository<Patient> patients,
    DeviationService deviations, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    public async Task<int> CountWaitingAsync(CancellationToken ct = default) => (await overrides.ListAsync(o => o.ReviewedUtc == null, ct)).Count;

    public async Task<IReadOnlyList<OverrideReviewRowDto>> ListAsync(bool reviewed, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        var rows = await overrides.ListAsync(o => o.OverriddenUtc >= fromUtc && o.OverriddenUtc < toUtc, ct);
        var ids = rows.Select(o => o.Id).ToList();
        var done = (await reviews.ListAsync(r => ids.Contains(r.OverrideId), ct)).ToDictionary(r => r.OverrideId);
        var list = new List<OverrideReviewRowDto>();
        foreach (var o in rows.Where(o => o.ReviewedUtc is not null == reviewed).OrderByDescending(o => o.Action == OverrideAction.EmergencyRelease).ThenByDescending(o => o.OverriddenUtc))
        {
            var (what, link) = await DescribeAsync(o, ct);
            var review = done.GetValueOrDefault(o.Id);
            list.Add(new(o.Id, o.Action, o.RuleCode, o.Reason, o.AuthorizedBy, o.CreatedBy, o.OverriddenUtc, what, link, o.ReviewOutcome, o.ReviewNote, review?.DeviationId, o.ReviewedBy, o.ReviewedUtc));
        }

        return list;
    }

    /// <summary>Signs off each one that may be signed off, and says why the others were not.</summary>
    public async Task<OperationResult<IReadOnlyList<string>>> ReviewAsync(ReviewOverridesRequest request, CancellationToken ct = default)
    {
        if (request.OverrideIds.Count is 0 or > 200) return OperationResult<IReadOnlyList<string>>.Fail("Choose from 1 to 200 overrides.");
        if (request.Outcome == OverrideReviewOutcome.FollowUpRequired && request.OverrideIds.Count > 1) return OperationResult<IReadOnlyList<string>>.Fail("Send one override for follow-up at a time.");
        var (problems, signed) = (new List<string>(), 0);
        foreach (var id in request.OverrideIds.Distinct())
        {
            if (await overrides.GetByIdAsync(id, ct) is not { } row) { problems.Add($"Override {id}: not found."); continue; }
                        var check = OverrideReviewRule.Evaluate(row.ReviewedUtc is not null, user.UserName, row.CreatedBy, row.AuthorizedBy, request.Outcome, request.Comment);
            if (check.Severity == RuleSeverity.HardStop) { problems.Add($"Override {id}: {check.Message}"); continue; }
            long? deviationId = null;
            if (request.Outcome == OverrideReviewOutcome.FollowUpRequired)
            {
                var opened = await deviations.CreateAsync(new CreateDeviationRequest($"Override {id} needs follow-up", $"{request.Comment!.Trim()}\n\nOverride reason: {row.Reason}\nRules: {row.RuleCode}", DeviationSeverity.Minor, nameof(Override), id), ct);
                if (!opened.Succeeded) return OperationResult<IReadOnlyList<string>>.Fail(opened.Error!);
                deviationId = opened.Value!.Id;
            }

            (row.ReviewOutcome, row.ReviewNote, row.ReviewedBy, row.ReviewedUtc) = (request.Outcome, Optional.Text(request.Comment), user.UserName, clock.UtcNow);
            overrides.Update(row);
            // Keeps which deviation the follow-up opened.
            if (deviationId is long opened_) await reviews.AddAsync(new OverrideReview { OverrideId = id, DeviationId = opened_ }, ct);
            signed++;
        }

        if (signed == 0) return OperationResult<IReadOnlyList<string>>.Fail(string.Join(" ", problems));
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<IReadOnlyList<string>>.Ok(problems);
    }

    private async Task<(string What, string? Link)> DescribeAsync(Override o, CancellationToken ct)
    {
        switch (o.ContextType)
        {
            // An issue override is written before the issue exists, so it carries the unit.
            case nameof(Issue):
                return await units.GetByIdAsync(o.ContextId, ct) is { } issued ? ($"Issue of unit {issued.UnitNumber}", $"/inventory/units/{issued.Id}") : ("Issue", null);
            case nameof(Allocation):
                return await allocations.GetByIdAsync(o.ContextId, ct) is { } a && await units.GetByIdAsync(a.BloodProductId, ct) is { } held ? ($"Hold of unit {held.UnitNumber}", $"/patients/{a.PatientId}?tab=products") : ("Hold", null);
            case nameof(Specimen):
                return await specimens.GetByIdAsync(o.ContextId, ct) is { } s ? ($"Specimen {s.AccessionNumber}", $"/patients/{s.PatientId}?tab=specimens") : ("Specimen", null);
            case nameof(TestResult):
                return await results.GetByIdAsync(o.ContextId, ct) is { } r ? ($"Test {r.TestCode}", $"/patients/{r.PatientId}?tab=tests") : ("Test result", null);
            case nameof(Order):
                return await orders.GetByIdAsync(o.ContextId, ct) is { } order ? ($"Order {order.OrderNumber}", $"/patients/{order.PatientId}?tab=orders") : ("Order", null);
            default:
                return (o.ContextType, null);
        }
    }
}
