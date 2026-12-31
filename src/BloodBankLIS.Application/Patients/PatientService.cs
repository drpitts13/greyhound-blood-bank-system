using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.PatientWorkspace;
using BloodBankLIS.Application.Specimens;
using BloodBankLIS.Application.Workspace;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Patients;

/// <summary>
/// Patient demographic create and update. MRN is immutable after create; ADT inbound may still
/// overwrite name, date of birth, and sex on a later message without this service.
/// Name changes retain the previous display name as a historical alias with a required reason.
/// </summary>
public sealed class PatientService
{
    private const int NameMaxLength = 100;

    private readonly IRepository<Patient> _patients;
    private readonly FacilityPolicyService? _policy;
    private readonly IRepository<PatientIdentifier>? _identifiers;
    private readonly PatientHistoricalAliasWriter? _aliasWriter;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly SpecimenService _specimens;
    private readonly AlertService? _alerts;
    private readonly IRepository<Specimen>? _specimenRows;
    private readonly IAuditWriter? _audit;
    private readonly ICurrentUser? _currentUser;
    private readonly IPermissionEvaluator? _permissions;
    private readonly IRepository<PatientBloodTypeHistory>? _bloodTypes;
    private readonly IRepository<AntibodyHistory>? _antibodies;
    private readonly IRepository<SpecialTransfusionRequirement>? _requirements;
    private readonly IRepository<BloodAttributeDefinition>? _attributes;
    private readonly IRepository<ReactionInvestigation>? _reactions;
    private readonly IRepository<MtpActivation>? _mtps;
    private readonly IRepository<Issue>? _issues;
    private readonly IRepository<SpecialRequirementDefinition>? _requirementDefinitions;
    private readonly IRepository<Encounter>? _encounters;

    private readonly IRepository<PatientDuplicateDismissal>? _dismissals;

    // The facility's calendar day for "today" (end-user testing pass 69: the UTC day turned over at 19:00 Eastern).
    private readonly IFacilityTimeZone? _facilityTimeZone;

    public PatientService(
        IRepository<Patient> patients,
        IUnitOfWork unitOfWork,
        IClock clock,
        SpecimenService specimens,
        IAuditWriter? audit = null,
        ICurrentUser? currentUser = null,
        IPermissionEvaluator? permissions = null,
        IRepository<PatientIdentifier>? identifiers = null,
        PatientHistoricalAliasWriter? aliasWriter = null,
        IRepository<PatientBloodTypeHistory>? bloodTypes = null,
        IRepository<AntibodyHistory>? antibodies = null,
        IRepository<SpecialTransfusionRequirement>? requirements = null,
        IRepository<SpecialRequirementDefinition>? requirementDefinitions = null,
        IRepository<Encounter>? encounters = null,
        IRepository<PatientDuplicateDismissal>? dismissals = null,
        FacilityPolicyService? policy = null,
        AlertService? alerts = null,
        IRepository<Specimen>? specimenRows = null,
        IFacilityTimeZone? facilityTimeZone = null,
        IRepository<BloodAttributeDefinition>? attributes = null,
        IRepository<ReactionInvestigation>? reactions = null,
        IRepository<Issue>? issues = null,
        IRepository<MtpActivation>? mtps = null)
    {
        _mtps = mtps;
        _issues = issues;
        _reactions = reactions;
        _attributes = attributes;
        _facilityTimeZone = facilityTimeZone;
        _alerts = alerts;
        _specimenRows = specimenRows;
        _policy = policy;
        _dismissals = dismissals;
        _encounters = encounters;
        _requirementDefinitions = requirementDefinitions;
        _bloodTypes = bloodTypes;
        _antibodies = antibodies;
        _requirements = requirements;
        _patients = patients;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _specimens = specimens;
        _audit = audit;
        _currentUser = currentUser;
        _permissions = permissions;
        _identifiers = identifiers;
        _aliasWriter = aliasWriter ?? (identifiers is null ? null : new PatientHistoricalAliasWriter(identifiers));
    }

    public async Task<IReadOnlyList<PatientDto>> ListDtosAsync(CancellationToken ct = default)
    {
        var patients = await _patients.ListAsync(ct);
        return await ToListDtosAsync(patients
            .OrderBy(p => p.LastName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.FirstName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.MedicalRecordNumber, StringComparer.OrdinalIgnoreCase)
            .ToList(), null, ct);
    }

    /// <summary>Adds what a list row shows: former names, blood type, antibodies, requirements, and open visits.</summary>
    /// <param name="only">The charts to read for, or null for all of them.</param>
    private async Task<IReadOnlyList<PatientDto>> ToListDtosAsync(IReadOnlyList<Patient> patients, IReadOnlyCollection<long>? only, CancellationToken ct)
    {
        var withMothers = only is null ? null : patients.Select(p => p.MotherPatientId).OfType<long>().Concat(only).Distinct().ToList();
        var aliases = _identifiers is null
            ? Array.Empty<PatientIdentifier>()
            : only is null ? await _identifiers.ListAsync(ct) : await _identifiers.ListAsync(i => only.Contains(i.PatientId), ct);
        var byPatient = aliases
            .Where(IsHistoricalAlias)
            .GroupBy(a => a.PatientId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<PatientAliasDto>)g
                .OrderBy(a => a.IdentifierType)
                .ThenBy(a => a.Value, StringComparer.OrdinalIgnoreCase)
                .Select(PatientAliasDto.From)
                .ToList());

