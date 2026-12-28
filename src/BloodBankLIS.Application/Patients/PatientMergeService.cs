using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Patients;

/// <summary>
/// Combines a duplicate patient into a survivor without deleting history
/// (SafeTrace / SoftBank identity merge; AABB unique identification).
/// </summary>
public sealed class PatientMergeService
{
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<PatientIdentifier> _identifiers;
    private readonly IRepository<AntibodyHistory> _antibodies;
    private readonly IRepository<PatientBloodTypeHistory> _bloodTypes;
    private readonly IRepository<Encounter> _encounters;
    private readonly IRepository<Order> _orders;
    private readonly IRepository<Specimen> _specimens;
    private readonly IRepository<Allocation> _allocations;
    private readonly IRepository<Issue> _issues;
    private readonly IRepository<Crossmatch> _crossmatches;
    private readonly IRepository<BloodUnit> _units;
    private readonly IRepository<SpecialTransfusionRequirement> _requirements;
    private readonly IRepository<TransfusionEvent> _transfusions;
    private readonly IRepository<ReactionInvestigation> _reactions;
    private readonly IRepository<AntigenProfile> _antigens;
    private readonly IRepository<BillingEvent> _billing;
    private readonly IRepository<TestResult> _results;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditWriter? _audit;
    private readonly ICurrentUser? _currentUser;
    private readonly IPermissionEvaluator? _permissions;
    private readonly IRepository<AntibodyIdentificationWorkup>? _workups;
    private readonly IRepository<DatElutionWorkup>? _datElutions;
    private readonly IRepository<PtagIdentifier>? _ptags;
    private readonly IRepository<BloodComponentCompatibilityDecision>? _decisions;
    private readonly IRepository<PatientMerge>? _mergeLedger;
    private readonly IRepository<PatientMergeMove>? _mergeMoves;
    private readonly IClock? _clock;
    private readonly IRepository<PatientTransplant>? _transplants;
    private readonly PatientLinkedTables? _linked;
    private readonly IRepository<RhigEvaluation>? _rhig;
    // Pass 124: records that named the patient but did not follow a merge.
    private readonly IRepository<LookbackNotification>? _lookback;
    private readonly IRepository<MtpActivation>? _mtpActivations;
    private readonly IRepository<SupplierOrderLine>? _supplierOrderLines;

    /// <summary>Merge ledger entity type for an infant whose mother link moved to the surviving chart.</summary>
    private const string MotherLinkMove = "PatientMotherLink";

    public PatientMergeService(
        IRepository<Patient> patients,
        IRepository<PatientIdentifier> identifiers,
        IRepository<AntibodyHistory> antibodies,
        IRepository<PatientBloodTypeHistory> bloodTypes,
        IRepository<Encounter> encounters,
        IRepository<Order> orders,
        IRepository<Specimen> specimens,
        IRepository<Allocation> allocations,
        IRepository<Issue> issues,
        IRepository<Crossmatch> crossmatches,
        IRepository<BloodUnit> units,
        IRepository<SpecialTransfusionRequirement> requirements,
        IRepository<TransfusionEvent> transfusions,
        IRepository<ReactionInvestigation> reactions,
        IRepository<AntigenProfile> antigens,
        IRepository<BillingEvent> billing,
        IRepository<TestResult> results,
        IUnitOfWork unitOfWork,
        IAuditWriter? audit = null,
        ICurrentUser? currentUser = null,
        IPermissionEvaluator? permissions = null,
        IRepository<AntibodyIdentificationWorkup>? workups = null,
        IRepository<DatElutionWorkup>? datElutions = null,
        IRepository<PtagIdentifier>? ptags = null,
        IRepository<BloodComponentCompatibilityDecision>? decisions = null,
        IRepository<PatientMerge>? mergeLedger = null,
        IRepository<PatientMergeMove>? mergeMoves = null,
        IClock? clock = null,
        IRepository<PatientTransplant>? transplants = null,
        PatientLinkedTables? linked = null,
        IRepository<RhigEvaluation>? rhig = null,
        IRepository<LookbackNotification>? lookback = null,
        IRepository<MtpActivation>? mtpActivations = null,
        IRepository<SupplierOrderLine>? supplierOrderLines = null)
    {
        _lookback = lookback;
        _mtpActivations = mtpActivations;
        _supplierOrderLines = supplierOrderLines;
        _rhig = rhig;
        _patients = patients;
        _identifiers = identifiers;
        _antibodies = antibodies;
        _bloodTypes = bloodTypes;
        _encounters = encounters;
        _orders = orders;
        _specimens = specimens;
        _allocations = allocations;
        _issues = issues;
        _crossmatches = crossmatches;
        _units = units;
        _requirements = requirements;
        _transfusions = transfusions;
        _reactions = reactions;
        _antigens = antigens;
        _billing = billing;
        _results = results;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _currentUser = currentUser;
        _permissions = permissions;
        _workups = workups;
        _datElutions = datElutions;
        _ptags = ptags;
        _decisions = decisions;
        _mergeLedger = mergeLedger;
        _mergeMoves = mergeMoves;
        _clock = clock;
        _transplants = transplants;
        _linked = linked;
    }

    public async Task<Patient?> FindByMrnAsync(string mrn, bool followMerge = true, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(mrn))
        {
            return null;
        }