        var now = _clock.UtcNow;
        var currentTypes = _bloodTypes is null
            ? Array.Empty<PatientBloodTypeHistory>().ToLookup(t => t.PatientId)
            : (await (only is null ? _bloodTypes.ListAsync(t => t.IsCurrent && t.InvalidatedUtc == null, ct) : _bloodTypes.ListAsync(t => t.IsCurrent && t.InvalidatedUtc == null && only.Contains(t.PatientId), ct))).ToLookup(t => t.PatientId);
        var antibodies = _antibodies is null
            ? Array.Empty<AntibodyHistory>().ToLookup(a => a.PatientId)
            : (await (only is null ? _antibodies.ListAsync(a => a.IsActive, ct) : _antibodies.ListAsync(a => a.IsActive && withMothers!.Contains(a.PatientId), ct))).ToLookup(a => a.PatientId);
        var requirements = _requirements is null
            ? Array.Empty<SpecialTransfusionRequirement>().ToLookup(r => r.PatientId)
            : (await (only is null ? _requirements.ListAsync(r => r.IsActive, ct) : _requirements.ListAsync(r => r.IsActive && only.Contains(r.PatientId), ct))).ToLookup(r => r.PatientId);
        var informational = _requirementDefinitions is null
            ? null
            : PatientBloodBankFlags.InformationalIds(await _requirementDefinitions.ListAsync(ct));
        var openVisits = _encounters is null
            ? Array.Empty<Encounter>().ToLookup(e => e.PatientId)
            : (await (only is null ? _encounters.ListAsync(e => e.Status == EncounterStatus.Active && e.DischargeUtc == null, ct) : _encounters.ListAsync(e => e.Status == EncounterStatus.Active && e.DischargeUtc == null && only.Contains(e.PatientId), ct))).ToLookup(e => e.PatientId);
        var underInvestigation = _reactions is null
            ? new HashSet<long>()
            : (await (only is null ? _reactions.ListAsync(r => r.Status != ReactionInvestigationStatus.Closed, ct) : _reactions.ListAsync(r => r.Status != ReactionInvestigationStatus.Closed && only.Contains(r.PatientId), ct))).Select(r => r.PatientId).ToHashSet();
        // Pass 340: a massive transfusion protocol still open for the patient.
        var mtpActive = _mtps is null
            ? new HashSet<long>()
            : (await (only is null ? _mtps.ListAsync(m => m.Status == MtpActivationStatus.Active, ct) : _mtps.ListAsync(m => m.Status == MtpActivationStatus.Active && only.Contains(m.PatientId), ct))).Select(m => m.PatientId).ToHashSet();