        var trimmed = mrn.Trim();
        var patient = await _patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == trimmed, ct);
        if (patient is null)
        {
            var alias = await _identifiers.FirstOrDefaultAsync(
                i => i.IsActive
                     && i.Value == trimmed
                     && (i.IdentifierType == IdentityTokenType.MedicalRecordNumber
                         || i.IdentifierType == IdentityTokenType.PriorMedicalRecordNumber),
                ct);
            if (alias is not null)
            {
                patient = await _patients.GetByIdAsync(alias.PatientId, ct);
            }
        }

        if (patient is null || !followMerge)
        {
            return patient;
        }

        var seen = new HashSet<long>();
        while (patient.MergedIntoPatientId is long survivorId && seen.Add(patient.Id))
        {
            var survivor = await _patients.GetByIdAsync(survivorId, ct);
            if (survivor is null)
            {
                break;
            }

            patient = survivor;
        }

        return patient;
    }

    /// <summary>
    /// Compares two records before a merge: what differs, what would move, and what would stop it.
    /// Uses the same checks as the merge and changes nothing.
    /// </summary>
    public async Task<OperationResult<MergePreviewDto>> PreviewAsync(
        long survivorId, long duplicateId, CancellationToken ct = default)
    {
        var survivor = await _patients.GetByIdAsync(survivorId, ct);
        var duplicate = await _patients.GetByIdAsync(duplicateId, ct);
        if (survivor is null || duplicate is null)
        {
            return OperationResult<MergePreviewDto>.Fail("Both patients must exist.");
        }

        var keepType = await CurrentTypeAsync(survivorId, ct);
        var otherType = await CurrentTypeAsync(duplicateId, ct);
        var checks = PatientMergeRule.Evaluate(
            survivorId, duplicateId, survivor.Status, duplicate.Status, duplicate.MergedIntoPatientId,
            keepType.Abo, keepType.Rh, otherType.Abo, otherType.Rh)
            .Append(await EvaluateMergeWorkupsAsync(survivorId, duplicateId, ct))
            .ToList();

        async Task<string> Antibodies(long id) => Join((await _antibodies.ListAsync(a => a.PatientId == id, ct))
            .Select(a => a.IsActive ? a.AntibodySpecificity : $"{a.AntibodySpecificity} (inactive)"));
        async Task<string> Requirements(long id) => Join((await _requirements.ListAsync(r => r.PatientId == id && r.IsActive, ct))
            .Select(r => SpecialRequirementLabel.Display(null, r.RequirementType, r.AntigenCode)));
        async Task<string> Aliases(long id) => Join((await _identifiers.ListAsync(i => i.PatientId == id && i.IsActive, ct))
            .Select(i => i.Value));

        MergeFieldDto Field(string label, string keep, string other) =>
            new(label, keep, other, !string.Equals(keep, other, StringComparison.Ordinal));
        List<MergeFieldDto> fields =
        [
            Field("MRN", survivor.MedicalRecordNumber, duplicate.MedicalRecordNumber),
            Field("Last name", survivor.LastName, duplicate.LastName),
            Field("First name", survivor.FirstName, duplicate.FirstName),
            Field("Middle name", survivor.MiddleName ?? "", duplicate.MiddleName ?? ""),
            Field("Date of birth", survivor.DateOfBirth.ToString("yyyy-MM-dd"), duplicate.DateOfBirth.ToString("yyyy-MM-dd")),
            Field("Sex", survivor.Sex.ToString(), duplicate.Sex.ToString()),
            Field("Status", survivor.Status.ToString(), duplicate.Status.ToString()),
            Field("Blood type", TypeText(keepType), TypeText(otherType)),
            Field("Antibodies", await Antibodies(survivorId), await Antibodies(duplicateId)),
            Field("Special requirements", await Requirements(survivorId), await Requirements(duplicateId)),
            Field("Other identifiers", await Aliases(survivorId), await Aliases(duplicateId))
        ];

        List<MergeMoveCountDto> moving =
        [
            new("Visits", await CountAsync(_encounters, e => e.PatientId == duplicateId, ct)),
            new("Orders", await CountAsync(_orders, o => o.PatientId == duplicateId, ct)),
            new("Specimens", await CountAsync(_specimens, s => s.PatientId == duplicateId, ct)),
            new("Results", await CountAsync(_results, r => r.PatientId == duplicateId, ct)),
            new("Crossmatches", await CountAsync(_crossmatches, x => x.PatientId == duplicateId, ct)),
            new("Allocations", await CountAsync(_allocations, a => a.PatientId == duplicateId, ct)),
            new("Issued units", await CountAsync(_issues, i => i.PatientId == duplicateId, ct)),
            new("Transfusions", await CountAsync(_transfusions, t => t.PatientId == duplicateId, ct)),
            new("Reaction investigations", await CountAsync(_reactions, r => r.PatientId == duplicateId, ct)),
            new("Units reserved for the patient", await CountAsync(_units, u => u.ReservedPatientId == duplicateId, ct))
        ];

        return OperationResult<MergePreviewDto>.Ok(new MergePreviewDto(
            duplicateId, fields, moving.Where(m => m.Count > 0).ToList(),
            checks.Where(r => r.Severity == RuleSeverity.HardStop).Select(r => r.Message).ToList(),
            checks.Where(r => r.Severity == RuleSeverity.Warning).Select(r => r.Message).ToList()));

        static string Join(IEnumerable<string> values) => string.Join(", ", values.Order(StringComparer.OrdinalIgnoreCase));
        static string TypeText((AboGroup Abo, RhType Rh) type) =>
            type.Abo == AboGroup.Unknown ? "" : new Domain.ValueObjects.AboRh(type.Abo, type.Rh).ToString();
        static Task<int> CountAsync<T>(IRepository<T> rows, System.Linq.Expressions.Expression<Func<T, bool>> match, CancellationToken token)
            where T : BaseEntity => rows.CountAsync(q => q.Where(match), token);
    }

    /// <summary>
    /// Units still out (issued, not transfused or returned) on this chart that were issued under another MRN, oldest first
    /// (<see cref="IssuedUnderEarlierIdentityRule"/>).
    /// </summary>
    public async Task<IReadOnlyList<IssuedUnderEarlierIdentityDto>> ListIssuedUnderEarlierIdentityAsync(long patientId, CancellationToken ct = default)
    {
        var patient = await _patients.GetByIdAsync(patientId, ct);
        if (patient is null)
        {
            return [];
        }

        var issues = (await _issues.ListAsync(i => i.PatientId == patientId && i.Status == IssueStatus.Issued, ct))
            .Where(i => IssuedUnderEarlierIdentityRule.Applies(i.PatientIdentifier1, patient.MedicalRecordNumber))
            .OrderBy(i => i.IssuedUtc)
            .ToList();
        var rows = new List<IssuedUnderEarlierIdentityDto>();
        foreach (var issue in issues)
        {
            var unit = await _units.GetByIdAsync(issue.BloodProductId, ct);
            rows.Add(new IssuedUnderEarlierIdentityDto(
                issue.Id, issue.BloodProductId, unit?.UnitNumber ?? $"Unit {issue.BloodProductId}",
                issue.PatientIdentifier1!.Trim(), issue.IssuedUtc, issue.IssuedToLocation));
        }

        return rows;
    }

    /// <summary>
    /// An unidentified chart is now known to be the patient with this MRN: it is merged into theirs (the identified chart
    /// survives), with the usual merge checks, ledger, and undo.
    /// </summary>
    public async Task<OperationResult<Patient>> IdentifyAsync(long unidentifiedId, IdentifyPatientRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var denied = await RejectUnauthorizedAsync(ct);
        if (denied is not null)
        {
            return denied;
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return OperationResult<Patient>.Fail("A reason is required, for example how the patient was identified.");
        }

        var chart = await _patients.GetByIdAsync(unidentifiedId, ct);
        if (chart is null)
        {
            return OperationResult<Patient>.Fail($"No patient {unidentifiedId}.");
        }

        var identified = await FindByMrnAsync(request.IdentifiedMrn, followMerge: false, ct);
        var check = UnidentifiedPatientRule.EvaluateIdentify(
            chart.Unidentified, chart.Status, chart.Id, identified?.Id, identified?.Unidentified ?? false, identified?.Status);
        if (check.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Patient>.Fail(check.Message);
        }

        var merged = await MergeCoreAsync(identified!.Id, chart.Id, $"Unidentified patient {chart.MedicalRecordNumber} identified: {request.Reason.Trim()}", ct);
        if (!merged.Succeeded)
        {
            return merged;
        }

        // Units issued under the temporary identity and still out: the wristband and the chart now differ.
        var stillOut = await ListIssuedUnderEarlierIdentityAsync(identified.Id, ct);
        return stillOut.Count == 0
            ? merged
            : OperationResult<Patient>.Ok(merged.Value!, [IssuedUnderEarlierIdentityRule.Warning(stillOut.Count, stillOut.Select(s => s.IssuedUnder), identified.MedicalRecordNumber)]);
    }

    public async Task<OperationResult<Patient>> MergeAsync(
        long survivorId,
        long duplicateId,
        string? reason,
        CancellationToken ct = default)
    {
        var denied = await RejectUnauthorizedAsync(ct);
        if (denied is not null)
        {
            return denied;
        }

        return await MergeCoreAsync(survivorId, duplicateId, reason, ct);
    }

    /// <summary>
    /// Inbound ADT A18/A40 merge. The interface identity is not a directory user
    /// with <c>patient.merge</c>; workspace merge stays on <see cref="MergeAsync"/>.
    /// </summary>
    public Task<OperationResult<Patient>> MergeFromHl7Async(
        long survivorId,
        long duplicateId,
        string? reason,
        CancellationToken ct = default) =>
        MergeCoreAsync(survivorId, duplicateId, reason, ct);

    private async Task<OperationResult<Patient>> MergeCoreAsync(
        long survivorId,
        long duplicateId,
        string? reason,
        CancellationToken ct)
    {
        var survivor = await _patients.GetByIdAsync(survivorId, ct);
        var duplicate = await _patients.GetByIdAsync(duplicateId, ct);
        if (survivor is null || duplicate is null)
        {
            return OperationResult<Patient>.Fail("Survivor and duplicate patients must both exist.");
        }

        var survivorType = await CurrentTypeAsync(survivor.Id, ct);
        var duplicateType = await CurrentTypeAsync(duplicate.Id, ct);
        var evaluation = new RuleEvaluation(PatientMergeRule.Evaluate(
            survivor.Id,
            duplicate.Id,
            survivor.Status,
            duplicate.Status,
            duplicate.MergedIntoPatientId,
            survivorType.Abo,
            survivorType.Rh,
            duplicateType.Abo,
            duplicateType.Rh));

        if (evaluation.IsHardStopped)
        {
            return OperationResult<Patient>.Fail(evaluation.HardStops[0].Message);
        }

        var workupMerge = await EvaluateMergeWorkupsAsync(survivor.Id, duplicate.Id, ct);
        if (workupMerge.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Patient>.Fail(workupMerge.Message);
        }

        // Pass 125: a patient has one active massive transfusion protocol; a merge must not leave two on one chart.
        if (_mtpActivations is not null
            && await _mtpActivations.AnyAsync(a => a.PatientId == survivor.Id && a.Status == MtpActivationStatus.Active, ct)
            && await _mtpActivations.AnyAsync(a => a.PatientId == duplicate.Id && a.Status == MtpActivationStatus.Active, ct))
        {
            return OperationResult<Patient>.Fail(
                "Both charts have an active massive transfusion protocol. Close the one opened on the duplicate chart, then merge.");
        }

        if (workupMerge.Severity == RuleSeverity.Warning)
        {
            evaluation = new RuleEvaluation(evaluation.Results.Append(workupMerge));
        }

        if (duplicate.Status == PatientStatus.Merged && duplicate.MergedIntoPatientId == survivor.Id)
        {
            return OperationResult<Patient>.Ok(survivor, evaluation.Warnings);
        }

        var deceasedBefore = survivor.Deceased;
        var deceasedUtcBefore = survivor.DeceasedUtc;
        var pregnancyBefore = survivor.RecentPregnancyUtc;

        duplicate.Status = PatientStatus.Merged;
        duplicate.MergedIntoPatientId = survivor.Id;
        if (duplicate.Deceased)
        {
            survivor.Deceased = true;
            survivor.DeceasedUtc ??= duplicate.DeceasedUtc;
        }

        if (duplicate.RecentPregnancyUtc is DateTime pregnancy
            && (survivor.RecentPregnancyUtc is null || pregnancy > survivor.RecentPregnancyUtc))
        {
            survivor.RecentPregnancyUtc = pregnancy;
        }

        _patients.Update(duplicate);
        _patients.Update(survivor);

        var moves = new List<PatientMergeMove>();
        var priorMrn = await EnsurePriorMrnAliasAsync(survivor.Id, duplicate.MedicalRecordNumber, ct);
        moves.AddRange(await CombineIdentifiersAsync(survivor.Id, duplicate.Id, ct));
        moves.AddRange(await CombineAntibodiesAsync(survivor.Id, duplicate.Id, ct));
        moves.AddRange(await CombineBloodTypesAsync(survivor.Id, duplicate.Id, ct));
        moves.AddRange(await CombineRequirementsAsync(survivor.Id, duplicate.Id, ct));
        moves.AddRange(await CombineAntigensAsync(survivor.Id, duplicate.Id, ct));

        moves.AddRange(await ReassignAsync(_encounters, e => e.PatientId == duplicate.Id, e => e.PatientId = survivor.Id, nameof(Encounter), ct));
        moves.AddRange(await ReassignAsync(_orders, o => o.PatientId == duplicate.Id, o => o.PatientId = survivor.Id, nameof(Order), ct));
        moves.AddRange(await ReassignAsync(_specimens, s => s.PatientId == duplicate.Id, s => s.PatientId = survivor.Id, nameof(Specimen), ct));
        moves.AddRange(await ReassignAsync(_allocations, a => a.PatientId == duplicate.Id, a => a.PatientId = survivor.Id, nameof(Allocation), ct));
        moves.AddRange(await ReassignAsync(_issues, i => i.PatientId == duplicate.Id, i => i.PatientId = survivor.Id, nameof(Issue), ct));
        moves.AddRange(await ReassignAsync(_crossmatches, x => x.PatientId == duplicate.Id, x => x.PatientId = survivor.Id, nameof(Crossmatch), ct));
        moves.AddRange(await ReassignAsync(_transfusions, t => t.PatientId == duplicate.Id, t => t.PatientId = survivor.Id, nameof(TransfusionEvent), ct));
        moves.AddRange(await ReassignAsync(_reactions, r => r.PatientId == duplicate.Id, r => r.PatientId = survivor.Id, nameof(ReactionInvestigation), ct));
        moves.AddRange(await ReassignAsync(_billing, b => b.PatientId == duplicate.Id, b => b.PatientId = survivor.Id, nameof(BillingEvent), ct));
        moves.AddRange(await ReassignAsync(_results, r => r.PatientId == duplicate.Id, r => r.PatientId = survivor.Id, nameof(TestResult), ct));
        moves.AddRange(await ReassignAsync(_units, u => u.ReservedPatientId == duplicate.Id, u => u.ReservedPatientId = survivor.Id, nameof(BloodUnit), ct));
        if (_workups is not null)
        {
            moves.AddRange(await ReassignAsync(_workups, w => w.PatientId == duplicate.Id, w => w.PatientId = survivor.Id, nameof(AntibodyIdentificationWorkup), ct));
        }

        if (_datElutions is not null)
        {
            moves.AddRange(await ReassignAsync(_datElutions, w => w.PatientId == duplicate.Id, w => w.PatientId = survivor.Id, nameof(DatElutionWorkup), ct));
        }

        if (_transplants is not null)
        {
            moves.AddRange(await ReassignAsync(_transplants, t => t.PatientId == duplicate.Id, t => t.PatientId = survivor.Id, nameof(PatientTransplant), ct));
        }

        if (_linked is not null)
        {
            moves.AddRange((await _linked.MoveAllAsync(duplicate.Id, survivor.Id, ct))
                .Select(m => Move(m.EntityType, m.Id, PatientMergeMoveAction.Reassigned)));
        }

        if (_ptags is not null)
        {
            moves.AddRange(await ReassignAsync(_ptags, p => p.PatientId == duplicate.Id, p => p.PatientId = survivor.Id, nameof(PtagIdentifier), ct));
        }

        if (_decisions is not null)
        {
            moves.AddRange(await ReassignAsync(
                _decisions,
                d => d.PatientId == duplicate.Id,
                d => d.PatientId = survivor.Id,
                nameof(BloodComponentCompatibilityDecision),
                ct));
        }

        if (_rhig is not null)
        {
            moves.AddRange(await ReassignAsync(_rhig, r => r.PatientId == duplicate.Id, r => r.PatientId = survivor.Id, nameof(RhigEvaluation), ct));
        }

        // Pass 124: lookback recipient notifications, massive transfusion activations and special-order lines follow too.
        if (_lookback is not null)
        {
            moves.AddRange(await ReassignAsync(_lookback, n => n.PatientId == duplicate.Id, n => n.PatientId = survivor.Id, nameof(LookbackNotification), ct));
        }

        if (_mtpActivations is not null)
        {
            moves.AddRange(await ReassignAsync(_mtpActivations, m => m.PatientId == duplicate.Id, m => m.PatientId = survivor.Id, nameof(MtpActivation), ct));
        }

        if (_supplierOrderLines is not null)
        {
            moves.AddRange(await ReassignAsync(_supplierOrderLines, l => l.PatientId == duplicate.Id, l => l.PatientId = survivor.Id, nameof(SupplierOrderLine), ct));
        }

        // Infants linked to the duplicate (as their mother) are linked to the surviving chart.
        moves.AddRange(await ReassignAsync(_patients, p => p.MotherPatientId == duplicate.Id, p => p.MotherPatientId = survivor.Id, MotherLinkMove, ct));

        PatientMerge? ledger = null;
        if (_mergeLedger is not null)
        {
            var now = Now();
            ledger = new PatientMerge
            {
                SurvivorPatientId = survivor.Id,
                DuplicatePatientId = duplicate.Id,
                Status = PatientMergeStatus.Active,
                Reason = string.IsNullOrWhiteSpace(reason) ? "Patient records merged." : reason.Trim(),
                MergedBy = _currentUser?.UserName ?? "system",
                MergedUtc = now,
                SurvivorDeceasedBefore = deceasedBefore,
                SurvivorDeceasedUtcBefore = deceasedUtcBefore,
                SurvivorRecentPregnancyUtcBefore = pregnancyBefore,
                SurvivorDeceasedAfter = survivor.Deceased,
                SurvivorDeceasedUtcAfter = survivor.DeceasedUtc,
                SurvivorRecentPregnancyUtcAfter = survivor.RecentPregnancyUtc,
                Moves = moves
            };
            await _mergeLedger.AddAsync(ledger, ct);
        }

        _audit?.Record(
            AuditEventType.Merge,
            nameof(Patient),
            survivor.Id,
            oldValue: new { DuplicateId = duplicate.Id, DuplicateMrn = duplicate.MedicalRecordNumber },
            newValue: new { SurvivorId = survivor.Id, SurvivorMrn = survivor.MedicalRecordNumber },
            reason: string.IsNullOrWhiteSpace(reason) ? "Patient records merged." : reason.Trim());

        await _unitOfWork.SaveChangesAsync(ct);
        if (ledger is not null)
        {
            if (priorMrn is not null)
            {
                ledger.PriorMrnIdentifierId = priorMrn.Id;
            }

            ledger.MergedUtc = duplicate.ModifiedUtc ?? ledger.CreatedUtc;
            await _unitOfWork.SaveChangesAsync(ct);
        }

        return OperationResult<Patient>.Ok(survivor, evaluation.Warnings);
    }

    /// <summary>
    /// Restores a merged duplicate when the merge ledger is intact and the survivor
    /// has had no new clinical activity since the merge.
    /// </summary>
    public async Task<OperationResult<Patient>> UnmergeAsync(
        long duplicateId,
        string? reason,
        CancellationToken ct = default)
    {
        var denied = await RejectUnmergeUnauthorizedAsync(ct);
        if (denied is not null)
        {
            return denied;
        }

        var duplicate = await _patients.GetByIdAsync(duplicateId, ct);
        if (duplicate is null)
        {
            return OperationResult<Patient>.Fail("Patient not found.");
        }

        var activeLedger = _mergeLedger is null
            ? null
            : await _mergeLedger.FirstOrDefaultAsync(
                m => m.DuplicatePatientId == duplicateId && m.Status == PatientMergeStatus.Active,
                ct);
        var alreadyUnmerged = _mergeLedger is not null
            && activeLedger is null
            && await _mergeLedger.AnyAsync(
                m => m.DuplicatePatientId == duplicateId && m.Status == PatientMergeStatus.Unmerged,
                ct);

        var survivor = activeLedger is null
            ? null
            : await _patients.GetByIdAsync(activeLedger.SurvivorPatientId, ct);
        var moves = activeLedger is null || _mergeMoves is null
            ? Array.Empty<PatientMergeMove>()
            : await _mergeMoves.ListAsync(m => m.PatientMergeId == activeLedger.Id, ct);

        var activity = activeLedger is not null
            && await HasActivitySinceAsync(activeLedger.SurvivorPatientId, activeLedger.MergedUtc, ct);
        var changed = activeLedger is not null && await MovedRowChangedAsync(activeLedger, moves, ct);
        var drifted = activeLedger is not null
            && survivor is not null
            && SurvivorFieldsDrifted(survivor, activeLedger);

        var evaluation = new RuleEvaluation(PatientUnmergeRule.Evaluate(
            reason,
            duplicate.Status,
            ledgerFound: activeLedger is not null,
            ledgerAlreadyUnmerged: alreadyUnmerged,
            activitySinceMerge: activity,
            movedRowChanged: changed,
            survivorFieldDrifted: drifted));
        if (evaluation.IsHardStopped)
        {
            return OperationResult<Patient>.Fail(evaluation.HardStops[0].Message);
        }

        if (activeLedger is null || survivor is null)
        {
            return OperationResult<Patient>.Fail("This patient record is not merged.");
        }

        foreach (var move in moves)
        {
            if (move.Action == PatientMergeMoveAction.SkippedDuplicate)
            {
                continue;
            }

            await RestoreMoveAsync(move, duplicate.Id, ct);
        }

        if (activeLedger.PriorMrnIdentifierId is long priorId)
        {
            var prior = await _identifiers.GetByIdAsync(priorId, ct);
            if (prior is not null)
            {
                prior.IsActive = false;
            }
        }

        survivor.Deceased = activeLedger.SurvivorDeceasedBefore;
        survivor.DeceasedUtc = activeLedger.SurvivorDeceasedUtcBefore;
        survivor.RecentPregnancyUtc = activeLedger.SurvivorRecentPregnancyUtcBefore;
        _patients.Update(survivor);

        duplicate.Status = PatientStatus.Active;
        duplicate.MergedIntoPatientId = null;
        _patients.Update(duplicate);

        activeLedger.Status = PatientMergeStatus.Unmerged;
        activeLedger.UnmergeReason = reason!.Trim();
        activeLedger.UnmergedBy = _currentUser?.UserName ?? "system";
        activeLedger.UnmergedUtc = Now();
        _mergeLedger?.Update(activeLedger);

        _audit?.Record(
            AuditEventType.Unmerge,
            nameof(Patient),
            duplicate.Id,
            oldValue: new
            {
                Status = PatientStatus.Merged,
                SurvivorId = survivor.Id,
                SurvivorMrn = survivor.MedicalRecordNumber,
                DuplicateMrn = duplicate.MedicalRecordNumber
            },
            newValue: new
            {
                Status = PatientStatus.Active,
                SurvivorId = survivor.Id,
                DuplicateId = duplicate.Id
            },
            reason: reason.Trim());

        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Patient>.Ok(duplicate);
    }

    private async Task<(AboGroup Abo, RhType Rh)> CurrentTypeAsync(long patientId, CancellationToken ct)
    {
        var current = await _bloodTypes.FirstOrDefaultAsync(h => h.PatientId == patientId && h.IsCurrent, ct);
        return current is null ? (AboGroup.Unknown, RhType.Unknown) : (current.Abo, current.RhD);
    }

    private async Task<PatientIdentifier?> EnsurePriorMrnAliasAsync(long survivorId, string priorMrn, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(priorMrn))
        {
            return null;
        }

        var value = priorMrn.Trim();
        var exists = await _identifiers.AnyAsync(
            i => i.PatientId == survivorId
                 && i.IdentifierType == IdentityTokenType.PriorMedicalRecordNumber
                 && i.Value == value,
            ct);
        if (exists)
        {
            return null;
        }

        var created = new PatientIdentifier
        {
            PatientId = survivorId,
            IdentifierType = IdentityTokenType.PriorMedicalRecordNumber,
            Value = value,
            IsActive = true
        };
        await _identifiers.AddAsync(created, ct);
        return created;
    }

    private async Task<List<PatientMergeMove>> CombineIdentifiersAsync(long survivorId, long duplicateId, CancellationToken ct)
    {
        var moves = new List<PatientMergeMove>();
        var incoming = await _identifiers.ListAsync(i => i.PatientId == duplicateId, ct);
        var existing = await _identifiers.ListAsync(i => i.PatientId == survivorId, ct);
        foreach (var identifier in incoming)
        {
            // An external identifier kept "also on" the other chart is the same identifier: it stays with the duplicate
            // rather than becoming a second copy on the survivor.
            var already = existing.Any(e =>
                e.IdentifierType == identifier.IdentifierType
                && string.Equals(e.Value, identifier.Value, StringComparison.OrdinalIgnoreCase)
                && ExternalIdentifierAuthority.SameIssuer(e.AssigningAuthority, identifier.AssigningAuthority));
            if (already)
            {
                moves.Add(Move(nameof(PatientIdentifier), identifier.Id, PatientMergeMoveAction.SkippedDuplicate));
                continue;
            }

            var tracked = await _identifiers.GetByIdAsync(identifier.Id, ct);
            if (tracked is not null)
            {
                tracked.PatientId = survivorId;
                moves.Add(Move(nameof(PatientIdentifier), tracked.Id, PatientMergeMoveAction.Reassigned));
            }
        }

        return moves;
    }

    private async Task<List<PatientMergeMove>> CombineAntibodiesAsync(long survivorId, long duplicateId, CancellationToken ct)
    {
        var moves = new List<PatientMergeMove>();
        var incoming = await _antibodies.ListAsync(a => a.PatientId == duplicateId, ct);
        var existing = await _antibodies.ListAsync(a => a.PatientId == survivorId, ct);
        foreach (var antibody in incoming)
        {
            var already = existing.Any(e =>
                string.Equals(e.AntibodySpecificity, antibody.AntibodySpecificity, StringComparison.Ordinal)
                && e.IsActive);
            if (already && antibody.IsActive)
            {
                moves.Add(Move(nameof(AntibodyHistory), antibody.Id, PatientMergeMoveAction.SkippedDuplicate));
                continue;
            }

            var tracked = await _antibodies.GetByIdAsync(antibody.Id, ct);
            if (tracked is not null)
            {
                tracked.PatientId = survivorId;
                moves.Add(Move(nameof(AntibodyHistory), tracked.Id, PatientMergeMoveAction.Reassigned));
            }
        }

        return moves;
    }

    private async Task<List<PatientMergeMove>> CombineBloodTypesAsync(long survivorId, long duplicateId, CancellationToken ct)
    {
        var moves = new List<PatientMergeMove>();
        var survivorHasCurrent = await _bloodTypes.AnyAsync(h => h.PatientId == survivorId && h.IsCurrent, ct);
        var incoming = await _bloodTypes.ListAsync(h => h.PatientId == duplicateId, ct);
        foreach (var history in incoming)
        {
            var tracked = await _bloodTypes.GetByIdAsync(history.Id, ct);
            if (tracked is null)
            {
                continue;
            }

            var demoted = false;
            if (survivorHasCurrent && tracked.IsCurrent)
            {
                tracked.IsCurrent = false;
                demoted = true;
            }

            tracked.PatientId = survivorId;
            moves.Add(Move(
                nameof(PatientBloodTypeHistory),
                tracked.Id,
                demoted ? PatientMergeMoveAction.BloodTypeDemoted : PatientMergeMoveAction.Reassigned));
        }

        return moves;
    }

    private async Task<List<PatientMergeMove>> CombineRequirementsAsync(long survivorId, long duplicateId, CancellationToken ct)
    {
        var moves = new List<PatientMergeMove>();
        var incoming = await _requirements.ListAsync(r => r.PatientId == duplicateId, ct);
        var existing = await _requirements.ListAsync(r => r.PatientId == survivorId, ct);
        foreach (var requirement in incoming)
        {
            var already = existing.Any(e =>
                e.IsActive
                && string.Equals(e.AntigenCode, requirement.AntigenCode, StringComparison.Ordinal)
                && ((e.RequirementDefinitionId is not null
                        && e.RequirementDefinitionId == requirement.RequirementDefinitionId)
                    || (e.RequirementDefinitionId is null
                        && e.RequirementType == requirement.RequirementType)));
            if (already && requirement.IsActive)
            {
                moves.Add(Move(nameof(SpecialTransfusionRequirement), requirement.Id, PatientMergeMoveAction.SkippedDuplicate));
                continue;
            }

            var tracked = await _requirements.GetByIdAsync(requirement.Id, ct);
            if (tracked is not null)
            {
                tracked.PatientId = survivorId;
                moves.Add(Move(nameof(SpecialTransfusionRequirement), tracked.Id, PatientMergeMoveAction.Reassigned));
            }
        }

        return moves;
    }

    private async Task<List<PatientMergeMove>> CombineAntigensAsync(long survivorId, long duplicateId, CancellationToken ct)
    {
        var moves = new List<PatientMergeMove>();
        var incoming = await _antigens.ListAsync(a => a.PatientId == duplicateId, ct);
        var existing = await _antigens.ListAsync(a => a.PatientId == survivorId, ct);
        foreach (var antigen in incoming)
        {
            if (existing.Any(e => e.BloodAttributeDefinitionId == antigen.BloodAttributeDefinitionId))
            {
                moves.Add(Move(nameof(AntigenProfile), antigen.Id, PatientMergeMoveAction.SkippedDuplicate));
                continue;
            }

            var tracked = await _antigens.GetByIdAsync(antigen.Id, ct);
            if (tracked is not null)
            {
                tracked.PatientId = survivorId;
                moves.Add(Move(nameof(AntigenProfile), tracked.Id, PatientMergeMoveAction.Reassigned));
            }
        }

        return moves;
    }

    private async Task<RuleResult> EvaluateMergeWorkupsAsync(long survivorId, long duplicateId, CancellationToken ct)
    {
        if (_workups is null)
        {
            return AntibodyIdentificationWorkupScopeRule.EvaluateMergeOpenWorkups(false, false);
        }

        var survivorHasOpen = await HasOpenWorkupAsync(survivorId, ct);
        var duplicateHasOpen = await HasOpenWorkupAsync(duplicateId, ct);
        return AntibodyIdentificationWorkupScopeRule.EvaluateMergeOpenWorkups(survivorHasOpen, duplicateHasOpen);
    }

    private Task<bool> HasOpenWorkupAsync(long patientId, CancellationToken ct) =>
        _workups!.AnyAsync(
            w => w.PatientId == patientId
                && (w.Status == AntibodyWorkupStatus.InProgress
                    || w.Status == AntibodyWorkupStatus.PendingInterpretation
                    || w.Status == AntibodyWorkupStatus.PendingSupervisorReview),
            ct);

    private static async Task<List<PatientMergeMove>> ReassignAsync<T>(
        IRepository<T> repository,
        System.Linq.Expressions.Expression<Func<T, bool>> predicate,
        Action<T> assign,
        string entityType,
        CancellationToken ct) where T : BaseEntity
    {
        var moves = new List<PatientMergeMove>();
        var rows = await repository.ListAsync(predicate, ct);
        foreach (var row in rows)
        {
            var tracked = await repository.GetByIdAsync(row.Id, ct);
            if (tracked is null)
            {
                continue;
            }

            assign(tracked);
            moves.Add(Move(entityType, tracked.Id, PatientMergeMoveAction.Reassigned));
        }

        return moves;
    }

    private static PatientMergeMove Move(string entityType, long entityId, PatientMergeMoveAction action) =>
        new()
        {
            EntityType = entityType,
            EntityId = entityId,
            Action = action
        };

    private DateTime Now() => _clock?.UtcNow ?? DateTime.UtcNow;

    private static bool SurvivorFieldsDrifted(Patient survivor, PatientMerge ledger) =>
        survivor.Deceased != ledger.SurvivorDeceasedAfter
        || survivor.DeceasedUtc != ledger.SurvivorDeceasedUtcAfter
        || survivor.RecentPregnancyUtc != ledger.SurvivorRecentPregnancyUtcAfter;

    private async Task<bool> HasActivitySinceAsync(long survivorId, DateTime mergedUtc, CancellationToken ct)
    {
        if (await _orders.AnyAsync(o => o.PatientId == survivorId && o.CreatedUtc > mergedUtc, ct))
        {
            return true;
        }

        if (await _specimens.AnyAsync(s => s.PatientId == survivorId && s.CreatedUtc > mergedUtc, ct))
        {
            return true;
        }

        if (await _results.AnyAsync(r => r.PatientId == survivorId && r.CreatedUtc > mergedUtc, ct))
        {
            return true;
        }

        if (await _crossmatches.AnyAsync(x => x.PatientId == survivorId && x.CreatedUtc > mergedUtc, ct))
        {
            return true;
        }

        if (await _allocations.AnyAsync(a => a.PatientId == survivorId && a.CreatedUtc > mergedUtc, ct))
        {
            return true;
        }

        if (await _issues.AnyAsync(i => i.PatientId == survivorId && i.CreatedUtc > mergedUtc, ct))
        {
            return true;
        }

        return await _transfusions.AnyAsync(t => t.PatientId == survivorId && t.CreatedUtc > mergedUtc, ct);
    }

    private async Task<bool> MovedRowChangedAsync(
        PatientMerge ledger,
        IReadOnlyList<PatientMergeMove> moves,
        CancellationToken ct)
    {
        foreach (var move in moves)
        {
            if (move.Action == PatientMergeMoveAction.SkippedDuplicate)
            {
                continue;
            }

            if (await RowChangedAsync(move, ledger.SurvivorPatientId, ledger.MergedUtc, ct))
            {
                return true;
            }
        }

        return false;
    }

    private async Task<bool> RowChangedAsync(
        PatientMergeMove move,
        long survivorId,
        DateTime mergedUtc,
        CancellationToken ct)
    {
        return move.EntityType switch
        {
            nameof(Encounter) => await ChangedPatientAsync(_encounters, move.EntityId, survivorId, mergedUtc, e => e.PatientId, ct),
            nameof(Order) => await ChangedPatientAsync(_orders, move.EntityId, survivorId, mergedUtc, o => o.PatientId, ct),
            nameof(Specimen) => await ChangedPatientAsync(_specimens, move.EntityId, survivorId, mergedUtc, s => s.PatientId, ct),
            nameof(Allocation) => await ChangedPatientAsync(_allocations, move.EntityId, survivorId, mergedUtc, a => a.PatientId, ct),
            nameof(Issue) => await ChangedPatientAsync(_issues, move.EntityId, survivorId, mergedUtc, i => i.PatientId, ct),
            nameof(Crossmatch) => await ChangedPatientAsync(_crossmatches, move.EntityId, survivorId, mergedUtc, x => x.PatientId, ct),
            nameof(TransfusionEvent) => await ChangedPatientAsync(_transfusions, move.EntityId, survivorId, mergedUtc, t => t.PatientId, ct),
            nameof(ReactionInvestigation) => await ChangedPatientAsync(_reactions, move.EntityId, survivorId, mergedUtc, r => r.PatientId, ct),
            nameof(BillingEvent) => await ChangedNullablePatientAsync(_billing, move.EntityId, survivorId, mergedUtc, b => b.PatientId, ct),
            nameof(TestResult) => await ChangedPatientAsync(_results, move.EntityId, survivorId, mergedUtc, r => r.PatientId, ct),
            nameof(BloodUnit) => await ChangedReservedAsync(move.EntityId, survivorId, mergedUtc, ct),
            nameof(AntibodyIdentificationWorkup) => _workups is null || await ChangedPatientAsync(_workups, move.EntityId, survivorId, mergedUtc, w => w.PatientId, ct),
            nameof(PatientIdentifier) => await ChangedPatientAsync(_identifiers, move.EntityId, survivorId, mergedUtc, i => i.PatientId, ct),
            nameof(AntibodyHistory) => await ChangedPatientAsync(_antibodies, move.EntityId, survivorId, mergedUtc, a => a.PatientId, ct),
            nameof(PatientBloodTypeHistory) => await ChangedPatientAsync(_bloodTypes, move.EntityId, survivorId, mergedUtc, h => h.PatientId, ct),
            nameof(SpecialTransfusionRequirement) => await ChangedPatientAsync(_requirements, move.EntityId, survivorId, mergedUtc, r => r.PatientId, ct),
            nameof(AntigenProfile) => await ChangedPatientAsync(_antigens, move.EntityId, survivorId, mergedUtc, a => a.PatientId, ct),
            nameof(DatElutionWorkup) => _datElutions is null || await ChangedPatientAsync(_datElutions, move.EntityId, survivorId, mergedUtc, w => w.PatientId, ct),
            nameof(PtagIdentifier) => _ptags is null || await ChangedPatientAsync(_ptags, move.EntityId, survivorId, mergedUtc, p => p.PatientId, ct),
            nameof(BloodComponentCompatibilityDecision) => _decisions is null || await ChangedPatientAsync(_decisions, move.EntityId, survivorId, mergedUtc, d => d.PatientId, ct),
            nameof(RhigEvaluation) => _rhig is null || await ChangedPatientAsync(_rhig, move.EntityId, survivorId, mergedUtc, r => r.PatientId, ct),
            nameof(LookbackNotification) => _lookback is null || await ChangedNullablePatientAsync(_lookback, move.EntityId, survivorId, mergedUtc, n => n.PatientId, ct),
            nameof(MtpActivation) => _mtpActivations is null || await ChangedPatientAsync(_mtpActivations, move.EntityId, survivorId, mergedUtc, m => m.PatientId, ct),
            nameof(SupplierOrderLine) => _supplierOrderLines is null || await ChangedNullablePatientAsync(_supplierOrderLines, move.EntityId, survivorId, mergedUtc, l => l.PatientId, ct),
            MotherLinkMove => await ChangedNullablePatientAsync(_patients, move.EntityId, survivorId, mergedUtc, p => p.MotherPatientId, ct),
            nameof(PatientTransplant) => _transplants is null || await ChangedPatientAsync(_transplants, move.EntityId, survivorId, mergedUtc, t => t.PatientId, ct),
            _ => _linked is null || !_linked.Handles(move.EntityType) || await _linked.ChangedAsync(move.EntityType, move.EntityId, survivorId, mergedUtc, ct)
        };
    }

    private static async Task<bool> ChangedPatientAsync<T>(
        IRepository<T> repository,
        long id,
        long survivorId,
        DateTime mergedUtc,
        Func<T, long> patientId,
        CancellationToken ct) where T : BaseEntity
    {
        var row = await repository.GetByIdAsync(id, ct);
        return row is null || patientId(row) != survivorId || row.ModifiedUtc > mergedUtc;
    }

    private static async Task<bool> ChangedNullablePatientAsync<T>(
        IRepository<T> repository,
        long id,
        long survivorId,
        DateTime mergedUtc,
        Func<T, long?> patientId,
        CancellationToken ct) where T : BaseEntity
    {
        var row = await repository.GetByIdAsync(id, ct);
        return row is null || patientId(row) != survivorId || row.ModifiedUtc > mergedUtc;
    }

    private async Task<bool> ChangedReservedAsync(long id, long survivorId, DateTime mergedUtc, CancellationToken ct)
    {
        var row = await _units.GetByIdAsync(id, ct);
        return row is null || row.ReservedPatientId != survivorId || row.ModifiedUtc > mergedUtc;
    }

    private async Task RestoreMoveAsync(PatientMergeMove move, long duplicateId, CancellationToken ct)
    {
        switch (move.EntityType)
        {
            case var linked when _linked?.Handles(linked) == true:
                await _linked.AssignAsync(linked, move.EntityId, duplicateId, ct);
                break;
            case nameof(PatientTransplant) when _transplants is not null:
                await AssignAsync(_transplants, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(Encounter):
                await AssignAsync(_encounters, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(Order):
                await AssignAsync(_orders, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(Specimen):
                await AssignAsync(_specimens, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(Allocation):
                await AssignAsync(_allocations, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(Issue):
                await AssignAsync(_issues, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(Crossmatch):
                await AssignAsync(_crossmatches, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(TransfusionEvent):
                await AssignAsync(_transfusions, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(ReactionInvestigation):
                await AssignAsync(_reactions, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(BillingEvent):
                await AssignAsync(_billing, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(TestResult):
                await AssignAsync(_results, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(BloodUnit):
                await AssignAsync(_units, move.EntityId, row => row.ReservedPatientId = duplicateId, ct);
                break;
            case nameof(AntibodyIdentificationWorkup):
                if (_workups is not null)
                {
                    await AssignAsync(_workups, move.EntityId, row => row.PatientId = duplicateId, ct);
                }
                break;
            case nameof(PatientIdentifier):
                await AssignAsync(_identifiers, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(AntibodyHistory):
                await AssignAsync(_antibodies, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(PatientBloodTypeHistory):
                await AssignAsync(_bloodTypes, move.EntityId, row =>
                {
                    row.PatientId = duplicateId;
                    if (move.Action == PatientMergeMoveAction.BloodTypeDemoted)
                    {
                        row.IsCurrent = true;
                    }
                }, ct);
                break;
            case nameof(SpecialTransfusionRequirement):
                await AssignAsync(_requirements, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(AntigenProfile):
                await AssignAsync(_antigens, move.EntityId, row => row.PatientId = duplicateId, ct);
                break;
            case nameof(DatElutionWorkup):
                if (_datElutions is not null)
                {
                    await AssignAsync(_datElutions, move.EntityId, row => row.PatientId = duplicateId, ct);
                }
                break;
            case nameof(PtagIdentifier):
                if (_ptags is not null)
                {
                    await AssignAsync(_ptags, move.EntityId, row => row.PatientId = duplicateId, ct);
                }
                break;
            case nameof(BloodComponentCompatibilityDecision):
                if (_decisions is not null)
                {
                    await AssignAsync(_decisions, move.EntityId, row => row.PatientId = duplicateId, ct);
                }
                break;
            case nameof(RhigEvaluation):
                if (_rhig is not null)
                {
                    await AssignAsync(_rhig, move.EntityId, row => row.PatientId = duplicateId, ct);
                }
                break;
            case nameof(LookbackNotification):
                if (_lookback is not null)
                {
                    await AssignAsync(_lookback, move.EntityId, row => row.PatientId = duplicateId, ct);
                }
                break;
            case nameof(MtpActivation):
                if (_mtpActivations is not null)
                {
                    await AssignAsync(_mtpActivations, move.EntityId, row => row.PatientId = duplicateId, ct);
                }
                break;
            case nameof(SupplierOrderLine):
                if (_supplierOrderLines is not null)
                {
                    await AssignAsync(_supplierOrderLines, move.EntityId, row => row.PatientId = duplicateId, ct);
                }
                break;
            case MotherLinkMove:
                await AssignAsync(_patients, move.EntityId, row => row.MotherPatientId = duplicateId, ct);
                break;
        }
    }

    private static async Task AssignAsync<T>(
        IRepository<T> repository,
        long id,
        Action<T> assign,
        CancellationToken ct) where T : BaseEntity
    {
        var row = await repository.GetByIdAsync(id, ct);
        if (row is not null)
        {
            assign(row);
        }
    }

    private async Task<OperationResult<Patient>?> RejectUnmergeUnauthorizedAsync(CancellationToken ct)
    {
        if (_permissions is null)
        {
            return null;
        }

        var userName = _currentUser?.UserName ?? string.Empty;
        var allowed = await _permissions.HasPermissionAsync(
            userName, PermissionCodes.PatientMerge, ct);
        var auth = PatientUnmergeRule.EvaluatePermission(allowed);
        return auth.Severity == RuleSeverity.HardStop
            ? OperationResult<Patient>.Fail(auth.Message)
            : null;
    }

    private async Task<OperationResult<Patient>?> RejectUnauthorizedAsync(CancellationToken ct)
    {
        if (_permissions is null)
        {
            return null;
        }

        var userName = _currentUser?.UserName ?? string.Empty;
        var allowed = await _permissions.HasPermissionAsync(
            userName, PermissionCodes.PatientMerge, ct);
        var auth = PatientAuthorizationRule.EvaluateMerge(allowed);
        return auth.Severity == RuleSeverity.HardStop
            ? OperationResult<Patient>.Fail(auth.Message)
            : null;
    }
}