        return patients
            .Select(p => PatientDto.From(p, byPatient.GetValueOrDefault(p.Id)) with
            {
                CurrentBloodType = PatientBloodBankFlags.CurrentBloodType(currentTypes[p.Id]),
                ActiveAntibodies = PatientBloodBankFlags.ActiveAntibodies(antibodies[p.Id]),
                ActiveSpecialRequirements = PatientBloodBankFlags.RequirementsInEffect(requirements[p.Id], now, informational),
                InformationalNotes = PatientBloodBankFlags.NotesInEffect(requirements[p.Id], now, informational),
                ReactionUnderInvestigation = underInvestigation.Contains(p.Id),
                MtpActive = mtpActive.Contains(p.Id),
                MaternalAntibodies = p.MotherPatientId is long motherId
                    ? PatientBloodBankFlags.ActiveAntibodies(antibodies[motherId])
                    : []
            })
            .Select(d =>
            {
                var (visit, otherOpen) = CurrentVisit.For(openVisits[d.Id]);
                return visit is null
                    ? d
                    : d with { CurrentVisitNumber = visit.VisitNumber, CurrentVisitWhere = CurrentVisit.Where(visit), OtherOpenVisits = otherOpen };
            })
            .ToList();
    }

    /// <summary>One page of patients matching every search word. The database filters and pages.</summary>
    public async Task<PagedResult<PatientDto>> SearchAsync(string? query, int? skip, int? take, CancellationToken ct = default)
    {
        var (from, size) = PagedResult<PatientDto>.Clamp(skip, take);
        IQueryable<Patient> Match(IQueryable<Patient> q) => _identifiers is null
            ? q
            : RecordSearchService.MatchPatients(q, _identifiers.Query(), query);

        var total = await _patients.CountAsync(Match, ct);
        var rows = await _patients.PageAsync(
            q => Match(q).OrderBy(p => p.LastName).ThenBy(p => p.FirstName).ThenBy(p => p.MedicalRecordNumber).ThenBy(p => p.Id),
            from, size, ct);
        var ids = rows.Select(p => p.Id).ToList();
        return new PagedResult<PatientDto>(await ToListDtosAsync(rows, ids, ct), total, from, size);
    }

    /// <summary>The patient as the list shows them, with blood type, antibodies, and alerts.</summary>
    public async Task<PatientDto?> GlanceAsync(long id, CancellationToken ct = default) =>
        await _patients.GetByIdAsync(id, ct) is { } patient ? (await ToListDtosAsync([patient], [id], ct)).Single() : null;

    public async Task<PatientDto?> GetDtoAsync(long id, CancellationToken ct = default)
    {
        var patient = await _patients.GetByIdAsync(id, ct);
        if (patient is null)
        {
            return null;
        }

        return PatientDto.From(patient, await ListAliasesAsync(id, ct));
    }

    public async Task<IReadOnlyList<PatientAliasDto>> ListAliasesAsync(long patientId, CancellationToken ct = default)
    {
        if (_identifiers is null)
        {
            return Array.Empty<PatientAliasDto>();
        }

        // Spelled out rather than calling IsHistoricalAlias: the database cannot run a C# method,
        // and the untranslatable query stopped every patient chart from opening.
        var rows = await _identifiers.ListAsync(i => i.PatientId == patientId
            && i.IsActive
            && (i.IdentifierType == IdentityTokenType.PriorFullName
                || i.IdentifierType == IdentityTokenType.PriorMedicalRecordNumber
                || i.IdentifierType == IdentityTokenType.Other
                || i.IdentifierType == IdentityTokenType.AccountNumber), ct);
        return rows
            .OrderBy(a => a.IdentifierType)
            .ThenBy(a => a.Value, StringComparer.OrdinalIgnoreCase)
            .Select(PatientAliasDto.From)
            .ToList();
    }

    /// <summary>
    /// Records an append-only chart-open event. List/search is not treated as access.
    /// </summary>
    public async Task RecordAccessAsync(long patientId, CancellationToken ct = default)
    {
        if (_audit is null)
        {
            return;
        }

        _audit.Record(
            AuditEventType.PatientAccess,
            nameof(Patient),
            patientId,
            newValue: new { PatientId = patientId },
            reason: "Patient record opened.");
        await _unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Active patients who may be the person being registered (<see cref="PossibleDuplicatePatientRule"/>), so the
    /// registrar can open the existing chart instead of making a second one. Needs the same permission as registering.
    /// </summary>
    public async Task<OperationResult<IReadOnlyList<PatientDto>>> ListPossibleDuplicatesAsync(
        string? lastName, string? firstName, DateOnly dateOfBirth, CancellationToken ct = default)
    {
        var denied = await RejectUnauthorizedAsync(PatientAuthorizationRule.EvaluateCreate, ct);
        if (denied is not null)
        {
            return OperationResult<IReadOnlyList<PatientDto>>.Fail(denied.Error ?? "Not permitted.");
        }

        var matches = await FindPossibleDuplicatePatientsAsync(lastName, firstName, dateOfBirth, ct);
        return OperationResult<IReadOnlyList<PatientDto>>.Ok(matches.Select(p => PatientDto.From(p)).ToList());
    }

    /// <summary>
    /// Pairs of active charts that may be one person, by the same rule as registration, including patients registered
    /// by ADT. Each comes with its blood bank flags (type, antibodies, requirements) so staff can judge which chart
    /// holds the history before merging. Read-only; merging stays on the chart (patient.merge).
    /// </summary>
    public async Task<OperationResult<IReadOnlyList<PossibleDuplicatePairDto>>> ListPossibleDuplicatePairsAsync(CancellationToken ct = default)
    {
        if (_permissions is not null)
        {
            var auth = PatientAuthorizationRule.EvaluateMerge(
                await _permissions.HasPermissionAsync(_currentUser?.UserName ?? string.Empty, PermissionCodes.PatientMerge, ct));
            if (auth.Severity == RuleSeverity.HardStop)
            {
                return OperationResult<IReadOnlyList<PossibleDuplicatePairDto>>.Fail(auth.Message);
            }
        }

        return OperationResult<IReadOnlyList<PossibleDuplicatePairDto>>.Ok(await ComputePossibleDuplicatePairsAsync(ct));
    }

    /// <summary>
    /// The charts this one may duplicate (same pairs as the report, dismissed pairs left out), each with its blood bank
    /// flags, so whoever opens the chart sees that the history may be on another one. End-user testing pass 47: an EHR
    /// registration created a second chart for Riley Demo-Multi, with no blood type, and the chart said nothing.
    /// </summary>
    public async Task<IReadOnlyList<PossibleDuplicateOfDto>> PossibleDuplicatesOfAsync(long patientId, CancellationToken ct = default) =>
        (await ComputePossibleDuplicatePairsAsync(ct))
            .Where(p => p.First.Id == patientId || p.Second.Id == patientId)
            .Select(p => new PossibleDuplicateOfDto(p.First.Id == patientId ? p.Second : p.First, p.Reason))
            .ToList();

    private async Task<IReadOnlyList<PossibleDuplicatePairDto>> ComputePossibleDuplicatePairsAsync(CancellationToken ct)
    {
        var active = (await ListDtosAsync(ct)).Where(p => p.Status != PatientStatus.Merged && !p.Unidentified).ToList();
        var reasons = new Dictionary<(long, long), List<string>>();
        void AddPair(PatientDto a, PatientDto b, string reason)
        {
            var (first, second) = Older(a, b);
            var key = (first.Id, second.Id);
            if (!reasons.TryGetValue(key, out var list))
            {
                reasons[key] = list = new List<string>();
            }

            if (!list.Contains(reason))
            {
                list.Add(reason);
            }
        }

        var chartOf = active.ToDictionary(p => p.Id);
        foreach (var (first, second, reason) in DuplicatePatientRule.Find(active.Select(p =>
            new DuplicatePatientRule.Person(p.Id, p.LastName, p.FirstName, p.DateOfBirth, p.Sex))))
        {
            AddPair(chartOf[first.Id], chartOf[second.Id], reason);
        }

        // The same identifier from another system (an enterprise id) on two active charts is the same person's id.
        if (_identifiers is not null)
        {
            var byId = chartOf;
            var shared = (await _identifiers.ListAsync(i => i.IsActive && i.IdentifierType == IdentityTokenType.Other, ct))
                .Where(i => byId.ContainsKey(i.PatientId))
                .GroupBy(i => i.Value.Trim().ToUpperInvariant());
            foreach (var group in shared)
            {
                var owners = group.Select(i => i.PatientId).Distinct().Select(id => byId[id]).ToList();
                for (var i = 0; i < owners.Count; i++)
                {
                    for (var j = i + 1; j < owners.Count; j++)
                    {
                        // The chart that first held it names the authority; a later chart's copy is marked "also on".
                        var sample = group.OrderBy(i => i.Id).First();
                        AddPair(owners[i], owners[j], PossibleDuplicatePatientRule.SharedIdentifier(sample.Value, sample.AssigningAuthority));
                    }
                }
            }
        }

        var byPatientId = chartOf;
        // A pair a reviewer found to be different people stays off while nothing new links them.
        var dismissed = _dismissals is null
            ? new Dictionary<(long, long), string>()
            : (await _dismissals.ListAsync(ct)).ToDictionary(d => (d.FirstPatientId, d.SecondPatientId), d => d.ReviewedReasons);
        var pairs = reasons
            .Select(kv => new PossibleDuplicatePairDto(byPatientId[kv.Key.Item1], byPatientId[kv.Key.Item2], string.Join("; ", kv.Value)))
            .Where(pair => !dismissed.TryGetValue(OrderedKey(pair.First.Id, pair.Second.Id), out var reviewed)
                || !PossibleDuplicatePatientRule.StillDismissed(pair.Reason, reviewed))
            .ToList();

        // Pass 318: what each chart holds, so the reviewer keeps the one with the history.
        var ids = pairs.SelectMany(p => new[] { p.First.Id, p.Second.Id }).Distinct().ToList();
        var specimenCounts = _specimenRows is null || ids.Count == 0
            ? new Dictionary<long, int>()
            : (await _specimenRows.ListAsync(s => ids.Contains(s.PatientId), ct)).GroupBy(s => s.PatientId).ToDictionary(g => g.Key, g => g.Count());
        var issueCounts = _issues is null || ids.Count == 0
            ? new Dictionary<long, int>()
            : (await _issues.ListAsync(i => ids.Contains(i.PatientId), ct)).GroupBy(i => i.PatientId).ToDictionary(g => g.Key, g => g.Count());
        ChartActivityDto Activity(long id) => new(specimenCounts.GetValueOrDefault(id), issueCounts.GetValueOrDefault(id));
        pairs = pairs.Select(p => p with { FirstActivity = Activity(p.First.Id), SecondActivity = Activity(p.Second.Id) }).ToList();
        return pairs.OrderBy(p => p.First.LastName, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.First.MedicalRecordNumber).ToList();

        static (PatientDto First, PatientDto Second) Older(PatientDto a, PatientDto b) =>
            (a.CreatedUtc, a.Id).CompareTo((b.CreatedUtc, b.Id)) <= 0 ? (a, b) : (b, a);
    }

    private static (long, long) OrderedKey(long a, long b) => a < b ? (a, b) : (b, a);

    /// <summary>
    /// Records that a listed pair are different people, with the reason (patient.merge; audited). The pair leaves the
    /// report until a new reason links the two charts.
    /// </summary>
    public async Task<OperationResult<PossibleDuplicatePairDto>> DismissPossibleDuplicateAsync(
        DismissPossibleDuplicateRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (_dismissals is null)
        {
            return OperationResult<PossibleDuplicatePairDto>.Fail("Duplicate review is not configured.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return OperationResult<PossibleDuplicatePairDto>.Fail("Say why these charts are different people.");
        }

        var listed = await ListPossibleDuplicatePairsAsync(ct);
        if (!listed.Succeeded)
        {
            return OperationResult<PossibleDuplicatePairDto>.Fail(listed.Error ?? "Not authorized.");
        }

        var key = OrderedKey(request.FirstPatientId, request.SecondPatientId);
        var pair = listed.Value!.FirstOrDefault(p => OrderedKey(p.First.Id, p.Second.Id) == key);
        if (pair is null)
        {
            return OperationResult<PossibleDuplicatePairDto>.Fail("These two charts are not on the Possible duplicates list.");
        }

        var now = _clock.UtcNow;
        var user = _currentUser?.UserName ?? "system";
        var existing = await _dismissals.FirstOrDefaultAsync(d => d.FirstPatientId == key.Item1 && d.SecondPatientId == key.Item2, ct);
        if (existing is null)
        {
            await _dismissals.AddAsync(new PatientDuplicateDismissal
            {
                FirstPatientId = key.Item1,
                SecondPatientId = key.Item2,
                ReviewedReasons = pair.Reason ?? string.Empty,
                Reason = request.Reason.Trim(),
                DismissedBy = user,
                DismissedUtc = now
            }, ct);
        }
        else
        {
            existing.ReviewedReasons = pair.Reason ?? string.Empty;
            existing.Reason = request.Reason.Trim();
            existing.DismissedBy = user;
            existing.DismissedUtc = now;
            _dismissals.Update(existing);
        }

        _audit?.Record(
            AuditEventType.Update,
            nameof(Patient),
            pair.First.Id,
            newValue: new
            {
                NotDuplicateOf = pair.Second.MedicalRecordNumber,
                pair.First.MedicalRecordNumber,
                ListedBecause = pair.Reason
            },
            reason: $"Not the same person as {pair.Second.MedicalRecordNumber}: {request.Reason.Trim()}");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<PossibleDuplicatePairDto>.Ok(pair);
    }

    private async Task<List<Patient>> FindPossibleDuplicatePatientsAsync(
        string? lastName, string? firstName, DateOnly dateOfBirth, CancellationToken ct)
    {
        if (dateOfBirth == default)
        {
            return [];
        }

        // Unidentified charts share a placeholder name and an estimated birth date; they are never a name match.
        var sameBirthday = await _patients.ListAsync(p => p.DateOfBirth == dateOfBirth && p.Status != PatientStatus.Merged && !p.Unidentified, ct);
        return sameBirthday
            .Where(p => PossibleDuplicatePatientRule.IsPossibleDuplicate(lastName, firstName, dateOfBirth, p.LastName, p.FirstName, p.DateOfBirth))
            .OrderBy(p => p.MedicalRecordNumber, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string DescribeForMatch(Patient p) =>
        $"MRN {p.MedicalRecordNumber} ({p.LastName}, {p.FirstName}, born {p.DateOfBirth:yyyy-MM-dd})";

    /// <summary>The patient's linked mother and the infants linked to the patient, with current ABO/Rh and active antibodies.</summary>
    public async Task<PatientFamilyDto?> GetFamilyAsync(long patientId, CancellationToken ct = default)
    {
        var patient = await _patients.GetByIdAsync(patientId, ct);
        if (patient is null)
        {
            return null;
        }

        var mother = patient.MotherPatientId is long motherId ? await _patients.GetByIdAsync(motherId, ct) : null;
        var infants = (await _patients.ListAsync(p => p.MotherPatientId == patientId && p.Status != PatientStatus.Merged, ct))
            .OrderBy(p => p.DateOfBirth)
            .ToList();
        var ids = infants.Select(i => i.Id).Append(mother?.Id ?? 0).Where(i => i > 0).ToList();
        var types = _bloodTypes is null
            ? Array.Empty<PatientBloodTypeHistory>().ToLookup(t => t.PatientId)
            : (await _bloodTypes.ListAsync(t => ids.Contains(t.PatientId) && t.IsCurrent && t.InvalidatedUtc == null, ct)).ToLookup(t => t.PatientId);
        var antibodies = _antibodies is null
            ? Array.Empty<AntibodyHistory>().ToLookup(a => a.PatientId)
            : (await _antibodies.ListAsync(a => ids.Contains(a.PatientId) && a.IsActive, ct)).ToLookup(a => a.PatientId);
        FamilyMemberDto Member(Patient p) => new(
            p.Id, p.MedicalRecordNumber, $"{p.LastName}, {p.FirstName}", p.DateOfBirth, p.Sex,
            PatientBloodBankFlags.CurrentBloodType(types[p.Id]),
            PatientBloodBankFlags.ActiveAntibodies(antibodies[p.Id]),
            types[p.Id].Where(t => t.IsCurrent && t.InvalidatedUtc is null).OrderByDescending(t => t.Id).Select(t => (RhType?)t.RhD).FirstOrDefault());

        return new PatientFamilyDto(mother is null ? null : Member(mother), infants.Select(Member).ToList())
        {
            MaternalAntigenNegative = mother is null ? [] : await MaternalAntigenNegativeAsync(patient.Id, antibodies[mother.Id].ToList(), ct)
        };
    }

    /// <summary>
    /// Pass 110: the mother's clinically significant antibodies the infant has no antigen-negative cover for yet (no active
    /// antigen-negative requirement for that antigen, and no such antibody of the infant's own).
    /// </summary>
    private async Task<IReadOnlyList<MaternalAntigenSuggestionDto>> MaternalAntigenNegativeAsync(
        long infantId, IReadOnlyList<AntibodyHistory> motherAntibodies, CancellationToken ct)
    {
        if (_attributes is null || motherAntibodies.Count == 0)
        {
            return [];
        }

        var definitions = (await _attributes.ListAsync(d => d.IsActive, ct)).ToDictionary(d => d.Id);
        var maternal = BloodBankLIS.Application.Compatibility.BloodAttributeCompatLoader.ClinicallySignificant(motherAntibodies, definitions);
        if (maternal.Count == 0)
        {
            return [];
        }

        var now = _clock.UtcNow;
        var covered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (_requirements is not null)
        {
            foreach (var r in await _requirements.ListAsync(r => r.PatientId == infantId && r.IsActive && r.AntigenCode != null, ct))
            {
                if (r.EffectiveUtc <= now && (r.ExpiresUtc is null || r.ExpiresUtc > now))
                {
                    covered.Add(r.AntigenCode!.Trim());
                }
            }
        }

        if (_antibodies is not null)
        {
            var own = await _antibodies.ListAsync(a => a.PatientId == infantId, ct);
            foreach (var a in BloodBankLIS.Application.Compatibility.BloodAttributeCompatLoader.ClinicallySignificant(own, definitions))
            {
                covered.Add(a.Code);
            }
        }

        return maternal
            .Where(a => !covered.Contains(a.Code))
            .GroupBy(a => a.Code, StringComparer.OrdinalIgnoreCase)
            .Select(g => new MaternalAntigenSuggestionDto(g.First().Code, g.First().AntibodyName))
            .OrderBy(s => s.AntigenCode, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Links the infant's chart to the mother's chart by her MRN (<see cref="MotherInfantLinkRule"/>); audited.</summary>
    public async Task<OperationResult<Patient>> LinkMotherAsync(long infantId, LinkMotherRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var denied = await RejectUnauthorizedAsync(PatientAuthorizationRule.EvaluateWrite, ct);
        if (denied is not null)
        {
            return denied;
        }

        var infant = await _patients.GetByIdAsync(infantId, ct);
        if (infant is null)
        {
            return OperationResult<Patient>.Fail($"No patient {infantId}.");
        }

        var mrn = request.MotherMrn?.Trim() ?? string.Empty;
        var mother = mrn.Length == 0 ? null : await _patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == mrn, ct);
        var check = MotherInfantLinkRule.Evaluate(infant.Id, infant.Status, infant.DateOfBirth, mother?.Id, mother?.Status, mother?.DateOfBirth, mother?.MotherPatientId);
        if (check.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Patient>.Fail(check.Message);
        }

        if (infant.MotherPatientId == mother!.Id)
        {
            return OperationResult<Patient>.Fail($"This chart is already linked to {mother.MedicalRecordNumber}.");
        }

        var previous = infant.MotherPatientId;
        infant.MotherPatientId = mother.Id;
        _patients.Update(infant);
        _audit?.Record(
            AuditEventType.Update,
            nameof(Patient),
            infant.Id,
            oldValue: new { MotherPatientId = previous },
            newValue: new { MotherPatientId = mother.Id, MotherMrn = mother.MedicalRecordNumber },
            reason: $"Mother linked: {mother.MedicalRecordNumber}.");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Patient>.Ok(infant);
    }

    /// <summary>Removes the mother link with a reason (linked to the wrong chart); the earlier link stays in the audit trail.</summary>
    public async Task<OperationResult<Patient>> UnlinkMotherAsync(long infantId, UnlinkMotherRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var denied = await RejectUnauthorizedAsync(PatientAuthorizationRule.EvaluateWrite, ct);
        if (denied is not null)
        {
            return denied;
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return OperationResult<Patient>.Fail("Give a reason to remove the mother link.");
        }

        var infant = await _patients.GetByIdAsync(infantId, ct);
        if (infant?.MotherPatientId is not long motherId)
        {
            return OperationResult<Patient>.Fail("This chart has no mother linked.");
        }

        infant.MotherPatientId = null;
        _patients.Update(infant);
        _audit?.Record(
            AuditEventType.Update,
            nameof(Patient),
            infant.Id,
            oldValue: new { MotherPatientId = motherId },
            newValue: new { MotherPatientId = (long?)null },
            reason: $"Mother link removed: {request.Reason.Trim()}");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Patient>.Ok(infant);
    }

    /// <summary>Unidentified patients not yet merged into an identified chart, oldest first.</summary>
    public async Task<IReadOnlyList<PatientDto>> ListUnidentifiedAsync(CancellationToken ct = default)
    {
        var hours = _policy is null
            ? UnidentifiedPatientRule.DefaultReminderHours
            : await _policy.GetUnidentifiedReminderHoursAsync(ct);
        var now = _clock.UtcNow;
        return (await _patients.ListAsync(p => p.Unidentified && p.Status != PatientStatus.Merged, ct))
            .OrderBy(p => p.CreatedUtc)
            .Select(p => PatientDto.From(p) with
            {
                UnidentifiedPastReminder = UnidentifiedPatientRule.IsPastReminder(p.CreatedUtc, now, hours)
            })
            .ToList();
    }

    /// <summary>
    /// Registers an unidentified emergency patient in one step: the temporary MRN and name come from the date and the
    /// day's next number (UNK-20261108-01, UNIDENTIFIED, TRAUMA 20261108-01), the birth date from the estimated age.
    /// No duplicate check: the chart is merged into the identified patient's once known.
    /// </summary>
    public async Task<OperationResult<Patient>> CreateUnidentifiedAsync(CreateUnidentifiedPatientRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var denied = await RejectUnauthorizedAsync(PatientAuthorizationRule.EvaluateCreate, ct);
        if (denied is not null)
        {
            return denied;
        }

        var check = UnidentifiedPatientRule.Evaluate(request.Sex, request.EstimatedAgeYears);
        if (check.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Patient>.Fail(check.Message);
        }

        var now = _clock.UtcNow;
        var prefix = UnidentifiedPatientRule.DayPrefix(now);
        var taken = (await _patients.ListAsync(p => p.MedicalRecordNumber.StartsWith(prefix), ct))
            .Select(p => p.MedicalRecordNumber)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sequence = taken.Count + 1;
        while (taken.Contains(UnidentifiedPatientRule.Mrn(now, sequence)))
        {
            sequence++;
        }

        var patient = new Patient
        {
            MedicalRecordNumber = UnidentifiedPatientRule.Mrn(now, sequence),
            LastName = UnidentifiedPatientRule.LastName,
            FirstName = UnidentifiedPatientRule.FirstName(now, sequence),
            DateOfBirth = UnidentifiedPatientRule.EstimatedBirthDate(DateOnly.FromDateTime(now), request.EstimatedAgeYears!.Value),
            Sex = request.Sex!.Value,
            Unidentified = true,
            Comment = NormalizeComment(string.IsNullOrWhiteSpace(request.Note)
                ? $"Unidentified; estimated age {request.EstimatedAgeYears} years."
                : $"Unidentified; estimated age {request.EstimatedAgeYears} years. {request.Note.Trim()}")
        };
        await _patients.AddAsync(patient, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        _audit?.Record(
            AuditEventType.PatientAccess,
            nameof(Patient),
            patient.Id,
            newValue: new { patient.MedicalRecordNumber, patient.LastName, patient.FirstName, patient.DateOfBirth, patient.Sex, request.EstimatedAgeYears, Unidentified = true },
            reason: $"Unidentified patient registered ({patient.MedicalRecordNumber}, estimated age {request.EstimatedAgeYears}).");
        if (_audit is not null)
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }

        return OperationResult<Patient>.Ok(patient);
    }

    public async Task<OperationResult<Patient>> CreateAsync(CreatePatientRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var denied = await RejectUnauthorizedAsync(
            PatientAuthorizationRule.EvaluateCreate, ct);
        if (denied is not null)
        {
            return denied;
        }

        var mrn = request.MedicalRecordNumber?.Trim() ?? string.Empty;
        if (mrn.Length == 0)
        {
            return OperationResult<Patient>.Fail("Medical record number is required.");
        }

        var lastName = request.LastName?.Trim() ?? string.Empty;
        var firstName = request.FirstName?.Trim() ?? string.Empty;
        var middleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim();

        if (lastName.Length == 0)
        {
            return OperationResult<Patient>.Fail("Last name is required.");
        }

        if (firstName.Length == 0)
        {
            return OperationResult<Patient>.Fail("First name is required.");
        }

        if (lastName.Length > NameMaxLength || firstName.Length > NameMaxLength || (middleName?.Length ?? 0) > NameMaxLength)
        {
            return OperationResult<Patient>.Fail($"Name fields cannot exceed {NameMaxLength} characters.");
        }

        if (request.DateOfBirth == default)
        {
            return OperationResult<Patient>.Fail("Date of birth is required.");
        }

        var today = FacilityDay.Of(_clock.UtcNow, _facilityTimeZone);
        if (request.DateOfBirth > today)
        {
            return OperationResult<Patient>.Fail("Date of birth cannot be in the future.");
        }

        var duplicate = await _patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == mrn, ct);
        if (duplicate is not null)
        {
            return OperationResult<Patient>.Fail("A patient with this medical record number already exists.");
        }

        // Another chart for the same person splits the ABO/Rh and antibody history; every possible match must be
        // confirmed as a different person before a new chart is made.
        var possible = await FindPossibleDuplicatePatientsAsync(lastName, firstName, request.DateOfBirth, ct);
        var confirmed = new HashSet<string>(
            (request.ConfirmedDifferentFromMrns ?? []).Select(m => m.Trim()), StringComparer.OrdinalIgnoreCase);
        var unconfirmed = possible.Where(p => !confirmed.Contains(p.MedicalRecordNumber)).ToList();
        if (unconfirmed.Count > 0)
        {
            return OperationResult<Patient>.Fail(PossibleDuplicatePatientRule.Message(unconfirmed.Select(DescribeForMatch)));
        }

        var patient = new Patient
        {
            MedicalRecordNumber = mrn,
            LastName = lastName,
            FirstName = firstName,
            MiddleName = middleName,
            DateOfBirth = request.DateOfBirth,
            Sex = request.Sex,
            Comment = NormalizeComment(request.Comment)
        };
        await _patients.AddAsync(patient, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        _audit?.Record(
            AuditEventType.PatientAccess,
            nameof(Patient),
            patient.Id,
            newValue: new
            {
                patient.MedicalRecordNumber,
                patient.LastName,
                patient.FirstName,
                patient.MiddleName,
                patient.DateOfBirth,
                patient.Sex,
                ConfirmedDifferentFrom = possible.Count == 0 ? null : possible.Select(p => p.MedicalRecordNumber).ToList()
            },
            reason: possible.Count == 0
                ? "Patient created."
                : $"Patient created; confirmed a different person from possible duplicate(s) {string.Join(", ", possible.Select(p => p.MedicalRecordNumber))}.");
        if (_audit is not null)
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }

        return OperationResult<Patient>.Ok(patient);
    }

    public async Task<OperationResult<Patient>> UpdateAsync(long id, UpdatePatientRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var denied = await RejectUnauthorizedAsync(
            PatientAuthorizationRule.EvaluateWrite, ct);
        if (denied is not null)
        {
            return denied;
        }

        var patient = await _patients.GetByIdAsync(id, ct);
        if (patient is null)
        {
            return OperationResult<Patient>.Fail("Patient not found.");
        }

        if (patient.Status == PatientStatus.Merged)
        {
            return OperationResult<Patient>.Fail("A merged patient cannot be edited.");
        }

        if (request.Status == PatientStatus.Merged)
        {
            return OperationResult<Patient>.Fail("Patient merge is not supported from demographics edit.");
        }

        var lastName = request.LastName?.Trim() ?? string.Empty;
        var firstName = request.FirstName?.Trim() ?? string.Empty;
        var middleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim();

        if (lastName.Length == 0)
        {
            return OperationResult<Patient>.Fail("Last name is required.");
        }

        if (firstName.Length == 0)
        {
            return OperationResult<Patient>.Fail("First name is required.");
        }

        if (lastName.Length > NameMaxLength || firstName.Length > NameMaxLength || (middleName?.Length ?? 0) > NameMaxLength)
        {
            return OperationResult<Patient>.Fail($"Name fields cannot exceed {NameMaxLength} characters.");
        }

        if (request.DateOfBirth == default)
        {
            return OperationResult<Patient>.Fail("Date of birth is required.");
        }

        if (!string.IsNullOrWhiteSpace(request.Race) && !PatientDemographicCodes.IsRace(request.Race))
        {
            return OperationResult<Patient>.Fail($"'{request.Race.Trim()}' is not a race on the list.");
        }

        if (!string.IsNullOrWhiteSpace(request.Ethnicity) && !PatientDemographicCodes.IsEthnicity(request.Ethnicity))
        {
            return OperationResult<Patient>.Fail($"'{request.Ethnicity.Trim()}' is not an ethnicity on the list.");
        }

        var today = FacilityDay.Of(_clock.UtcNow, _facilityTimeZone);
        if (request.DateOfBirth > today)
        {
            return OperationResult<Patient>.Fail("Date of birth cannot be in the future.");
        }

        var nameChanged = PatientHistoricalAliasRule.NameChanged(
            patient.LastName, patient.FirstName, patient.MiddleName,
            lastName, firstName, middleName);
        var reasonRule = PatientHistoricalAliasRule.EvaluateNameChangeReason(
            nameChanged, request.NameChangeReason);
        if (reasonRule.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Patient>.Fail(reasonRule.Message);
        }

        var identityChanges = PatientIdentityChangeRule.Changes(
            patient.DateOfBirth, request.DateOfBirth, patient.Sex.ToString(), request.Sex.ToString());
        var identityReason = PatientIdentityChangeRule.EvaluateReason(identityChanges.Count > 0, request.NameChangeReason);
        if (identityReason.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Patient>.Fail(identityReason.Message);
        }

        // Pass 138: a recent pregnancy's date is entered, not assumed to be today; it cannot be in the future or before birth.
        if (patient.RecentPregnancyUtc != request.RecentPregnancyUtc
            && RecentPregnancyRule.Evaluate(request.RecentPregnancyUtc, request.DateOfBirth, _clock.UtcNow) is { Severity: RuleSeverity.HardStop } pregnancy)
        {
            return OperationResult<Patient>.Fail(pregnancy.Message);
        }

        var previous = new
        {
            patient.LastName,
            patient.FirstName,
            patient.MiddleName,
            patient.DateOfBirth,
            patient.Sex,
            patient.Status,
            patient.RecentPregnancyUtc,
            patient.Comment,
            patient.Race,
            patient.Ethnicity
        };

        var pregnancyChanged = patient.RecentPregnancyUtc != request.RecentPregnancyUtc;
        string? archivedName = null;
        if (nameChanged && _aliasWriter is not null)
        {
            archivedName = await _aliasWriter.ArchivePriorNameIfChangedAsync(
                patient.Id,
                patient.LastName, patient.FirstName, patient.MiddleName,
                lastName, firstName, middleName,
                ct);
        }

        patient.LastName = lastName;
        patient.FirstName = firstName;
        patient.MiddleName = middleName;
        patient.DateOfBirth = request.DateOfBirth;
        patient.Sex = request.Sex;
        patient.Status = request.Status;
        patient.RecentPregnancyUtc = request.RecentPregnancyUtc;
        patient.Comment = NormalizeComment(request.Comment);
        if (request.Race is not null)
        {
            patient.Race = string.IsNullOrWhiteSpace(request.Race) ? null : PatientDemographicCodes.NormalizeRace(request.Race);
        }

        if (request.Ethnicity is not null)
        {
            patient.Ethnicity = string.IsNullOrWhiteSpace(request.Ethnicity) ? null : PatientDemographicCodes.NormalizeEthnicity(request.Ethnicity);
        }

        _patients.Update(patient);
        _audit?.Record(
            AuditEventType.PatientAccess,
            nameof(Patient),
            patient.Id,
            oldValue: previous,
            newValue: new
            {
                patient.LastName,
                patient.FirstName,
                patient.MiddleName,
                patient.DateOfBirth,
                patient.Sex,
                patient.Status,
                patient.RecentPregnancyUtc,
                patient.Comment,
                patient.Race,
                patient.Ethnicity,
                ArchivedPriorName = archivedName,
                NameChangeReason = nameChanged || identityChanges.Count > 0 ? request.NameChangeReason?.Trim() : null
            },
            reason: nameChanged
                ? $"Patient name changed: {request.NameChangeReason!.Trim()}"
                : identityChanges.Count > 0
                    ? $"Patient {string.Join(" and ", identityChanges)}: {request.NameChangeReason!.Trim()}"
                    : "Patient demographics updated.");
        await _unitOfWork.SaveChangesAsync(ct);

        if (identityChanges.Count > 0 && _alerts is not null)
        {
            var now = _clock.UtcNow;
            var tubes = _specimenRows is null
                ? []
                : (await _specimenRows.ListAsync(s => s.PatientId == patient.Id
                        && (s.Status == SpecimenStatus.Accepted || s.Status == SpecimenStatus.Received || s.Status == SpecimenStatus.Collected)
                        && (s.ExpiresUtc == null || s.ExpiresUtc > now), ct))
                    .OrderBy(s => s.CollectedUtc).Select(s => s.AccessionNumber).ToList();
            await _alerts.RaiseAsync(PatientIdentityChangeRule.Alert(
                patient.Id, patient.MedicalRecordNumber, $"{patient.LastName}, {patient.FirstName}", identityChanges, tubes,
                $"{now:yyyyMMddHHmmss}", _currentUser?.UserName ?? "Someone", request.NameChangeReason), ct);
        }

        if (pregnancyChanged)
        {
            await _specimens.RecomputeValidityForPatientAsync(id, ct);
        }

        return OperationResult<Patient>.Ok(patient);
    }

    // Prior names and MRNs, and identifiers other systems use for the patient (Cycle 520).
    private static bool IsHistoricalAlias(PatientIdentifier identifier) =>
        identifier.IsActive
        && identifier.IdentifierType is IdentityTokenType.PriorFullName
            or IdentityTokenType.PriorMedicalRecordNumber
            or IdentityTokenType.Other
            or IdentityTokenType.AccountNumber;

    private async Task<OperationResult<Patient>?> RejectUnauthorizedAsync(
        Func<bool, RuleResult> evaluate, CancellationToken ct)
    {
        if (_permissions is null)
        {
            return null;
        }

        var userName = _currentUser?.UserName ?? string.Empty;
        var allowed = await _permissions.HasPermissionAsync(userName, PermissionCodes.PatientWrite, ct);
        var auth = evaluate(allowed);
        return auth.Severity == RuleSeverity.HardStop
            ? OperationResult<Patient>.Fail(auth.Message)
            : null;
    }

    private static string? NormalizeComment(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length > 2000 ? trimmed[..2000] : trimmed;
    }
}
