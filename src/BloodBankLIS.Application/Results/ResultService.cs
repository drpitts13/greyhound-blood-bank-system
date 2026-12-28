using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Immunohematology;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.PatientWorkspace;
using BloodBankLIS.Application.Rules;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.Rules.Config;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Application.Results;

/// <summary>
/// Test result entry, verification, invalidation, and the versioned correction
/// workflow. Verified results are immutable; corrections and invalidations create
/// a new version and supersede the prior row (see docs/safety-rules.md sections 6-7).
/// Instrument and interface values start PendingVerification. Verifying an ABO/Rh
/// result appends to the patient's blood-type history and runs a delta check.
/// Verifying a free-text/coded test marked <c>ContributesToAntibodyHistory</c>
/// (ABID) or a blood-attribute antibody result posts identified specificities
/// to <see cref="AntibodyHistory"/> unless an antibody-identification workup
/// is the identification of record
/// (<c>ABID-WORKUP-OPEN</c> / <c>ABID-WORKUP-AUTHORITATIVE</c>).
/// </summary>
public sealed class ResultService
{
    public const string AboRhTestCode = "ABORH";
    public const string CrossmatchTestCode = "XM";

    private readonly IRepository<TestResult> _results;
    private readonly IRepository<Specimen> _specimens;
    private readonly IRepository<PatientBloodTypeHistory> _bloodTypes;
    private readonly IRepository<Order>? _orders;
    private readonly IRepository<OrderLine>? _orderLines;
    private readonly IInventoryRepository? _inventory;
    private readonly CompatibilityService? _compatibility;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly IRepository<DowntimeEpisode>? _outages;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _audit;
    private readonly IRepository<TestDefinition>? _testDefinitions;
    private readonly IRepository<SubtestDefinition>? _subtestDefinitions;
    private readonly IRepository<PhaseDefinition>? _phaseDefinitions;
    private readonly IRepository<AntibodyHistory>? _antibodies;
    private readonly IRepository<AntigenProfile>? _antigenProfiles;
    private readonly IRepository<BloodAttributeDefinition>? _bloodAttributes;
    private readonly IRepository<UnitBloodAttribute>? _unitBloodAttributes;
    private readonly IRepository<SpecimenTypeDefinition>? _specimenTypes;
    private readonly IRepository<ExceptionDefinition>? _exceptionDefinitions;
    private readonly IRepository<Override>? _overrides;
    private readonly IPermissionEvaluator? _permissions;
    private readonly IRepository<ReflexRule>? _reflexRules;
    private readonly RuleEngineService? _ruleEngine;
    private readonly IRepository<Allocation>? _allocations;
    private readonly FacilityPolicyService? _policy;
    private readonly IRepository<Patient>? _patients;
    private readonly IRepository<AntibodyIdentificationWorkup>? _antibodyWorkups;
    private readonly IRepository<AntibodyIdentificationFinding>? _antibodyFindings;
    private readonly CrossmatchAttachmentService? _crossmatchAttachment;
    private readonly IRepository<OrderSpecimen>? _orderSpecimens;
    private readonly ReagentQcService? _reagentQc;
    private readonly IResultReleasePublisher? _releases;

    public ResultService(
        IRepository<TestResult> results,
        IRepository<Specimen> specimens,
        IRepository<PatientBloodTypeHistory> bloodTypes,
        IUnitOfWork unitOfWork,
        IClock clock,
        ICurrentUser currentUser,
        IAuditWriter audit,
        IRepository<TestDefinition>? testDefinitions = null,
        IRepository<SubtestDefinition>? subtestDefinitions = null,
        IRepository<Order>? orders = null,
        IRepository<OrderLine>? orderLines = null,
        IInventoryRepository? inventory = null,
        CompatibilityService? compatibility = null,
        IRepository<AntibodyHistory>? antibodies = null,
        IRepository<AntigenProfile>? antigenProfiles = null,
        IRepository<BloodAttributeDefinition>? bloodAttributes = null,
        IRepository<UnitBloodAttribute>? unitBloodAttributes = null,
        IRepository<SpecimenTypeDefinition>? specimenTypes = null,
        IRepository<ExceptionDefinition>? exceptionDefinitions = null,
        IRepository<Override>? overrides = null,
        IPermissionEvaluator? permissions = null,
        IRepository<ReflexRule>? reflexRules = null,
        RuleEngineService? ruleEngine = null,
        IRepository<Allocation>? allocations = null,
        FacilityPolicyService? policy = null,
        IRepository<PhaseDefinition>? phaseDefinitions = null,
        IRepository<Patient>? patients = null,
        IRepository<AntibodyIdentificationWorkup>? antibodyWorkups = null,
        IRepository<AntibodyIdentificationFinding>? antibodyFindings = null,
        CrossmatchAttachmentService? crossmatchAttachment = null,
        IRepository<OrderSpecimen>? orderSpecimens = null,
        ReagentQcService? reagentQc = null,
        IResultReleasePublisher? releases = null,
        EquipmentService? equipment = null,
        IRepository<DowntimeEpisode>? outages = null)
    {
        _outages = outages;
        _equipment = equipment;
        _ruleEngine = ruleEngine;
        _allocations = allocations;
        _policy = policy;
        _patients = patients;
        _results = results;
        _specimens = specimens;
        _bloodTypes = bloodTypes;
        _orders = orders;
        _orderLines = orderLines;
        _inventory = inventory;
        _compatibility = compatibility;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
        _audit = audit;
        _testDefinitions = testDefinitions;
        _subtestDefinitions = subtestDefinitions;
        _phaseDefinitions = phaseDefinitions;
        _antibodies = antibodies;
        _antigenProfiles = antigenProfiles;
        _bloodAttributes = bloodAttributes;
        _unitBloodAttributes = unitBloodAttributes;
        _specimenTypes = specimenTypes;
        _exceptionDefinitions = exceptionDefinitions;
        _overrides = overrides;
        _permissions = permissions;
        _reflexRules = reflexRules;
        _antibodyWorkups = antibodyWorkups;
        _antibodyFindings = antibodyFindings;
        _crossmatchAttachment = crossmatchAttachment;
        _reagentQc = reagentQc;
        _releases = releases;
        _orderSpecimens = orderSpecimens;
    }

    public Task<TestResult?> GetAsync(long id, CancellationToken ct = default) =>
        _results.GetByIdAsync(id, ct);

    public Task<IReadOnlyList<TestResult>> GetBySpecimenAsync(long specimenId, CancellationToken ct = default) =>
        _results.ListAsync(r => r.SpecimenId == specimenId, ct);

    /// <summary>
    /// A manual result records the reagent lots open for its test at entry (lot traceability). Instrument and interface
    /// results are tested with the instrument's own reagents and record none here.
    /// </summary>
    private async Task<LotUse> RecordReagentLotsAsync(TestResult result, CancellationToken ct)
    {
        if (result.Source != ResultSource.Manual)
        {
            return LotUse.None;
        }

        // Pass 75: the equipment used for the test is recorded with the lots, and named if it was out of service or due.
        var equipmentWarnings = _equipment is null ? [] : await _equipment.RecordInUseAsync(result, ct);
        if (_reagentQc is null)
        {
            return equipmentWarnings.Count == 0 ? LotUse.None : new LotUse([], equipmentWarnings);
        }

        var lots = await _reagentQc.RecordLotsInUseAsync(result, ct);
        return equipmentWarnings.Count == 0 ? lots : lots with { Warnings = lots.Warnings.Concat(equipmentWarnings).ToList() };
    }

    private readonly EquipmentService? _equipment;

    private async Task<RuleEvaluation?> ReagentResultGateAsync(CancellationToken ct)
    {
        if (_policy is null || _reagentQc is null)
        {
            return null;
        }

        var policyOn = await _policy.GetBlockResultsWhenReagentQcOpenAsync(ct);
        var workOpen = policyOn && await _reagentQc.HasOpenWorkAsync(ct);
        var gate = ReagentQcResultGate.Evaluate(policyOn, workOpen);
        return gate.Severity == RuleSeverity.HardStop ? new RuleEvaluation([gate]) : null;
    }

    public async Task<EvaluationResult<TestResult>> SaveTestResultAsync(SaveTestResultRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var reagentGate = await ReagentResultGateAsync(ct);
        if (reagentGate is not null)
        {
            return EvaluationResult<TestResult>.Blocked(reagentGate);
        }

        // OCD-058: a reaction workup order may be resulted on an expired (pre-transfusion) specimen.
        // OCD-095: the specimen type is checked after the other specimen checks, so a mismatch can be overridden.
        var gate = await ValidateSpecimenForEntryAsync(
            request.SpecimenId, request.TestCode, ct, allowExpired: await IsReactionWorkupOrderAsync(request.OrderId, ct),
            checkSpecimenType: false);
        string? expiredError = null;
        if (!gate.Succeeded && !string.IsNullOrWhiteSpace(request.CorrectionReason) && await CorrectAfterExpiryAllowedAsync(ct))
        {
            // Only a correction may go ahead on an expired specimen; decided below once the current result is known.
            var correctionGate = await ValidateSpecimenForEntryAsync(request.SpecimenId, request.TestCode, ct, allowExpired: true, checkSpecimenType: false);
            if (correctionGate.Succeeded)
            {
                expiredError = gate.Error;
                gate = correctionGate;
            }
        }

        // OCD-091: a result tested on paper while the specimen was acceptable, entered after it expired.
        string? expiredSpecimenReason = null;
        if (!gate.Succeeded && expiredError is null && request.TestedUtc is DateTime paperTested && request.Source == ResultSource.Manual)
        {
            var expiredGate = await ValidateSpecimenForEntryAsync(request.SpecimenId, request.TestCode, ct, allowExpired: true, checkSpecimenType: false);
            if (expiredGate.Succeeded)
            {
                var kind = await BackEntryKindAsync(request.TestCode, ct);
                var backEntry = ExpiredSpecimenBackEntryRule.Evaluate(
                    kind, paperTested, expiredGate.Value!.ExpiresUtc, await OutagesAsync(ct), request.ExpiredSpecimenReason,
                    _policy is null ? null : await _policy.GetPaperResultOnExpiredSpecimenAsync(kind, ct));
                if (backEntry.Severity == RuleSeverity.HardStop)
                {
                    return EvaluationResult<TestResult>.Blocked(new RuleEvaluation([backEntry]));
                }

                gate = expiredGate;
                expiredSpecimenReason = request.ExpiredSpecimenReason!.Trim();
            }
        }

        if (!gate.Succeeded)
        {
            return EvaluationResult<TestResult>.Fail(gate.Error!);
        }

        var specimen = gate.Value!;

        // OCD-095 (a facility setting, default on): a hand-entered result on a specimen type the test does not accept is
        // saved with a reason and who authorized it, kept as an override on the result. One already overridden for this
        // specimen and test (a correction) needs no new reason.
        RuleEvaluation? specimenTypeOverride = null;
        var typeMismatch = await SpecimenTypeMismatchAsync(specimen, request.TestCode, ct);
        if (typeMismatch.IsHardStopped && !await HasSpecimenTypeOverrideAsync(request.SpecimenId, request.TestCode, ct))
        {
            var overrideAllowed = request.Source == ResultSource.Manual
                && (_policy is null || await _policy.GetSpecimenTypeOverrideAsync(ct));
            specimenTypeOverride = SpecimenTypeCompatibilityRule.EvaluateOverride(
                typeMismatch, overrideAllowed, request.SpecimenTypeOverrideReason, request.SpecimenTypeAuthorizedBy);
            if (specimenTypeOverride.IsHardStopped)
            {
                return EvaluationResult<TestResult>.Blocked(specimenTypeOverride);
            }
        }

        var linkError = await OrderSpecimenLinkErrorAsync(request.OrderId, request.SpecimenId, ct);
        if (linkError is not null)
        {
            return EvaluationResult<TestResult>.Fail(linkError);
        }

        // Pass 85: a hand-entered result tested earlier (on paper during an outage) keeps when it was tested.
        if (request.TestedUtc is DateTime testedUtc && request.Source == ResultSource.Manual)
        {
            var tested = ResultTestedTimeRule.Evaluate(testedUtc, specimen.CollectedUtc, _clock.UtcNow);
            if (tested.Severity == RuleSeverity.HardStop)
            {
                return EvaluationResult<TestResult>.Blocked(new RuleEvaluation([tested]));
            }

            request = request with { SourceReference = ResultTestedTimeRule.SourceReference(testedUtc, expiredSpecimenReason) };
        }

        var normalizedCode = request.TestCode.Trim().ToUpperInvariant();

        if (_orderLines is not null)
        {
            var line = await _orderLines.GetByIdAsync(request.OrderLineId, ct);
            if (line is null || line.OrderId != request.OrderId || !string.Equals(line.TestCode, normalizedCode, StringComparison.OrdinalIgnoreCase))
            {
                return EvaluationResult<TestResult>.Fail("Order line does not match the requested test.");
            }
        }

        var build = await BuildValueFromRequestAsync(request, normalizedCode, specimen.PatientId, ct);
        if (!build.Succeeded)
        {
            return EvaluationResult<TestResult>.Fail(build.Error!);
        }

        var (value, units, interpretation) = build.Value!;
        var allWarnings = new List<RuleResult>();
        var source = ResultProvenanceRule.Resolve(
            request.Source, await UsedCatalogInterpretationAsync(normalizedCode, request, ct));

        var current = await GetCurrentResultAsync(request.OrderId, normalizedCode, request.SpecimenId, ct);
        OperationResult<TestResult> saveResult;

        if (expiredError is not null && current?.Status is not (ResultStatus.Verified or ResultStatus.Corrected))
        {
            return EvaluationResult<TestResult>.Fail(expiredError);
        }

        if (current is null)
        {
            saveResult = await EnterInternalAsync(
                request.SpecimenId, request.OrderId, normalizedCode, value, units, interpretation, ct,
                skipSpecimenCheck: true, source: source, sourceReference: request.SourceReference);
        }
        else if (current.Status == ResultStatus.Verified)
        {
            if (string.IsNullOrWhiteSpace(request.CorrectionReason))
            {
                return EvaluationResult<TestResult>.Fail("A correction reason is required when changing a completed result.");
            }

            saveResult = await CorrectResultAsync(current.Id, value, request.CorrectionReason.Trim(), ct);
            if (saveResult.Succeeded && saveResult.Value is not null)
            {
                saveResult.Value.Units = units;
                saveResult.Value.Interpretation = interpretation;
                _results.Update(saveResult.Value);
                await _unitOfWork.SaveChangesAsync(ct);
            }
        }
        else if (ResultLifecycleRule.CanUpdateInPlace(current.Status))
        {
            saveResult = await UpdateResultInPlaceAsync(current, value, units, interpretation, ct, source, request.SourceReference);
        }
        else if (current.Status == ResultStatus.Invalidated)
        {
            saveResult = await EnterReplacementAfterInvalidateAsync(
                current, value, units, interpretation, source, request.SourceReference, ct);
        }
        else
        {
            saveResult = await EnterInternalAsync(
                request.SpecimenId, request.OrderId, normalizedCode, value, units, interpretation, ct,
                skipSpecimenCheck: true, source: source, sourceReference: request.SourceReference);
        }

        if (!saveResult.Succeeded || saveResult.Value is null)
        {
            return EvaluationResult<TestResult>.Fail(saveResult.Error ?? "Save failed.");
        }

        if (saveResult.Warnings is { Count: > 0 })
        {
            allWarnings.AddRange(saveResult.Warnings);
        }

        if (specimenTypeOverride is not null)
        {
            if (_overrides is not null)
            {
                await _overrides.AddAsync(new Override
                {
                    Action = OverrideAction.WarningOverride,
                    ContextType = nameof(TestResult),
                    ContextId = saveResult.Value.Id,
                    RuleCode = specimenTypeOverride.Warnings.First().Code,
                    Reason = request.SpecimenTypeOverrideReason!.Trim(),
                    AuthorizedBy = request.SpecimenTypeAuthorizedBy!.Trim(),
                    SignatureId = request.SignatureId,
                    OverriddenUtc = _clock.UtcNow
                }, ct);
                await _unitOfWork.SaveChangesAsync(ct);
            }

            allWarnings.AddRange(specimenTypeOverride.Warnings);
        }

        if (request.TestedUtc is DateTime keptTested && request.Source == ResultSource.Manual && saveResult.Value is { } savedResult)
        {
            savedResult.TestedUtc = keptTested;
            _results.Update(savedResult);
            await _unitOfWork.SaveChangesAsync(ct);
        }

        var savedValueType = await ResolveResultValueTypeAsync(normalizedCode, ct);
        allWarnings.AddRange(await ApplyResultShapeAsync(saveResult.Value, savedValueType, ct));
        if (TestDefinitionValidator.IsCrossmatchResultType(savedValueType)
            || string.Equals(normalizedCode, CrossmatchTestCode, StringComparison.OrdinalIgnoreCase))
        {
            var xm = await RecordCrossmatchForResultAsync(request, specimen, saveResult.Value, ct);
            if (!xm.Succeeded)
            {
                return EvaluationResult<TestResult>.Fail(xm.Error!);
            }

            if (xm.Warnings is { Count: > 0 })
            {
                allWarnings.AddRange(xm.Warnings);
            }
        }

        await SyncOrderLineStatusAsync(request.OrderLineId, saveResult.Value, ct);

        // ABO/Rh must not establish current type from the same click that entered it.
        if (request.MarkComplete && !IsAboRhCode(normalizedCode))
        {
            var verifyRequest = new VerifyResultRequest(
                request.OverrideReason,
                request.AuthorizedBy,
                request.HistoryResolution,
                request.SignatureId);
            var verified = await VerifyResultAsync(saveResult.Value.Id, verifyRequest, ct);
            if (!verified.Succeeded)
            {
                return verified;
            }

            if (verified.Evaluation?.Warnings is { Count: > 0 })
            {
                allWarnings.AddRange(verified.Evaluation.Warnings);
            }

            await SyncOrderLineStatusAsync(request.OrderLineId, verified.Value!, ct);
            return EvaluationResult<TestResult>.Ok(verified.Value!, new RuleEvaluation(allWarnings));
        }

        return EvaluationResult<TestResult>.Ok(saveResult.Value, new RuleEvaluation(allWarnings));
    }

    public async Task<TestResult?> GetCurrentResultAsync(long orderId, string testCode, long specimenId, CancellationToken ct = default)
    {
        var normalized = testCode.ToUpperInvariant();
        var candidates = await _results.ListAsync(
            r => r.OrderId == orderId && r.SpecimenId == specimenId && r.TestCode == normalized && r.SupersededByResultId == null,
            ct);
        var active = candidates
            .Where(r => r.Status != ResultStatus.Invalidated)
            .OrderByDescending(r => r.Version)
            .FirstOrDefault();
        return active ?? candidates.OrderByDescending(r => r.Version).FirstOrDefault();
    }

    public Task<OperationResult<TestResult>> EnterResultAsync(EnterResultRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return EnterInternalAsync(
            request.SpecimenId, request.OrderId, request.TestCode, request.Value, request.Units, request.Interpretation, ct,
            source: request.Source, sourceReference: request.SourceReference);
    }

    /// <summary>
    /// Posts an instrument/interface observation. Never verifies. Verified rows are
    /// not overwritten; the sender must use the correction workflow.
    /// </summary>
    public Task<OperationResult<TestResult>> EnterFromInterfaceAsync(
        long specimenId,
        long orderId,
        string testCode,
        string value,
        string? units,
        string? interpretation,
        string? sourceReference,
        CancellationToken ct = default) =>
        EnterFromExternalAsync(
            specimenId, orderId, testCode, value, units, interpretation, sourceReference,
            ResultSource.Interface, ct);

    public Task<OperationResult<TestResult>> EnterFromInstrumentAsync(
        long specimenId,
        long orderId,
        string testCode,
        string value,
        string? units,
        string? interpretation,
        string? sourceReference,
        CancellationToken ct = default) =>
        EnterFromExternalAsync(
            specimenId, orderId, testCode, value, units, interpretation, sourceReference,
            ResultSource.Instrument, ct);

    private async Task<OperationResult<TestResult>> EnterFromExternalAsync(
        long specimenId,
        long orderId,
        string testCode,
        string value,
        string? units,
        string? interpretation,
        string? sourceReference,
        ResultSource source,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(testCode))
        {
            return OperationResult<TestResult>.Fail("Interface result test code is required.");
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            return OperationResult<TestResult>.Fail("Interface result value is required.");
        }

        // Same specimen gate as manual entry, before every branch: a re-sent or replacement
        // result must not post to an expired, rejected, or merged-away specimen either.
        var gate = await ValidateSpecimenForEntryAsync(specimenId, testCode, ct);
        if (!gate.Succeeded)
        {
            return OperationResult<TestResult>.Fail(gate.Error!);
        }

        var normalized = testCode.Trim().ToUpperInvariant();
        var current = await GetCurrentResultAsync(orderId, normalized, specimenId, ct);
        OperationResult<TestResult> saved;

        if (current is null)
        {
            saved = await EnterInternalAsync(
                specimenId, orderId, normalized, value.Trim(), units, interpretation, ct,
                skipSpecimenCheck: true, source: source, sourceReference: sourceReference, skipEnterAuthorization: true);
        }
        else if (current.Status == ResultStatus.Verified)
        {
            return OperationResult<TestResult>.Fail(
                "A verified result cannot be overwritten by an interface. Use the correction workflow.");
        }
        else if (ResultLifecycleRule.CanUpdateInPlace(current.Status))
        {
            saved = await UpdateResultInPlaceAsync(
                current, value.Trim(), units, interpretation, ct, source, sourceReference,
                skipEnterAuthorization: true);
        }
        else if (current.Status == ResultStatus.Invalidated)
        {
            saved = await EnterReplacementAfterInvalidateAsync(
                current, value.Trim(), units, interpretation, source, sourceReference, ct,
                skipEnterAuthorization: true);
        }
        else
        {
            saved = await EnterInternalAsync(
                specimenId, orderId, normalized, value.Trim(), units, interpretation, ct,
                skipSpecimenCheck: true, source: source, sourceReference: sourceReference, skipEnterAuthorization: true);
        }

        if (!saved.Succeeded || saved.Value is null)
        {
            return saved;
        }

        _audit.Record(
            AuditEventType.Interface,
            nameof(TestResult),
            saved.Value.Id,
            oldValue: current is null ? null : new { current.Status, current.Value, current.Source },
            newValue: new { saved.Value.Status, saved.Value.Value, saved.Value.Source, saved.Value.SourceReference },
            reason: source == ResultSource.Instrument
                ? "Inbound instrument result posted; pending verification."
                : "Inbound interface result posted; pending verification.");

        if (_orderLines is not null)
        {
            var line = await _orderLines.FirstOrDefaultAsync(
                l => l.OrderId == orderId && l.TestCode == normalized && l.IsActive, ct);
            if (line is not null)
            {
                await SyncOrderLineStatusAsync(line.Id, saved.Value, ct);
            }
        }

        await _unitOfWork.SaveChangesAsync(ct);
        return saved;
    }

    public async Task<OperationResult<TestResult>> EnterAboRhAsync(EnterAboRhRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var reagentGate = await ReagentResultGateAsync(ct);
        if (reagentGate is not null)
        {
            return OperationResult<TestResult>.Fail(string.Join("; ", reagentGate.HardStops.Select(stop => stop.Message)));
        }

        string value;
        IReadOnlyList<RuleResult> panelWarnings = Array.Empty<RuleResult>();

        if (request.Subtests is { Count: > 0 })
        {
            var panel = new AboRhPanelResult(request.Abo, request.RhD, request.Subtests);
            var configured = await GetPanelSubtestsForCodeAsync(AboRhTestCode, ct);
            var evaluation = AboRhPanelValidator.Validate(panel, configured);
            if (evaluation.IsHardStopped)
            {
                return OperationResult<TestResult>.Fail(
                    string.Join("; ", evaluation.HardStops.Select(h => h.Message)));
            }

            var logicEval = await ValidateInterpretationLogicAsync(AboRhTestCode, InterpretationLogicDefinitions.BuildAboRhKey(request.Abo, request.RhD), request.Subtests, ct);
            if (logicEval.IsHardStopped)
            {
                return OperationResult<TestResult>.Fail(
                    string.Join("; ", logicEval.HardStops.Select(h => h.Message)));
            }

            panelWarnings = evaluation.Warnings.Concat(logicEval.Warnings).ToList();
            value = AboRhResultValue.FormatPanel(panel);
        }
        else
        {
            value = AboRhResultValue.Format(request.Abo, request.RhD);
        }

        var source = ResultProvenanceRule.Resolve(
            request.Source, catalogLogicApplied: request.Subtests is { Count: > 0 });
        var result = await EnterInternalAsync(
            request.SpecimenId, request.OrderId, AboRhTestCode, value, null, null, ct,
            source: source, sourceReference: request.SourceReference);
        if (!result.Succeeded)
        {
            return result;
        }

        if (panelWarnings.Count == 0)
        {
            return result;
        }

        var merged = result.Warnings?.Concat(panelWarnings).ToList() ?? panelWarnings.ToList();
        return OperationResult<TestResult>.Ok(result.Value, merged);
    }

    private async Task<OperationResult<TestResult>> EnterInternalAsync(
        long specimenId, long? orderId, string testCode, string value, string? units, string? interpretation, CancellationToken ct,
        bool skipSpecimenCheck = false,
        ResultSource source = ResultSource.Manual,
        string? sourceReference = null,
        bool skipEnterAuthorization = false)
    {
        if (!skipEnterAuthorization)
        {
            var denied = await RejectUnauthorizedEnterAsync(ct);
            if (denied is not null)
            {
                return denied;
            }
        }

        if (string.IsNullOrWhiteSpace(testCode))
        {
            return OperationResult<TestResult>.Fail("Test code is required.");
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            return OperationResult<TestResult>.Fail("Result value is required.");
        }

        if (!skipSpecimenCheck)
        {
            var gate = await ValidateSpecimenForEntryAsync(specimenId, testCode, ct);
            if (!gate.Succeeded)
            {
                return OperationResult<TestResult>.Fail(gate.Error!);
            }
        }

        var specimen = await _specimens.GetByIdAsync(specimenId, ct);
        if (specimen is null)
        {
            return OperationResult<TestResult>.Fail("Specimen not found.");
        }

        if (orderId is long linkedOrderId)
        {
            var linkError = await OrderSpecimenLinkErrorAsync(linkedOrderId, specimenId, ct);
            if (linkError is not null)
            {
                return OperationResult<TestResult>.Fail(linkError);
            }

            var holdError = await OrderHoldErrorAsync(linkedOrderId, ct);
            if (holdError is not null)
            {
                return OperationResult<TestResult>.Fail(holdError);
            }
        }

        var normalizedCode = testCode.ToUpperInvariant();
        if (orderId is long existingOrderId)
        {
            var existing = await GetCurrentResultAsync(existingOrderId, normalizedCode, specimenId, ct);
            if (existing?.Status == ResultStatus.Invalidated)
            {
                return await EnterReplacementAfterInvalidateAsync(
                    existing, value, units, interpretation, source, sourceReference, ct);
            }
        }

        var warnings = await ValidateAgainstCatalogAsync(normalizedCode, value, ct);

        var result = new TestResult
        {
            SpecimenId = specimen.Id,
            PatientId = specimen.PatientId,
            OrderId = orderId,
            TestCode = normalizedCode,
            Version = 1,
            Value = value,
            Units = units,
            Interpretation = interpretation,
            Status = ResultLifecycleRule.InitialStatus(source),
            Source = source,
            SourceReference = string.IsNullOrWhiteSpace(sourceReference) ? null : sourceReference.Trim(),
            EnteredBy = _currentUser.UserName,
            EnteredUtc = _clock.UtcNow
        };

        await _results.AddAsync(result, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        var lotUse = await RecordReagentLotsAsync(result, ct);
        if (lotUse.Warnings.Count > 0)
        {
            warnings = warnings.Concat(lotUse.Warnings).ToList();
        }

        _audit.Record(
            AuditEventType.Result,
            nameof(TestResult),
            result.Id,
            newValue: new
            {
                result.TestCode, result.Value, result.Status, result.Source, result.SourceReference,
                ReagentLots = lotUse.Recorded.Select(r => $"{r.ReagentCode} {r.LotNumber}").ToList()
            },
            reason: $"Result entered from {source}.");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<TestResult>.Ok(result, warnings);
    }

    /// <summary>
    /// Consumes the admin <see cref="TestDefinition"/> catalog when present: warns (never
    /// hard-blocks) if the code has no active definition or the value is outside the
    /// configured allowed set. Falls back to permissive behavior when no catalog is wired
    /// or seeded, so existing workflows keep running.
    /// </summary>
    private async Task<IReadOnlyList<RuleResult>> ValidateAgainstCatalogAsync(string code, string value, CancellationToken ct)
    {
        if (_testDefinitions is null)
        {
            return Array.Empty<RuleResult>();
        }

        var def = await _testDefinitions.FirstOrDefaultAsync(d => d.IsActive && d.Code == code, ct);
        if (def is null)
        {
            var catalogPopulated = await _testDefinitions.AnyAsync(d => d.IsActive, ct);
            return catalogPopulated
                ? new[] { RuleResult.Warning("RESULT.TESTCODE.UNKNOWN", $"No active test definition exists for code '{code}'.") }
                : Array.Empty<RuleResult>();
        }

        if (def.ResultValueType == ResultValueType.Coded && !string.IsNullOrWhiteSpace(def.AllowedResultValues))
        {
            var allowed = def.AllowedResultValues
                .Split(new[] { '\n', '\r', ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (allowed.Length > 0 && !allowed.Any(a => string.Equals(a, value, StringComparison.OrdinalIgnoreCase)))
            {
                return new[] { RuleResult.Warning("RESULT.VALUE.NOTALLOWED", $"Value '{value}' is not in the allowed set for '{code}'.") };
            }
        }

        return Array.Empty<RuleResult>();
    }

    public async Task<IReadOnlyList<PanelSubtestDefinition>> GetPanelSubtestsForCodeAsync(string testCode, CancellationToken ct = default)
    {
        if (_testDefinitions is null)
        {
            return PanelSubtestDefinitions.DefaultAboRh();
        }

        var def = await _testDefinitions.FirstOrDefaultAsync(d => d.IsActive && d.Code == testCode, ct);
        if (def is null)
        {
            return string.Equals(testCode, AboRhTestCode, StringComparison.OrdinalIgnoreCase)
                ? PanelSubtestDefinitions.DefaultAboRh()
                : Array.Empty<PanelSubtestDefinition>();
        }

        var assignments = PanelSubtestAssignments.Parse(def.PanelSubtestsJson);
        if (assignments.Count == 0 && def.ResultValueType == ResultValueType.AboRh)
        {
            assignments = PanelSubtestDefinitions.DefaultAboRh()
                .Select(s => new PanelSubtestAssignment(s.Code, s.Required, s.SortOrder))
                .ToList();
        }

        return assignments
            .Select(a => new PanelSubtestDefinition(a.SubtestCode, a.SubtestCode, a.Required, a.SortOrder))
            .ToList();
    }

    private async Task<RuleEvaluation> ValidateInterpretationLogicAsync(
        string testCode,
        string interpretationKey,
        IReadOnlyDictionary<string, string> subtests,
        CancellationToken ct)
    {
        if (_testDefinitions is null || _subtestDefinitions is null)
        {
            return new RuleEvaluation(Array.Empty<RuleResult>());
        }

        var def = await _testDefinitions.FirstOrDefaultAsync(d => d.IsActive && d.Code == testCode, ct);
        if (def is null || string.IsNullOrWhiteSpace(def.InterpretationLogicJson))
        {
            return new RuleEvaluation(Array.Empty<RuleResult>());
        }

        var logicRows = InterpretationLogicDefinitions.Parse(def.InterpretationLogicJson);
        var catalog = await LoadActiveSubtestCatalogAsync(ct);
        var phases = await LoadActivePhasesAsync(ct);

        return InterpretationLogicValidator.Validate(logicRows, catalog, interpretationKey, subtests, phases);
    }

    private async Task<Dictionary<string, SubtestDefinition>> LoadActiveSubtestCatalogAsync(CancellationToken ct)
    {
        if (_subtestDefinitions is null)
        {
            return new Dictionary<string, SubtestDefinition>(StringComparer.OrdinalIgnoreCase);
        }

        var items = await _subtestDefinitions.ListAsync(s => s.IsActive && !s.IsDraft, ct);
        return items
            .GroupBy(s => s.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.Version).First(), StringComparer.OrdinalIgnoreCase);
    }

    private async Task<Dictionary<string, PhaseDefinition>> LoadActivePhasesAsync(CancellationToken ct)
    {
        if (_phaseDefinitions is null)
        {
            return new Dictionary<string, PhaseDefinition>(StringComparer.OrdinalIgnoreCase);
        }

        var items = await _phaseDefinitions.ListAsync(p => p.IsActive && !p.IsDraft, ct);
        return items
            .GroupBy(p => p.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.Version).First(), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies an entered/corrected result. For ABO/Rh, a historical discrepancy is a
    /// blocking Warning until an authorized override supplies Retain or Replace.
    /// </summary>
    public async Task<EvaluationResult<TestResult>> VerifyResultAsync(
        long resultId,
        VerifyResultRequest? request = null,
        CancellationToken ct = default)
    {
        request ??= new VerifyResultRequest();

        var result = await _results.GetByIdAsync(resultId, ct);
        if (result is null)
        {
            return EvaluationResult<TestResult>.Fail("Result not found.");
        }

        var denied = await RejectUnauthorizedVerifyAsync(ct);
        if (denied is not null)
        {
            return denied;
        }

        var specimenGate = await ValidateSpecimenForEntryAsync(
            result.SpecimenId,
            result.TestCode,
            ct,
            allowExpired: (result.Status == ResultStatus.Corrected && await CorrectAfterExpiryAllowedAsync(ct))
                || await IsReactionWorkupOrderAsync(result.OrderId, ct),
            checkSpecimenType: false);
        if (!specimenGate.Succeeded && result.TestedUtc is DateTime verifyTested)
        {
            // OCD-091: a result entered on paper's word on a since-expired specimen is verified on the same terms.
            var expiredGate = await ValidateSpecimenForEntryAsync(result.SpecimenId, result.TestCode, ct, allowExpired: true, checkSpecimenType: false);
            if (expiredGate.Succeeded
                && ExpiredSpecimenBackEntryRule.EvaluateTime(
                    await BackEntryKindAsync(result.TestCode, ct), verifyTested, expiredGate.Value!.ExpiresUtc, await OutagesAsync(ct),
                    _policy is null ? null : await _policy.GetPaperResultOnExpiredSpecimenAsync(await BackEntryKindAsync(result.TestCode, ct), ct)).Severity != RuleSeverity.HardStop)
            {
                specimenGate = expiredGate;
            }
        }

        if (!specimenGate.Succeeded && (_policy is null || await _policy.GetVerifyAfterSpecimenExpiryAsync(ct)))
        {
            // OCD-093 (a facility setting, default on): a result entered while the specimen was in date is verified after it expires.
            var expiredGate = await ValidateSpecimenForEntryAsync(result.SpecimenId, result.TestCode, ct, allowExpired: true, checkSpecimenType: false);
            if (expiredGate.Succeeded
                && ExpiredSpecimenVerificationRule.EnteredWhileInDate(
                    result.EnteredUtc ?? (result.CreatedUtc == default ? null : result.CreatedUtc), result.TestedUtc, expiredGate.Value!.ExpiresUtc))
            {
                specimenGate = expiredGate;
            }
        }

        if (!specimenGate.Succeeded)
        {
            return EvaluationResult<TestResult>.Fail(specimenGate.Error!);
        }

        // OCD-095: a result on a specimen type the test does not accept is verified only when it was saved with an override.
        var verifyTypeMismatch = await SpecimenTypeMismatchAsync(specimenGate.Value!, result.TestCode, ct);
        if (verifyTypeMismatch.IsHardStopped && !await HasSpecimenTypeOverrideAsync(result.SpecimenId, result.TestCode, ct))
        {
            return EvaluationResult<TestResult>.Fail(verifyTypeMismatch.HardStops.First().Message);
        }

        if (result.OrderId is long resultOrderId)
        {
            var holdError = await OrderHoldErrorAsync(resultOrderId, ct);
            if (holdError is not null)
            {
                return EvaluationResult<TestResult>.Fail(holdError);
            }
        }

        var blockSelfVerify = await ResolveBlockSelfVerifyAsync(result, ct);
        var selfVerify = SelfVerifyRule.Evaluate(result.EnteredBy ?? string.Empty, _currentUser.UserName, blockSelfVerify);
        if (selfVerify.Severity == RuleSeverity.HardStop)
        {
            return EvaluationResult<TestResult>.Blocked(new RuleEvaluation([selfVerify]));
        }

        if (!ResultLifecycleRule.CanVerify(result.Status))
        {
            return EvaluationResult<TestResult>.Fail($"A result with status {result.Status} cannot be verified.");
        }

        var previousStatus = result.Status;
        var now = _clock.UtcNow;
        var warnings = new List<RuleResult>();
        Override? authorizedOverride = null;
        AboRhHistoryResolution? historyResolution = null;

        // Pass 122: any ABO/Rh test set to contribute to the type history (the neonatal type and screen) records the type
        // on verification, as ABORH does; before, only ABORH did, so a newborn typed by TSNEO had no type on the chart.
        if ((result.TestCode == AboRhTestCode || await IsAboRhHistoryTestAsync(result.TestCode, ct))
            && AboRhResultValue.TryParse(result.Value, out var aboRh))
        {
            var current = await _bloodTypes.FirstOrDefaultAsync(h => h.PatientId == result.PatientId && h.IsCurrent, ct);
            var delta = AboRhDeltaRule.Evaluate(current?.BloodType, aboRh);

            if (delta.Severity == RuleSeverity.Warning)
            {
                var evaluation = new RuleEvaluation([delta]);
                var overrideAttempt = IsDeltaOverrideAttempt(request);

                if (!overrideAttempt)
                {
                    return EvaluationResult<TestResult>.Blocked(evaluation);
                }

                if (string.IsNullOrWhiteSpace(request.OverrideReason) || string.IsNullOrWhiteSpace(request.AuthorizedBy))
                {
                    return EvaluationResult<TestResult>.Blocked(OverrideFieldsRule.WithMissing(evaluation, request.OverrideReason, request.AuthorizedBy));
                }

                if (request.HistoryResolution is null)
                {
                    return EvaluationResult<TestResult>.Blocked(evaluation);
                }

                ExceptionDefinition? definition = null;
                if (_exceptionDefinitions is not null)
                {
                    definition = await _exceptionDefinitions.FirstOrDefaultAsync(
                        e => e.RuleCode == AboRhDeltaRule.DeltaCode && e.IsActive, ct);
                }

                var userLevel = _permissions is null
                    ? 0
                    : await _permissions.GetMaxSecurityLevelAsync(_currentUser.UserName, ct);
                var access = ExceptionOverridePolicy.EvaluateAccess(userLevel, definition, AboRhDeltaRule.DeltaCode);
                if (access.Severity == RuleSeverity.HardStop)
                {
                    return EvaluationResult<TestResult>.Blocked(new RuleEvaluation([access, delta]));
                }

                historyResolution = request.HistoryResolution;
                authorizedOverride = new Override
                {
                    Action = OverrideAction.WarningOverride,
                    ContextType = nameof(TestResult),
                    ContextId = result.Id,
                    RuleCode = AboRhDeltaRule.DeltaCode,
                    Reason = request.OverrideReason.Trim(),
                    AuthorizedBy = request.AuthorizedBy.Trim(),
                    SignatureId = request.SignatureId,
                    OverriddenUtc = now,
                    Resolution = historyResolution.Value.ToString()
                };

                if (_overrides is not null)
                {
                    await _overrides.AddAsync(authorizedOverride, ct);
                }

                warnings.Add(delta);
            }

            result.Status = ResultStatus.Verified;
            result.VerifiedBy = _currentUser.UserName;
            result.VerifiedUtc = now;

            if (historyResolution == AboRhHistoryResolution.Retain)
            {
                // Verified panel value stays on TestResult; historical IsCurrent unchanged.
            }
            else
            {
                // Replace (or first type / matching type): append and flip current.
                var typeChanged = current is null || current.Abo != aboRh.Abo || current.RhD != aboRh.Rh;
                await AppendBloodTypeFromResultAsync(result, aboRh, ct, flipCurrent: true);
                if (typeChanged)
                {
                    var bloodTypeOpen = AntibodyIdentificationHistoryPostRule.EvaluateBloodTypeOpenWorkup(
                        await HasOpenAntibodyWorkupAsync(result.PatientId, ct));
                    if (bloodTypeOpen.Severity == RuleSeverity.Warning && _antibodyWorkups is not null)
                    {
                        await AntibodyIdentificationJudgmentWithdrawal.WithdrawAfterPatientTypeChangeAsync(
                            _antibodyWorkups,
                            _antibodyFindings,
                            _audit,
                            _unitOfWork,
                            result.PatientId,
                            "Patient ABO/Rh changed while an antibody-identification workup was open. Interpretation and supervisor review must be repeated. This does not identify antibodies.",
                            ct);
                        warnings.Add(bloodTypeOpen);
                    }
                    else
                    {
                        var bloodTypeDone = AntibodyIdentificationHistoryPostRule.EvaluateBloodTypeCompletedWorkup(
                            await HasCompletedAntibodyWorkupInScopeAsync(result, ct));
                        if (bloodTypeDone.Severity == RuleSeverity.Warning)
                        {
                            warnings.Add(bloodTypeDone);
                        }
                    }
                }
            }
        }
        else
        {
            var workupGate = await EvaluateAntibodyWorkupHistoryGateAsync(result, ct);
            if (workupGate.Block is { } block)
            {
                return EvaluationResult<TestResult>.Blocked(new RuleEvaluation([block]));
            }

            var antigenLock = await EvaluateResultSourcedAntigenLockAsync(result, ct);
            if (antigenLock is { } locked)
            {
                return EvaluationResult<TestResult>.Blocked(new RuleEvaluation([locked]));
            }

            result.Status = ResultStatus.Verified;
            result.VerifiedBy = _currentUser.UserName;
            result.VerifiedUtc = now;
            var antigenChanged = await ApplyBloodAttributeResultAsync(result, ct, workupGate.SkipPost);
            if (antigenChanged)
            {
                var antigenOpen = AntibodyIdentificationHistoryPostRule.EvaluateAntigenOpenWorkup(
                    await HasOpenAntibodyWorkupAsync(result.PatientId, ct));
                if (antigenOpen.Severity == RuleSeverity.Warning && _antibodyWorkups is not null)
                {
                    await AntibodyIdentificationJudgmentWithdrawal.WithdrawAfterPatientTypeChangeAsync(
                        _antibodyWorkups,
                        _antibodyFindings,
                        _audit,
                        _unitOfWork,
                        result.PatientId,
                        "Patient antigen type changed while an antibody-identification workup was open. Interpretation and supervisor review must be repeated. This does not identify antibodies.",
                        ct);
                    warnings.Add(antigenOpen);
                }
                else
                {
                    var antigenDone = AntibodyIdentificationHistoryPostRule.EvaluateAntigenCompletedWorkup(
                        await HasCompletedAntibodyWorkupInScopeAsync(result, ct),
                        await PostedIdentifiedConflictsWithVerifiedAntigensAsync(result, ct));
                    if (antigenDone.Severity == RuleSeverity.Warning)
                    {
                        warnings.Add(antigenDone);
                    }
                }
            }

            warnings.AddRange(workupGate.Warnings);
            warnings.AddRange(await ApplyAntibodyIdentificationResultAsync(result, workupGate.SkipPost, ct));
        }

        if (authorizedOverride is not null)
        {
            _audit.Record(
                AuditEventType.Override,
                nameof(TestResult),
                result.Id,
                newValue: new
                {
                    authorizedOverride.RuleCode,
                    authorizedOverride.Action,
                    authorizedOverride.Resolution,
                    authorizedOverride.AuthorizedBy
                },
                reason: authorizedOverride.Reason);
        }

        await ApplyReflexRulesAsync(result, ct);

        if (_ruleEngine is not null)
        {
            var ruleOutcome = await _ruleEngine.ApplyTestRulesAsync(result, ct);
            warnings.AddRange(ruleOutcome.Warnings);
        }

        if (_crossmatchAttachment is not null && await IsAntibodyScreenResultAsync(result, ct))
        {
            await _unitOfWork.SaveChangesAsync(ct);
            await _crossmatchAttachment.AfterAntibodyScreenVerifiedAsync(result.PatientId, ct);
        }

        _audit.Record(
            AuditEventType.Verify,
            nameof(TestResult),
            result.Id,
            oldValue: new { PreviousStatus = previousStatus, result.Value, result.Source },
            newValue: new { result.Status, result.VerifiedBy, result.VerifiedUtc, result.Source },
            reason: "Result verified.");

        await _unitOfWork.SaveChangesAsync(ct);
        await SyncVerifiedLineAsync(result, ct);

        // A verified correction replaces a value the EHR may already show (OCD-049); a first final goes too when the
        // facility sends verified results automatically (OCD-086).
        if (await TellEhrOfChangeAsync(result, ct) is RuleResult notSent)
        {
            warnings.Add(notSent);
        }

        return EvaluationResult<TestResult>.Ok(result, warnings.Count > 0 ? new RuleEvaluation(warnings) : null);
    }

    /// <summary>Keeps the order in step when a result is verified on its own, not as part of saving it.</summary>
    private async Task SyncVerifiedLineAsync(TestResult result, CancellationToken ct)
    {
        if (_orderLines is null || result.OrderId is not long orderId)
        {
            return;
        }

        var line = (await _orderLines.ListAsync(l => l.OrderId == orderId && l.IsActive && l.LineCategory == OrderCategory.Test, ct))
            .FirstOrDefault(l => string.Equals(l.TestCode, result.TestCode, StringComparison.OrdinalIgnoreCase));
        if (line is not null)
        {
            await SyncOrderLineStatusAsync(line.Id, result, ct);
        }
    }

    /// <summary>
    /// Queues the EHR update for a verified correction or an invalidated verified result. A failure never undoes the
    /// clinical change already saved; it comes back as a warning to send the result by hand.
    /// </summary>
    private async Task<RuleResult?> TellEhrOfChangeAsync(TestResult result, CancellationToken ct)
    {
        var sendFinal = _policy is not null && await _policy.GetSendFinalResultsAutomaticallyAsync(ct);
        if (_releases is null
            || !ResultReleaseRule.SentAutomatically(ResultReleaseRule.ObxStatus(result.Status, result.Version, result.VerifiedUtc is not null), sendFinal))
        {
            return null;
        }

        try
        {
            await _releases.PublishResultChangeAsync(result.Id, ct);
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return ResultReleaseRule.NotSent(result.TestCode);
        }
    }

    private async Task ApplyReflexRulesAsync(TestResult result, CancellationToken ct)
    {
        if (_reflexRules is null || _orderLines is null || result.OrderId is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(result.TestCode))
        {
            return;
        }

        var triggerCode = result.TestCode.Trim().ToUpperInvariant();
        var resultValue = result.Value?.Trim() ?? string.Empty;
        var interpretation = ResultInterpretation.Resolve(result.Interpretation, result.Value)?.Trim() ?? string.Empty;

        var rules = await _reflexRules.ListAsync(
            r => r.IsActive && !r.IsDraft && r.TriggerTestCode == triggerCode,
            ct);

        var matches = rules
            .Where(r =>
            {
                var trigger = r.TriggerResultValue.Trim();
                return string.Equals(trigger, interpretation, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(trigger, resultValue, StringComparison.OrdinalIgnoreCase);
            })
            .ToList();
        if (matches.Count == 0)
        {
            return;
        }

        var orderId = result.OrderId.Value;
        var existingLines = (await _orderLines.ListAsync(l => l.OrderId == orderId && l.IsActive, ct)).ToList();
        var existingTestCodes = existingLines
            .Where(l => l.LineCategory == OrderCategory.Test && !string.IsNullOrWhiteSpace(l.TestCode))
            .Select(l => l.TestCode!.Trim().ToUpperInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var nextLineNumber = existingLines.Count == 0 ? 1 : existingLines.Max(l => l.LineNumber) + 1;
        var addedLines = new List<(OrderLine Line, string RuleCode)>();

        foreach (var rule in matches)
        {
            var reflexCode = rule.ReflexTestCode.Trim().ToUpperInvariant();
            if (!existingTestCodes.Add(reflexCode))
            {
                continue;
            }

            var lineName = await ResolveReflexTestNameAsync(reflexCode, ct);
            var line = new OrderLine
            {
                OrderId = orderId,
                LineNumber = nextLineNumber++,
                LineCategory = OrderCategory.Test,
                LineName = lineName,
                TestCode = reflexCode,
                OrderType = OrderLineBuilder.MapTestOrderType(reflexCode),
                ResultStatus = ResultStatus.Pending,
                IsActive = true,
                ReflexFromTestCode = triggerCode,
                ReflexFromValue = string.Equals(rule.TriggerResultValue.Trim(), interpretation, StringComparison.OrdinalIgnoreCase)
                    && interpretation.Length > 0 ? interpretation : resultValue,
                ReflexFromResultId = result.Id
            };
            await _orderLines.AddAsync(line, ct);
            addedLines.Add((line, rule.Code));
        }

        if (addedLines.Count > 0 && _orders is not null)
        {
            var order = await _orders.GetByIdAsync(orderId, ct);
            if (order is not null)
            {
                var allLines = existingLines.Concat(addedLines.Select(a => a.Line)).ToList();
                OrderLineBuilder.ApplyHeaderFromLines(order, allLines);
                if (order.ResultStatus == ResultStatus.Verified)
                {
                    order.ResultStatus = ResultStatus.Entered;
                }

                _orders.Update(order);
            }
        }

        if (addedLines.Count == 0)
        {
            return;
        }

        await _unitOfWork.SaveChangesAsync(ct);
        foreach (var (line, ruleCode) in addedLines)
        {
            _audit.Record(
                AuditEventType.OrderChange,
                nameof(OrderLine),
                line.Id,
                newValue: new
                {
                    OrderId = orderId,
                    LineId = line.Id,
                    TriggerResultId = result.Id,
                    TriggerTestCode = triggerCode,
                    TriggerResultValue = resultValue,
                    ReflexTestCode = line.TestCode,
                    ReflexRuleCode = ruleCode
                },
                reason: $"Reflex from verified {triggerCode}={resultValue}");
        }
    }

    private async Task<string> ResolveReflexTestNameAsync(string testCode, CancellationToken ct)
    {
        if (_testDefinitions is not null)
        {
            var def = await _testDefinitions.FirstOrDefaultAsync(
                d => d.IsActive && !d.IsDraft && d.Code == testCode, ct);
            if (def is not null)
            {
                return def.Name;
            }
        }

        return testCode;
    }

    /// <summary>An ABO/Rh test other than ABORH whose verified type goes on the patient's type history (pass 122).</summary>
    private async Task<bool> IsAboRhHistoryTestAsync(string? testCode, CancellationToken ct)
    {
        if (_testDefinitions is null || string.IsNullOrWhiteSpace(testCode))
        {
            return false;
        }

        var def = await _testDefinitions.FirstOrDefaultAsync(d => d.IsActive && d.Code == testCode, ct);
        return def is { ResultValueType: ResultValueType.AboRh, ContributesToAboRhHistory: true };
    }

    private static bool IsAboRhCode(string? testCode) =>
        string.Equals(testCode, AboRhTestCode, StringComparison.OrdinalIgnoreCase);

    private async Task<bool> ResolveBlockSelfVerifyAsync(TestResult result, CancellationToken ct)
    {
        var block = false;
        // Pass 123: the neonatal type (any ABO/Rh test that types the patient) takes the same self-verification block.
        if (IsAboRhCode(result.TestCode) || await IsAboRhHistoryTestAsync(result.TestCode, ct))
        {
            // Fail closed: a missing policy service still blocks ABO self-verify.
            block = _policy is null || await _policy.GetBlockAboSelfVerifyAsync(ct);
        }

        if (_policy is not null && await _policy.GetBlockSelfVerifyAsync(ct))
        {
            block = true;
        }

        return block;
    }

    private static bool IsDeltaOverrideAttempt(VerifyResultRequest request) =>
        !string.IsNullOrWhiteSpace(request.OverrideReason)
        || !string.IsNullOrWhiteSpace(request.AuthorizedBy)
        || request.HistoryResolution is not null
        || request.SignatureId is not null;

    private async Task AppendBloodTypeFromResultAsync(
        TestResult result,
        AboRh aboRh,
        CancellationToken ct,
        bool flipCurrent)
    {
        if (!flipCurrent)
        {
            return;
        }

        var current = await _bloodTypes.FirstOrDefaultAsync(h => h.PatientId == result.PatientId && h.IsCurrent, ct);
        if (current is not null)
        {
            current.IsCurrent = false;
            _bloodTypes.Update(current);
        }

        await _bloodTypes.AddAsync(new PatientBloodTypeHistory
        {
            PatientId = result.PatientId,
            Abo = aboRh.Abo,
            RhD = aboRh.Rh,
            AboSubgroup = SpecialRequirementCatalog.DefaultSubgroup(aboRh.Abo),
            Source = BloodTypeSource.TestResult,
            SourceResultId = result.Id,
            SpecimenId = result.SpecimenId,
            IsCurrent = true
        }, ct);
    }

    private Task<bool> HasOpenAntibodyWorkupAsync(long patientId, CancellationToken ct) =>
        _antibodyWorkups is null
            ? Task.FromResult(false)
            : _antibodyWorkups.AnyAsync(
                w => w.PatientId == patientId
                    && (w.Status == AntibodyWorkupStatus.InProgress
                        || w.Status == AntibodyWorkupStatus.PendingInterpretation
                        || w.Status == AntibodyWorkupStatus.PendingSupervisorReview),
                ct);

    private async Task<bool> HasCompletedAntibodyWorkupInScopeAsync(TestResult result, CancellationToken ct)
    {
        if (_antibodyWorkups is null)
        {
            return false;
        }

        var completed = await _antibodyWorkups.ListAsync(
            w => w.PatientId == result.PatientId && w.Status == AntibodyWorkupStatus.Completed, ct);
        return completed.Any(w =>
            AntibodyIdentificationHistoryPostRule.AppliesToCompletedWorkup(
                w.SpecimenId, w.SourceResultId, result.SpecimenId, result.Id));
    }

    private async Task<bool> PostedIdentifiedConflictsWithVerifiedAntigensAsync(
        TestResult result, CancellationToken ct)
    {
        if (_antibodyWorkups is null || _antibodyFindings is null || _bloodAttributes is null)
        {
            return false;
        }

        if (!BloodAttributeResultValue.TryParse(result.Value, out var rows))
        {
            return false;
        }

        var completed = await _antibodyWorkups.ListAsync(
            w => w.PatientId == result.PatientId && w.Status == AntibodyWorkupStatus.Completed, ct);
        if (completed.Count == 0)
        {
            return false;
        }

        var workupIds = completed.Select(w => w.Id).ToHashSet();
        var posted = (await _antibodyFindings.ListAsync(f => f.PostedToHistory, ct))
            .Where(f => workupIds.Contains(f.WorkupId))
            .Select(f => (f.BloodAttributeDefinitionId, f.Specificity))
            .ToList();
        if (posted.Count == 0)
        {
            return false;
        }

        var catalog = (await _bloodAttributes.ListAsync(d => d.IsActive, ct))
            .ToDictionary(d => d.Code, StringComparer.Ordinal);
        foreach (var row in rows.Where(r => r.Result == AntigenResult.Positive))
        {
            if (!catalog.TryGetValue(row.Code, out var attr))
            {
                continue;
            }

            if (AntibodyIdentificationHistoryPostRule.MatchesPostedWorkupFinding(
                    attr.Id, attr.AntibodyName ?? attr.Code, posted))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Dangerous action: correcting a verified result. Creates a new version that
    /// supersedes the original and requires its own verification; the original
    /// clinical value is preserved. Records a named Correct audit event with reason.
    /// </summary>
    public async Task<OperationResult<TestResult>> CorrectResultAsync(long resultId, string newValue, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return OperationResult<TestResult>.Fail("A reason is required to correct a result.");
        }

        if (string.IsNullOrWhiteSpace(newValue))
        {
            return OperationResult<TestResult>.Fail("A new value is required to correct a result.");
        }

        var denied = await RejectUnauthorizedCorrectAsync(ct);
        if (denied is not null)
        {
            return denied;
        }

        var original = await _results.GetByIdAsync(resultId, ct);
        if (original is null)
        {
            return OperationResult<TestResult>.Fail("Result not found.");
        }

        if (original.Status != ResultStatus.Verified)
        {
            return OperationResult<TestResult>.Fail("Only a verified result can be corrected.");
        }

        var merged = await RejectMergedPatientMessageAsync(original.PatientId, ct);
        if (merged is not null)
        {
            return OperationResult<TestResult>.Fail(merged);
        }

        var correction = new TestResult
        {
            SpecimenId = original.SpecimenId,
            PatientId = original.PatientId,
            OrderId = original.OrderId,
            TestCode = original.TestCode,
            Version = original.Version + 1,
            Value = newValue,
            Units = original.Units,
            Status = ResultStatus.Corrected,
            Source = original.Source,
            SourceReference = original.SourceReference,
            EnteredBy = _currentUser.UserName,
            EnteredUtc = _clock.UtcNow,
            CorrectionReason = reason
        };

        // Navigation link fixes up SupersededByResultId after the new row's Id is
        // generated, keeping the supersede + insert in one atomic save.
        original.SupersededByResult = correction;

        await _results.AddAsync(correction, ct);

        _audit.Record(
            AuditEventType.Correct,
            nameof(TestResult),
            original.Id,
            oldValue: new { original.Value, original.Status, original.Version, original.Source },
            newValue: new { correction.Value, NewVersion = correction.Version, correction.Status, correction.Source },
            reason: reason);

        await _unitOfWork.SaveChangesAsync(ct);
        var warnings = (await EvaluateTypeCorrectionOpenWorkupWarningsAsync(original, ct)).ToList();

        // The corrected value is declared wrong now, so the type recorded from it stops driving compatibility now,
        // not when the correction is verified. Verifying the correction records the corrected type.
        warnings.AddRange(await RetireDerivedTypesAsync(
            original.Id, $"Source result corrected: {reason.Trim()}", AuditEventType.Correct,
            DerivedFromSourceRule.TypeRetiredByCorrection, ct));
        return OperationResult<TestResult>.Ok(correction, warnings);
    }

    public async Task<OperationResult<TestResult>> SubmitForVerificationAsync(long resultId, CancellationToken ct = default)
    {
        var denied = await RejectUnauthorizedEnterAsync(ct);
        if (denied is not null)
        {
            return denied;
        }

        var result = await _results.GetByIdAsync(resultId, ct);
        if (result is null)
        {
            return OperationResult<TestResult>.Fail("Result not found.");
        }

        if (result.SupersededByResultId is not null)
        {
            return OperationResult<TestResult>.Fail("A superseded result cannot be submitted for verification.");
        }

        if (!ResultLifecycleRule.CanSubmitForVerification(result.Status))
        {
            return OperationResult<TestResult>.Fail($"A result with status {result.Status} cannot be submitted for verification.");
        }

        var previous = result.Status;
        result.Status = ResultStatus.PendingVerification;
        _results.Update(result);
        _audit.Record(
            AuditEventType.Result,
            nameof(TestResult),
            result.Id,
            oldValue: new { Status = previous, result.Source },
            newValue: new { result.Status, result.Source },
            reason: "Submitted for verification.");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<TestResult>.Ok(result);
    }

    /// <summary>
    /// Retracts a result without destroying prior rows. Verified results get a new
    /// Invalidated version. An unverified correction restores the prior verified row
    /// as current (OCD-016). Posted ABO/antibody history is not auto-reverted (OCD-017).
    /// </summary>
    public async Task<OperationResult<TestResult>> InvalidateResultAsync(long resultId, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return OperationResult<TestResult>.Fail("A reason is required to invalidate a result.");
        }

        var denied = await RejectUnauthorizedInvalidateAsync(ct);
        if (denied is not null)
        {
            return denied;
        }

        var current = await _results.GetByIdAsync(resultId, ct);
        if (current is null)
        {
            return OperationResult<TestResult>.Fail("Result not found.");
        }

        if (current.SupersededByResultId is not null)
        {
            return OperationResult<TestResult>.Fail("A superseded result cannot be invalidated.");
        }

        if (!ResultLifecycleRule.CanInvalidate(current.Status))
        {
            return OperationResult<TestResult>.Fail($"A result with status {current.Status} cannot be invalidated.");
        }

        var merged = await RejectMergedPatientMessageAsync(current.PatientId, ct);
        if (merged is not null)
        {
            return OperationResult<TestResult>.Fail(merged);
        }

        var trimmedReason = reason.Trim();
        var now = _clock.UtcNow;

        if (ResultLifecycleRule.CreatesNewVersionOnInvalidate(current.Status))
        {
            var retraction = new TestResult
            {
                SpecimenId = current.SpecimenId,
                PatientId = current.PatientId,
                OrderId = current.OrderId,
                TestCode = current.TestCode,
                Version = current.Version + 1,
                Value = current.Value,
                Units = current.Units,
                AbnormalFlag = current.AbnormalFlag,
                Interpretation = current.Interpretation,
                Status = ResultStatus.Invalidated,
                Source = current.Source,
                SourceReference = current.SourceReference,
                EnteredBy = current.EnteredBy,
                EnteredUtc = current.EnteredUtc,
                VerifiedBy = current.VerifiedBy,
                VerifiedUtc = current.VerifiedUtc,
                InvalidatedBy = _currentUser.UserName,
                InvalidatedUtc = now,
                InvalidationReason = trimmedReason
            };
            current.SupersededByResult = retraction;
            await _results.AddAsync(retraction, ct);
            _audit.Record(
                AuditEventType.Invalidate,
                nameof(TestResult),
                current.Id,
                oldValue: new { current.Value, current.Status, current.Version, current.Source },
                newValue: new { retraction.Status, NewVersion = retraction.Version, retraction.InvalidatedBy, retraction.Source },
                reason: trimmedReason);
            await _unitOfWork.SaveChangesAsync(ct);
            return await FinishInvalidateAsync(current, retraction, ct);
        }

        if (ResultLifecycleRule.RestoresPriorVerifiedOnInvalidate(current.Status))
        {
            var prior = await _results.FirstOrDefaultAsync(
                r => r.SupersededByResultId == current.Id && r.Status == ResultStatus.Verified, ct);
            if (prior is not null)
            {
                prior.SupersededByResultId = null;
                prior.SupersededByResult = null;
                _results.Update(prior);
                current.SupersededByResultId = prior.Id;
            }

            current.Status = ResultStatus.Invalidated;
            current.InvalidatedBy = _currentUser.UserName;
            current.InvalidatedUtc = now;
            current.InvalidationReason = trimmedReason;
            _results.Update(current);
            _audit.Record(
                AuditEventType.Invalidate,
                nameof(TestResult),
                current.Id,
                oldValue: new { Status = ResultStatus.Corrected, current.Value, current.Version, current.Source },
                newValue: new
                {
                    current.Status,
                    RestoredResultId = prior?.Id,
                    current.InvalidatedBy,
                    current.Source
                },
                reason: trimmedReason);
            await _unitOfWork.SaveChangesAsync(ct);
            return await FinishInvalidateAsync(current, current, ct);
        }

        var previousStatus = current.Status;
        current.Status = ResultStatus.Invalidated;
        current.InvalidatedBy = _currentUser.UserName;
        current.InvalidatedUtc = now;
        current.InvalidationReason = trimmedReason;
        _results.Update(current);
        _audit.Record(
            AuditEventType.Invalidate,
            nameof(TestResult),
            current.Id,
            oldValue: new { Status = previousStatus, current.Value, current.Source },
            newValue: new { current.Status, current.InvalidatedBy, current.Source },
            reason: trimmedReason);
        await _unitOfWork.SaveChangesAsync(ct);
        return await FinishInvalidateAsync(current, current, ct);
    }

    private async Task<OperationResult<TestResult>> FinishInvalidateAsync(
        TestResult original, TestResult value, CancellationToken ct)
    {
        var warnings = (await EvaluateInvalidateOpenWorkupWarningsAsync(original, ct)).ToList();

        // A blood type recorded from the invalidated result is no longer the patient's type. Nothing earlier is
        // reinstated: the type is repeated, so a wrong-blood-in-tube result can never stay behind the issue gate.
        warnings.AddRange(await RetireDerivedTypesAsync(
            original.Id, $"Source result invalidated: {original.InvalidationReason ?? value.InvalidationReason}",
            AuditEventType.Invalidate, DerivedFromSourceRule.TypeRetired, ct));

        // A verified result withdrawn as wrong is withdrawn from the EHR too (OCD-049).
        if (await TellEhrOfChangeAsync(value, ct) is RuleResult notSent)
        {
            warnings.Add(notSent);
        }

        return OperationResult<TestResult>.Ok(value, warnings);
    }

    /// <summary>
    /// Takes every current blood type recorded from <paramref name="sourceResultId"/> out of use: not current, marked
    /// invalidated (so it is never evidence again), reason recorded, audited. Returns one warning per retired type.
    /// </summary>
    private async Task<IReadOnlyList<RuleResult>> RetireDerivedTypesAsync(
        long sourceResultId, string reason, AuditEventType eventType, Func<string, RuleResult> warning, CancellationToken ct)
    {
        var warnings = new List<RuleResult>();
        var derived = await _bloodTypes.ListAsync(h => h.SourceResultId == sourceResultId && h.IsCurrent, ct);
        foreach (var row in derived)
        {
            var tracked = await _bloodTypes.GetByIdAsync(row.Id, ct);
            if (tracked is null)
            {
                continue;
            }

            tracked.IsCurrent = false;
            tracked.InvalidatedUtc = _clock.UtcNow;
            tracked.Reason = reason;
            _bloodTypes.Update(tracked);
            _audit.Record(
                eventType,
                nameof(PatientBloodTypeHistory),
                tracked.Id,
                oldValue: new { IsCurrent = true, tracked.Abo, tracked.RhD, tracked.SourceResultId },
                newValue: new { IsCurrent = false, tracked.Reason },
                reason: tracked.Reason);
            warnings.Add(warning($"{tracked.Abo} {tracked.RhD}"));
        }

        if (derived.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }

        return warnings;
    }

    private async Task<IReadOnlyList<RuleResult>> EvaluateTypeCorrectionOpenWorkupWarningsAsync(
        TestResult result, CancellationToken ct)
    {
        if (!await IsPatientTypeResultAsync(result, ct))
        {
            return [];
        }

        var hasOpen = await HasOpenAntibodyWorkupAsync(result.PatientId, ct);
        var open = AntibodyIdentificationHistoryPostRule.EvaluateTypeCorrectionOpenWorkup(hasOpen);
        return open.Severity == RuleSeverity.Warning ? [open] : [];
    }

    private async Task<bool> IsPatientTypeResultAsync(TestResult result, CancellationToken ct)
    {
        if (result.TestCode == AboRhTestCode)
        {
            return true;
        }

        if (_testDefinitions is null)
        {
            return false;
        }

        var def = await _testDefinitions.FirstOrDefaultAsync(
            d => d.IsActive && d.Code == result.TestCode, ct);
        if (def is null)
        {
            return false;
        }

        if (def.ContributesToAboRhHistory)
        {
            return true;
        }

        return def.ResultValueType == ResultValueType.BloodAttribute
            && def.BloodAttributeScopeKind == BloodAttributeKind.Antigen
            && !def.ContributesToUnitBloodAttributes;
    }

    private async Task<IReadOnlyList<RuleResult>> EvaluateInvalidateOpenWorkupWarningsAsync(
        TestResult result, CancellationToken ct)
    {
        if (_antibodyWorkups is null || _testDefinitions is null)
        {
            return [];
        }

        var def = await _testDefinitions.FirstOrDefaultAsync(
            d => d.IsActive && d.Code == result.TestCode, ct);
        var isAbo = result.TestCode == AboRhTestCode
            || (def?.ContributesToAboRhHistory ?? false);
        var isAntigen = def is { ResultValueType: ResultValueType.BloodAttribute }
            && def.BloodAttributeScopeKind == BloodAttributeKind.Antigen
            && !def.ContributesToUnitBloodAttributes;
        if (!isAbo && !isAntigen)
        {
            return [];
        }

        var hasOpen = await HasOpenAntibodyWorkupAsync(result.PatientId, ct);
        var open = isAbo
            ? AntibodyIdentificationHistoryPostRule.EvaluateBloodTypeInvalidateOpenWorkup(hasOpen)
            : AntibodyIdentificationHistoryPostRule.EvaluateAntigenInvalidateOpenWorkup(hasOpen);
        if (open.Severity != RuleSeverity.Warning)
        {
            return [];
        }

        await AntibodyIdentificationJudgmentWithdrawal.WithdrawAfterPatientTypeChangeAsync(
            _antibodyWorkups,
            _antibodyFindings,
            _audit,
            _unitOfWork,
            result.PatientId,
            isAbo
                ? "A verified ABO/Rh result was invalidated while an antibody-identification workup was open. Interpretation and supervisor review must be repeated. Posted blood-type history is not auto-reverted. This does not identify antibodies."
                : "A verified antigen result was invalidated while an antibody-identification workup was open. Interpretation and supervisor review must be repeated. Stored phenotype is not auto-reverted. This does not identify antibodies.",
            ct);
        return [open];
    }

    private async Task<OperationResult<TestResult>> EnterReplacementAfterInvalidateAsync(
        TestResult invalidated,
        string value,
        string? units,
        string? interpretation,
        ResultSource source,
        string? sourceReference,
        CancellationToken ct,
        bool skipEnterAuthorization = false)
    {
        if (!skipEnterAuthorization)
        {
            var denied = await RejectUnauthorizedEnterAsync(ct);
            if (denied is not null)
            {
                return denied;
            }
        }

        var replacement = new TestResult
        {
            SpecimenId = invalidated.SpecimenId,
            PatientId = invalidated.PatientId,
            OrderId = invalidated.OrderId,
            TestCode = invalidated.TestCode,
            Version = invalidated.Version + 1,
            Value = value,
            Units = units,
            Interpretation = interpretation,
            Status = ResultLifecycleRule.InitialStatus(source),
            Source = source,
            SourceReference = string.IsNullOrWhiteSpace(sourceReference) ? null : sourceReference.Trim(),
            EnteredBy = _currentUser.UserName,
            EnteredUtc = _clock.UtcNow
        };
        invalidated.SupersededByResult = replacement;
        await _results.AddAsync(replacement, ct);
        _audit.Record(
            AuditEventType.Result,
            nameof(TestResult),
            invalidated.Id,
            oldValue: new { invalidated.Status, invalidated.Version, invalidated.Source, invalidated.Value },
            newValue: new { replacement.Value, replacement.Status, NewVersion = replacement.Version, replacement.Source },
            reason: "Re-entry after invalidation.");
        await _unitOfWork.SaveChangesAsync(ct);
        // The re-entry was tested again: record the lots open now, and the equipment.
        await RecordReagentLotsAsync(replacement, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return OperationResult<TestResult>.Ok(replacement);
    }

    private async Task<string?> OrderHoldErrorAsync(long orderId, CancellationToken ct)
    {
        if (_orders is null)
        {
            return null;
        }

        var order = await _orders.GetByIdAsync(orderId, ct);
        return order is not null && OrderControlRule.BlocksResultEntry(order.Status)
            ? OrderControlRule.ResultEntryHoldMessage(order.OrderNumber)
            : null;
    }

    private async Task<string?> OrderSpecimenLinkErrorAsync(long orderId, long specimenId, CancellationToken ct)
    {
        if (_orderSpecimens is null || orderId <= 0)
        {
            return null;
        }

        var linked = await _orderSpecimens.AnyAsync(
            os => os.OrderId == orderId && os.SpecimenId == specimenId, ct);
        return linked
            ? null
            : "Link a specimen to this order before entering results.";
    }

    /// <param name="allowExpired">
    /// For a correction of a verified result: the correction fixes the record of a test
    /// already performed, so a specimen that has since expired (by date, or marked Expired
    /// by the sweep) does not stop it. Rejected or cancelled specimens and merged-away
    /// patients are still refused.
    /// </param>
    /// <summary>OCD-051, a facility setting (default on): a correction may be entered and verified after the specimen expires.</summary>
    private async Task<bool> CorrectAfterExpiryAllowedAsync(CancellationToken ct) =>
        _policy is null || await _policy.GetCorrectAfterSpecimenExpiryAsync(ct);

    private async Task<bool> IsReactionWorkupOrderAsync(long? orderId, CancellationToken ct)
    {
        if (_orders is null || orderId is not > 0)
        {
            return false;
        }

        var order = await _orders.GetByIdAsync(orderId.Value, ct);
        return order is not null && ReactionWorkupSpecimenRule.AllowsExpiredSpecimen(order.OrderType,
            _policy is null || await _policy.GetReactionWorkupOnExpiredSpecimenAsync(ct));
    }

    private async Task<OperationResult<Specimen>> ValidateSpecimenForEntryAsync(
        long specimenId, string testCode, CancellationToken ct, bool allowExpired = false, bool checkSpecimenType = true)
    {
        var specimen = await _specimens.GetByIdAsync(specimenId, ct);
        if (specimen is null)
        {
            return OperationResult<Specimen>.Fail("Specimen not found.");
        }

        if (specimen.Status != SpecimenStatus.Accepted
            && !(allowExpired && specimen.Status == SpecimenStatus.Expired))
        {
            return OperationResult<Specimen>.Fail($"Specimen {specimen.AccessionNumber} is {specimen.Status}; only Accepted specimens allow result entry.");
        }

        if (_patients is not null)
        {
            var patient = await _patients.GetByIdAsync(specimen.PatientId, ct);
            if (patient is not null)
            {
                var clinical = PatientMergeRule.EvaluateClinicalUse(patient.Status, _policy is not null && await _policy.GetBlockInactivePatientClinicalUseAsync(ct));
                if (clinical.Severity == RuleSeverity.HardStop)
                {
                    return OperationResult<Specimen>.Fail(clinical.Message);
                }
            }
        }

        if (!allowExpired && specimen.ExpiresUtc.HasValue && specimen.ExpiresUtc.Value <= _clock.UtcNow)
        {
            return OperationResult<Specimen>.Fail($"Specimen {specimen.AccessionNumber} has expired.");
        }

        if (checkSpecimenType)
        {
            var compatibility = await SpecimenTypeMismatchAsync(specimen, testCode, ct);
            if (compatibility.IsHardStopped)
            {
                return OperationResult<Specimen>.Fail(compatibility.HardStops.First().Message);
            }
        }

        return OperationResult<Specimen>.Ok(specimen);
    }

    /// <summary>Whether the test accepts the specimen's type (Admin › Tests) and the type does not exclude the test (Admin › Specimen Types).</summary>
    private async Task<RuleEvaluation> SpecimenTypeMismatchAsync(Specimen specimen, string testCode, CancellationToken ct)
    {
        if (_testDefinitions is null)
        {
            return new RuleEvaluation([]);
        }

        var normalized = testCode.Trim().ToUpperInvariant();
        var def = await _testDefinitions.FirstOrDefaultAsync(d => d.IsActive && d.Code == normalized, ct);
        var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (_specimenTypes is not null)
        {
            var typeDef = await _specimenTypes.FirstOrDefaultAsync(
                t => t.IsActive && !t.IsDraft && t.Code == specimen.SpecimenType, ct);
            if (typeDef is not null)
            {
                excluded = SpecimenTypeExcludedTests.Parse(typeDef.ExcludedTestCodesJson)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
            }
        }

        return SpecimenTypeCompatibilityRule.Evaluate(specimen.SpecimenType, normalized, def?.RequiredSpecimenType, excluded);
    }

    /// <summary>OCD-095: a result for this specimen and test was saved with a specimen-type override.</summary>
    private async Task<bool> HasSpecimenTypeOverrideAsync(long specimenId, string testCode, CancellationToken ct)
    {
        if (_overrides is null)
        {
            return false;
        }

        var normalized = testCode.Trim().ToUpperInvariant();
        var resultIds = (await _results.ListAsync(r => r.SpecimenId == specimenId && r.TestCode == normalized, ct))
            .Select(r => r.Id)
            .ToList();
        if (resultIds.Count == 0)
        {
            return false;
        }

        return await _overrides.AnyAsync(
            o => o.ContextType == nameof(TestResult)
                && resultIds.Contains(o.ContextId)
                && (o.RuleCode == SpecimenTypeCompatibilityRule.RequiredCode || o.RuleCode == SpecimenTypeCompatibilityRule.ExcludedCode),
            ct);
    }

    private async Task<OperationResult<(string Value, string? Units, string? Interpretation)>> BuildValueFromRequestAsync(
        SaveTestResultRequest request, string normalizedCode, long patientId, CancellationToken ct)
    {
        var valueType = await ResolveResultValueTypeAsync(normalizedCode, ct);

        if (TestDefinitionValidator.IsCrossmatchResultType(valueType)
            || string.Equals(normalizedCode, CrossmatchTestCode, StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(request.UnitNumber))
            {
                return OperationResult<(string, string?, string?)>.Fail("A unit number is required for crossmatch results.");
            }

            if (request.CrossmatchMethod is null || request.CrossmatchResult is null)
            {
                return OperationResult<(string, string?, string?)>.Fail("Crossmatch method and result are required.");
            }

            if (request.CrossmatchResult is not (CrossmatchResult.Compatible or CrossmatchResult.Incompatible))
            {
                return OperationResult<(string, string?, string?)>.Fail(
                    "Crossmatch result must be Compatible or Incompatible.");
            }

            var reservation = await FindUnitReservationErrorAsync(request.UnitNumber, patientId, ct);
            if (reservation is not null)
            {
                return OperationResult<(string, string?, string?)>.Fail(reservation);
            }

            var interpretation = $"Unit: {request.UnitNumber.Trim()}";
            var configured = await GetPanelSubtestsForCodeAsync(normalizedCode, ct);
            var provided = request.Subtests ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var missing = configured
                .Where(c => c.Required && !HasCellReaction(provided, c.Code))
                .Select(c => c.Code)
                .ToList();
            if (missing.Count > 0)
            {
                return OperationResult<(string, string?, string?)>.Fail(
                    $"Required cell reactions missing: {string.Join(", ", missing)}.");
            }

            if (provided.Count > 0)
            {
                var positiveStop = CrossmatchReactionRule.Evaluate(
                    request.CrossmatchResult.Value,
                    CrossmatchReactionRule.PositiveReactions(
                        provided, await LoadActiveSubtestCatalogAsync(ct), await LoadActivePhasesAsync(ct)));
                if (positiveStop is not null)
                {
                    return OperationResult<(string, string?, string?)>.Fail(positiveStop.Message);
                }
            }

            string value;
            if (provided.Count > 0)
            {
                value = PanelResultValue.Format(provided);
                interpretation = $"{interpretation}; {request.CrossmatchResult.Value}";
            }
            else
            {
                value = request.CrossmatchResult.Value.ToString();
            }

            return OperationResult<(string, string?, string?)>.Ok((value, null, interpretation));
        }

        if (valueType == ResultValueType.AboRh)
        {
            if (request.Abo is null || request.RhD is null)
            {
                return OperationResult<(string, string?, string?)>.Fail("Interpreted ABO and Rh(D) are required.");
            }

            string value;
            if (request.Subtests is { Count: > 0 })
            {
                var panel = new AboRhPanelResult(request.Abo.Value, request.RhD.Value, request.Subtests);
                var configured = await GetPanelSubtestsForCodeAsync(normalizedCode, ct);
                var evaluation = AboRhPanelValidator.Validate(panel, configured);
                if (evaluation.IsHardStopped)
                {
                    return OperationResult<(string, string?, string?)>.Fail(
                        string.Join("; ", evaluation.HardStops.Select(h => h.Message)));
                }

                var logicEval = await ValidateInterpretationLogicAsync(
                    normalizedCode,
                    InterpretationLogicDefinitions.BuildAboRhKey(request.Abo.Value, request.RhD.Value),
                    request.Subtests,
                    ct);
                if (logicEval.IsHardStopped)
                {
                    return OperationResult<(string, string?, string?)>.Fail(
                        string.Join("; ", logicEval.HardStops.Select(h => h.Message)));
                }

                value = AboRhResultValue.FormatPanel(panel);
            }
            else
            {
                value = AboRhResultValue.Format(request.Abo.Value, request.RhD.Value);
            }

            return OperationResult<(string, string?, string?)>.Ok((value, null, request.Interpretation));
        }

        if (valueType == ResultValueType.BloodAttribute)
        {
            if (!BloodAttributeResultValue.TryParse(request.Value, out var rows) || rows.Count == 0)
            {
                return OperationResult<(string, string?, string?)>.Fail("Blood attribute results are required.");
            }

            var def = _testDefinitions is null
                ? null
                : await _testDefinitions.FirstOrDefaultAsync(d => d.IsActive && d.Code == normalizedCode, ct);
            string? interpretation = request.Interpretation;
            if (def?.ContributesToUnitBloodAttributes == true)
            {
                if (string.IsNullOrWhiteSpace(request.UnitNumber))
                {
                    return OperationResult<(string, string?, string?)>.Fail("A unit number is required for unit blood attribute results.");
                }

                interpretation = $"Unit: {request.UnitNumber.Trim()}";
            }

            return OperationResult<(string, string?, string?)>.Ok((request.Value.Trim(), null, interpretation));
        }

        if (valueType == ResultValueType.Subtest)
        {
            if (request.Subtests is not { Count: > 0 })
            {
                return OperationResult<(string, string?, string?)>.Fail("Panel subtest results are required.");
            }

            var subtestDef = _testDefinitions is null
                ? null
                : await _testDefinitions.FirstOrDefaultAsync(d => d.IsActive && d.Code == normalizedCode, ct);
            var hasLogic = subtestDef is not null
                && !string.IsNullOrWhiteSpace(subtestDef.InterpretationLogicJson)
                && InterpretationLogicDefinitions.Parse(subtestDef.InterpretationLogicJson).Count > 0;

            if (hasLogic && string.IsNullOrWhiteSpace(request.Interpretation))
            {
                return OperationResult<(string, string?, string?)>.Fail("Interpretation is required for this subtest panel.");
            }

            if (subtestDef is not null)
            {
                var assignments = PanelSubtestAssignments.Parse(subtestDef.PanelSubtestsJson);
                var phases = await LoadActivePhasesAsync(ct);
                var requiredEval = PanelPhaseEntryValidator.ValidateRequired(assignments, phases, request.Subtests);
                if (requiredEval.IsHardStopped)
                {
                    return OperationResult<(string, string?, string?)>.Fail(
                        string.Join("; ", requiredEval.HardStops.Select(h => h.Message)));
                }

                if (_subtestDefinitions is not null)
                {
                    var catalog = await LoadActiveSubtestCatalogAsync(ct);
                    var qcEval = CheckCellQcValidator.Validate(assignments, phases, catalog, request.Subtests);
                    if (qcEval.IsHardStopped)
                    {
                        return OperationResult<(string, string?, string?)>.Fail(
                            string.Join("; ", qcEval.HardStops.Select(h => h.Message)));
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(request.Interpretation))
            {
                var logicEval = await ValidateInterpretationLogicAsync(
                    normalizedCode, request.Interpretation.Trim(), request.Subtests, ct);
                if (logicEval.IsHardStopped)
                {
                    return OperationResult<(string, string?, string?)>.Fail(
                        string.Join("; ", logicEval.HardStops.Select(h => h.Message)));
                }
            }

            var interpretationLabel = request.Interpretation;
            if (hasLogic && subtestDef is not null && !string.IsNullOrWhiteSpace(request.Interpretation))
            {
                var logicRow = InterpretationLogicDefinitions.Parse(subtestDef.InterpretationLogicJson)
                    .FirstOrDefault(r => string.Equals(r.InterpretationKey, request.Interpretation.Trim(), StringComparison.OrdinalIgnoreCase));
                interpretationLabel = logicRow?.Label ?? request.Interpretation;
            }

            return OperationResult<(string, string?, string?)>.Ok(
                (PanelResultValue.Format(request.Subtests), null, interpretationLabel));
        }

        if (valueType == ResultValueType.Titer)
        {
            var titerDef = await LoadActiveDefinitionAsync(normalizedCode, ct);
            var settings = titerDef is null ? null : TiterSettings.From(titerDef);
            if (settings is null)
            {
                return OperationResult<(string, string?, string?)>.Fail(
                    $"{TiterRule.ConfigCode}: This titer test is not set up (dilutions and endpoint grade). Ask an administrator.");
            }

            var titer = TiterRule.Evaluate(settings, request.TiterReadings,
                _policy is null ? null : await _policy.GetTiterGradeScoresAsync(ct));
            return titer.Value is null
                ? OperationResult<(string, string?, string?)>.Fail($"{titer.Result.Code}: {titer.Result.Message}")
                : OperationResult<(string, string?, string?)>.Ok((titer.Value.Serialize(), null, titer.Value.Interpretation));
        }

        if (string.IsNullOrWhiteSpace(request.Value))
        {
            return OperationResult<(string, string?, string?)>.Fail("Result value is required.");
        }

        if (valueType == ResultValueType.Numeric && await LoadActiveDefinitionAsync(normalizedCode, ct) is { } numericDef)
        {
            var units = string.IsNullOrWhiteSpace(request.Units) ? numericDef.ResultUnits : request.Units.Trim();
            var numeric = NumericResultRule.Evaluate(request.Value, NumericLimits.From(numericDef), units);
            return numeric.IsAllowed
                ? OperationResult<(string, string?, string?)>.Ok((request.Value.Trim(), units, request.Interpretation))
                : OperationResult<(string, string?, string?)>.Fail($"{numeric.Result.Code}: {numeric.Result.Message}");
        }

        return OperationResult<(string, string?, string?)>.Ok((request.Value.Trim(), request.Units, request.Interpretation));
    }

    private async Task<TestDefinition?> LoadActiveDefinitionAsync(string normalizedCode, CancellationToken ct) =>
        _testDefinitions is null
            ? null
            : await _testDefinitions.FirstOrDefaultAsync(d => d.IsActive && d.Code == normalizedCode, ct);

    /// <summary>
    /// After a numeric or titer result is saved: the numeric flag (L/H/LL/HH) is stored and a critical value warns; a
    /// titer with a reaction after a negative dilution warns. Every saved version gets its own flag.
    /// </summary>
    private async Task<IReadOnlyList<RuleResult>> ApplyResultShapeAsync(TestResult saved, ResultValueType valueType, CancellationToken ct)
    {
        if (valueType is not (ResultValueType.Numeric or ResultValueType.Titer)
            || await LoadActiveDefinitionAsync(saved.TestCode, ct) is not { } definition)
        {
            return [];
        }

        if (valueType == ResultValueType.Titer)
        {
            return TiterResultValue.TryParse(saved.Value, out var titer)
                && TiterSettings.From(definition) is { } settings
                && TiterRule.Evaluate(settings, titer!.Readings, _policy is null ? null : await _policy.GetTiterGradeScoresAsync(ct)).Pattern is { } pattern
                ? [pattern]
                : [];
        }

        var numeric = NumericResultRule.Evaluate(saved.Value, NumericLimits.From(definition), saved.Units);
        if (saved.AbnormalFlag != numeric.Flag)
        {
            saved.AbnormalFlag = numeric.Flag;
            _results.Update(saved);
            await _unitOfWork.SaveChangesAsync(ct);
        }

        return numeric.Critical is { } critical ? [critical] : [];
    }

    private async Task<bool> UsedCatalogInterpretationAsync(
        string normalizedCode, SaveTestResultRequest request, CancellationToken ct)
    {
        if (request.Subtests is not { Count: > 0 })
        {
            return false;
        }

        var valueType = await ResolveResultValueTypeAsync(normalizedCode, ct);
        if (valueType == ResultValueType.AboRh)
        {
            return true;
        }

        if (valueType != ResultValueType.Subtest || string.IsNullOrWhiteSpace(request.Interpretation))
        {
            return false;
        }

        if (_testDefinitions is null)
        {
            return true;
        }

        var def = await _testDefinitions.FirstOrDefaultAsync(d => d.IsActive && d.Code == normalizedCode, ct);
        return def is not null && !string.IsNullOrWhiteSpace(def.InterpretationLogicJson);
    }

    private async Task<ResultValueType> ResolveResultValueTypeAsync(string testCode, CancellationToken ct)
    {
        if (_testDefinitions is null)
        {
            return string.Equals(testCode, AboRhTestCode, StringComparison.OrdinalIgnoreCase)
                ? ResultValueType.AboRh
                : ResultValueType.Coded;
        }

        var def = await _testDefinitions.FirstOrDefaultAsync(d => d.IsActive && d.Code == testCode, ct);
        return def?.ResultValueType ?? ResultValueType.Coded;
    }

    private async Task<OperationResult<TestResult>> UpdateResultInPlaceAsync(
        TestResult existing,
        string value,
        string? units,
        string? interpretation,
        CancellationToken ct,
        ResultSource? source = null,
        string? sourceReference = null,
        bool skipEnterAuthorization = false)
    {
        if (!skipEnterAuthorization)
        {
            var denied = await RejectUnauthorizedEnterAsync(ct);
            if (denied is not null)
            {
                return denied;
            }
        }

        var previous = new { existing.Value, existing.Units, existing.Interpretation, existing.Status, existing.Source };
        existing.Value = value;
        existing.Units = units;
        existing.Interpretation = interpretation;
        if (source is not null)
        {
            existing.Source = source.Value;
        }

        if (sourceReference is not null)
        {
            existing.SourceReference = string.IsNullOrWhiteSpace(sourceReference) ? null : sourceReference.Trim();
        }

        existing.EnteredBy = _currentUser.UserName;
        existing.EnteredUtc = _clock.UtcNow;
        _results.Update(existing);
        _audit.Record(
            AuditEventType.Result,
            nameof(TestResult),
            existing.Id,
            oldValue: previous,
            newValue: new { existing.Value, existing.Units, existing.Interpretation, existing.Status, existing.Source },
            reason: "Unreleased result updated.");
        await _unitOfWork.SaveChangesAsync(ct);
        var warnings = await ValidateAgainstCatalogAsync(existing.TestCode, value, ct);
        return OperationResult<TestResult>.Ok(existing, warnings);
    }

    private static bool HasCellReaction(IReadOnlyDictionary<string, string> provided, string code)
    {
        if (provided.TryGetValue(code, out var direct) && !string.IsNullOrWhiteSpace(direct))
        {
            return true;
        }

        var prefix = code + PhaseResultKeys.Separator;
        return provided.Any(pair =>
            pair.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(pair.Value));
    }

    /// <summary>
    /// A crossmatch may only be recorded against a unit allocated to this patient, so a stale or
    /// mistyped unit number cannot attach a result to another patient's blood. Any allocation state
    /// counts, because a crossmatch still needs correcting after the unit has been issued and its
    /// reservation consumed. Returns the reason the unit is unusable, or null when it is allowed.
    /// </summary>
    private async Task<string?> FindUnitReservationErrorAsync(string unitNumber, long patientId, CancellationToken ct)
    {
        if (_inventory is null || _allocations is null)
        {
            return null;
        }

        var trimmed = unitNumber.Trim();
        var units = await _inventory.SearchAsync(new InventorySearchCriteria(UnitNumber: trimmed), ct);
        var unit = FindExactUnit(units, trimmed);
        if (unit is null)
        {
            return $"Unit '{trimmed}' was not found.";
        }

        var allocated = await _allocations.FirstOrDefaultAsync(
            a => a.PatientId == patientId && a.BloodProductId == unit.Id, ct);

        return allocated is null
            ? $"Unit {trimmed} is not reserved for this patient. Reserve the unit for the patient before crossmatching it."
            : null;
    }

    private async Task<ExpiredSpecimenBackEntryRule.Kind> BackEntryKindAsync(string testCode, CancellationToken ct)
    {
        var code = testCode.Trim().ToUpperInvariant();
        return string.Equals(code, CrossmatchTestCode, StringComparison.OrdinalIgnoreCase)
            || TestDefinitionValidator.IsCrossmatchResultType(await ResolveResultValueTypeAsync(code, ct))
            ? ExpiredSpecimenBackEntryRule.Kind.Crossmatch
            : ExpiredSpecimenBackEntryRule.Kind.PatientTest;
    }

    private async Task<IReadOnlyList<DowntimeEpisode>> OutagesAsync(CancellationToken ct) =>
        _outages is null ? [] : await _outages.ListAsync(ct);

    private async Task<OperationResult<TestResult>> RecordCrossmatchForResultAsync(
        SaveTestResultRequest request, Specimen specimen, TestResult result, CancellationToken ct)
    {
        if (_inventory is null || _compatibility is null)
        {
            return OperationResult<TestResult>.Fail("Crossmatch recording is not configured.");
        }

        var units = await _inventory.SearchAsync(new InventorySearchCriteria(UnitNumber: request.UnitNumber!.Trim()), ct);
        var unit = FindExactUnit(units, request.UnitNumber.Trim());
        if (unit is null)
        {
            return OperationResult<TestResult>.Fail($"Unit '{request.UnitNumber}' was not found.");
        }

        var xm = await _compatibility.RecordCrossmatchAsync(new RecordCrossmatchRequest(
            unit.Id,
            specimen.PatientId,
            specimen.Id,
            request.CrossmatchMethod!.Value,
            request.CrossmatchResult!.Value,
            request.AntibodyScreenNegative ?? true,
            result.Interpretation,
            PerformedUtc: request.Source == ResultSource.Manual ? request.TestedUtc : null), ct);

        if (!xm.Succeeded)
        {
            return OperationResult<TestResult>.Fail(
                xm.Error
                ?? xm.Evaluation?.HardStops.Select(h => h.Message).FirstOrDefault()
                ?? "Crossmatch could not be recorded.");
        }

        return OperationResult<TestResult>.Ok(result, xm.Evaluation?.Warnings);
    }

    /// <summary>
    /// SoftBank/SafeTrace post identified antibodies to the patient record when ABID
    /// is verified. Catalog matches reuse the blood-attribute history path; unmatched
    /// anti-* tokens are stored as free-text history and surface <c>RES-ABID-UNMATCHED</c>.
    /// Historical antibodies are never removed by a later negative or different ID.
    /// When a completed workup is the identification of record, posting is skipped.
    /// </summary>
    private async Task<IReadOnlyList<RuleResult>> ApplyAntibodyIdentificationResultAsync(
        TestResult result, bool skipPost, CancellationToken ct)
    {
        if (skipPost || _testDefinitions is null || _antibodies is null)
        {
            return Array.Empty<RuleResult>();
        }

        var def = await _testDefinitions.FirstOrDefaultAsync(
            d => d.IsActive && d.Code == result.TestCode, ct);
        if (def is null
            || !def.ContributesToAntibodyHistory
            || def.ResultValueType is not (ResultValueType.FreeText or ResultValueType.Coded))
        {
            return Array.Empty<RuleResult>();
        }

        var catalogEntities = _bloodAttributes is null
            ? []
            : await _bloodAttributes.ListAsync(d => d.IsActive, ct);
        var catalog = catalogEntities
            .Select(d => new AntibodyCatalogItem(d.Id, d.Code, d.Name, d.AntibodyName))
            .ToList();
        var hits = AntibodyIdentificationParser.Resolve(result.Value, catalog);
        if (hits.Count == 0)
        {
            return Array.Empty<RuleResult>();
        }

        var posted = new List<string>();
        var postedRows = new List<AntibodyHistory>();
        var unmatched = new List<string>();

        foreach (var hit in hits)
        {
            if (hit.CatalogItem is { } item)
            {
                var attrDef = catalogEntities.First(d => d.Id == item.Id);
                var row = await ApplyPatientAntibodyResultAsync(
                    result.PatientId, attrDef, AntigenResult.Positive, result.Id, ct);
                if (row is not null)
                {
                    postedRows.Add(row);
                    posted.Add(attrDef.AntibodyName);
                }
                continue;
            }

            if (!AntibodyIdentificationParser.LooksLikeAntibodyToken(hit.Token))
            {
                continue;
            }

            var freeText = await ApplyFreeTextAntibodyResultAsync(result.PatientId, hit.Token, result.Id, ct);
            if (freeText is not null)
            {
                postedRows.Add(freeText);
                posted.Add(hit.Token);
                unmatched.Add(hit.Token);
            }
        }

        if (postedRows.Count == 0)
        {
            return Array.Empty<RuleResult>();
        }

        await _unitOfWork.SaveChangesAsync(ct);
        _audit.Record(
            AuditEventType.Antibody,
            nameof(AntibodyHistory),
            postedRows[0].Id,
            newValue: new
            {
                PatientId = result.PatientId,
                SourceResultId = result.Id,
                TestCode = result.TestCode,
                Specificities = posted,
                HistoryIds = postedRows.Select(r => r.Id).ToList()
            },
            reason: $"Identified on verified {result.TestCode}.");

        return unmatched.Count == 0
            ? Array.Empty<RuleResult>()
            : new[]
            {
                RuleResult.Warning(
                    AntibodyIdentificationParser.UnmatchedRuleCode,
                    $"Antibody identification includes specificities not in the catalog: {string.Join(", ", unmatched)}. Posted as free-text history.")
            };
    }

    private sealed record AntibodyWorkupHistoryGate(
        RuleResult? Block,
        bool SkipPost,
        IReadOnlyList<RuleResult> Warnings);

    private async Task<AntibodyWorkupHistoryGate> EvaluateAntibodyWorkupHistoryGateAsync(
        TestResult result, CancellationToken ct)
    {
        if (_antibodyWorkups is null || _testDefinitions is null)
        {
            return new AntibodyWorkupHistoryGate(null, false, []);
        }

        var def = await _testDefinitions.FirstOrDefaultAsync(
            d => d.IsActive && d.Code == result.TestCode, ct);
        if (def is null)
        {
            return new AntibodyWorkupHistoryGate(null, false, []);
        }

        var isFreeTextAbid = def.ContributesToAntibodyHistory
            && def.ResultValueType is ResultValueType.FreeText or ResultValueType.Coded;
        var isBloodAttributeAntibody = def.ResultValueType == ResultValueType.BloodAttribute
            && def.BloodAttributeScopeKind == BloodAttributeKind.Antibody;
        if (!isFreeTextAbid && !isBloodAttributeAntibody)
        {
            return new AntibodyWorkupHistoryGate(null, false, []);
        }

        var workups = await _antibodyWorkups.ListAsync(
            w => w.PatientId == result.PatientId && w.Status != AntibodyWorkupStatus.Voided, ct);

        var unusableSpecimenIds = await LoadUnusableWorkupSpecimenIdsAsync(workups, ct);
        var openInScope = workups.Any(w =>
            AntibodyIdentificationHistoryPostRule.IsOpen(w.Status)
            && AntibodyIdentificationHistoryPostRule.AppliesToOpenWorkup(
                w.SpecimenId,
                w.SourceResultId,
                result.SpecimenId,
                result.Id,
                workupSpecimenUnusable: w.SpecimenId is long specimenId
                    && unusableSpecimenIds.Contains(specimenId)));
        var completedInScope = workups
            .Where(w =>
                w.Status == AntibodyWorkupStatus.Completed
                && AntibodyIdentificationHistoryPostRule.AppliesToCompletedWorkup(
                    w.SpecimenId, w.SourceResultId, result.SpecimenId, result.Id))
            .ToList();

        var catalogEntities = _bloodAttributes is null
            ? []
            : await _bloodAttributes.ListAsync(d => d.IsActive, ct);
        IReadOnlyList<string> postedLabels;
        var wouldChangeHistory = false;
        if (isBloodAttributeAntibody)
        {
            var impact = await ResolveBloodAttributeAntibodyHistoryImpactAsync(
                result, catalogEntities, ct);
            postedLabels = impact.PositiveNames;
            wouldChangeHistory = impact.PositiveNames.Count > 0 || impact.WouldDeactivate;
        }
        else
        {
            var catalog = catalogEntities
                .Select(d => new AntibodyCatalogItem(d.Id, d.Code, d.Name, d.AntibodyName))
                .ToList();
            var hits = catalog.Count == 0
                ? Array.Empty<AntibodyIdentificationHit>()
                : AntibodyIdentificationParser.Resolve(result.Value, catalog);
            postedLabels = AntibodyIdentificationParser.PostedLabels(hits);
            if (postedLabels.Count == 0 && catalog.Count == 0)
            {
                postedLabels = AntibodyIdentificationParser.AntibodyLikeTokens(result.Value);
            }

            wouldChangeHistory = postedLabels.Count > 0;
        }

        var open = AntibodyIdentificationHistoryPostRule.EvaluateOpenWorkup(
            openInScope, wouldChangeHistory);
        if (open.Severity == RuleSeverity.HardStop)
        {
            return new AntibodyWorkupHistoryGate(open, false, []);
        }

        var identified = await LoadWorkupIdentifiedSpecificitiesAsync(
            completedInScope.Select(w => w.Id).ToList(), ct);
        var completed = AntibodyIdentificationHistoryPostRule.EvaluateCompletedWorkup(
            completedInScope.Count > 0, postedLabels, identified);
        return new AntibodyWorkupHistoryGate(
            null,
            AntibodyIdentificationHistoryPostRule.ShouldSkipFreeTextPost(completedInScope.Count > 0),
            completed.Where(r => r.Severity == RuleSeverity.Warning).ToList());
    }

    private async Task<HashSet<long>> LoadUnusableWorkupSpecimenIdsAsync(
        IReadOnlyList<AntibodyIdentificationWorkup> workups, CancellationToken ct)
    {
        var ids = workups
            .Where(w => w.SpecimenId is long)
            .Select(w => w.SpecimenId!.Value)
            .Distinct()
            .ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var now = _clock.UtcNow;
        var specimens = await _specimens.ListAsync(s => ids.Contains(s.Id), ct);
        return specimens
            .Where(s => AntibodyIdentificationWorkupScopeRule.IsPatientWideIdentificationScope(
                s.Status, s.ExpiresUtc, now))
            .Select(s => s.Id)
            .ToHashSet();
    }

    private sealed record BloodAttributeAntibodyHistoryImpact(
        IReadOnlyList<string> PositiveNames,
        bool WouldDeactivate);

    private async Task<BloodAttributeAntibodyHistoryImpact> ResolveBloodAttributeAntibodyHistoryImpactAsync(
        TestResult result,
        IReadOnlyList<BloodAttributeDefinition> catalog,
        CancellationToken ct)
    {
        if (!BloodAttributeResultValue.TryParse(result.Value, out var rows))
        {
            return new BloodAttributeAntibodyHistoryImpact([], false);
        }

        var byCode = catalog.ToDictionary(d => d.Code, StringComparer.Ordinal);
        var names = new List<string>();
        var wouldDeactivate = false;
        foreach (var row in rows)
        {
            if (!byCode.TryGetValue(row.Code, out var attrDef))
            {
                continue;
            }

            if (row.Result == AntigenResult.Positive)
            {
                names.Add(attrDef.AntibodyName);
                continue;
            }

            if (row.Result == AntigenResult.Negative
                && _antibodies is not null
                && await _antibodies.AnyAsync(
                    a => a.PatientId == result.PatientId
                        && a.BloodAttributeDefinitionId == attrDef.Id
                        && a.IsActive,
                    ct))
            {
                wouldDeactivate = true;
            }
        }

        return new BloodAttributeAntibodyHistoryImpact(names, wouldDeactivate);
    }

    private async Task<IReadOnlyList<string>> LoadWorkupIdentifiedSpecificitiesAsync(
        IReadOnlyList<long> workupIds, CancellationToken ct)
    {
        if (_antibodyFindings is null || workupIds.Count == 0)
        {
            return [];
        }

        var findings = await _antibodyFindings.ListAsync(
            f => workupIds.Contains(f.WorkupId)
                 && f.Source == AntibodyIdSource.Technologist
                 && f.Classification == AntibodyIdClassification.Identified, ct);
        return findings
            .Where(f => f.Rationale != "Superseded by a later technologist interpretation.")
            .Select(f => f.Specificity)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private async Task<AntibodyHistory> ApplyFreeTextAntibodyResultAsync(
        long patientId, string specificity, long sourceResultId, CancellationToken ct)
    {
        var existing = await _antibodies!.FirstOrDefaultAsync(
            a => a.PatientId == patientId
                 && a.BloodAttributeDefinitionId == null
                 && a.IsActive
                 && a.AntibodySpecificity == specificity, ct);
        if (existing is not null)
        {
            existing.Status = AntibodyStatus.Identified;
            existing.SourceResultId = sourceResultId;
            _antibodies.Update(existing);
            return existing;
        }

        var row = new AntibodyHistory
        {
            PatientId = patientId,
            AntibodySpecificity = specificity,
            Status = AntibodyStatus.Identified,
            IsActive = true,
            SourceResultId = sourceResultId,
            Comment = "Posted from verified antibody identification."
        };
        await _antibodies.AddAsync(row, ct);
        return row;
    }

    private async Task<bool> ApplyBloodAttributeResultAsync(
        TestResult result, CancellationToken ct, bool skipAntibodyHistory = false)
    {
        if (_testDefinitions is null || _bloodAttributes is null)
        {
            return false;
        }

        var def = await _testDefinitions.FirstOrDefaultAsync(
            d => d.IsActive && d.Code == result.TestCode, ct);
        if (def is null || def.ResultValueType != ResultValueType.BloodAttribute)
        {
            return false;
        }

        if (!BloodAttributeResultValue.TryParse(result.Value, out var rows))
        {
            return false;
        }

        var kind = def.BloodAttributeScopeKind ?? BloodAttributeKind.Antigen;
        var catalog = await _bloodAttributes.ListAsync(d => d.IsActive, ct);
        // Case-sensitive: catalog includes distinct Rh C / c (and similar) codes.
        var byCode = catalog.ToDictionary(d => d.Code, StringComparer.Ordinal);

        var updatesUnit = def.ContributesToUnitBloodAttributes;
        long? unitId = null;
        if (updatesUnit && _inventory is not null)
        {
            var unitNumber = ParseUnitNumberFromInterpretation(result.Interpretation);
            if (!string.IsNullOrWhiteSpace(unitNumber))
            {
                var units = await _inventory.SearchAsync(new InventorySearchCriteria(UnitNumber: unitNumber), ct);
                unitId = FindExactUnit(units, unitNumber)?.Id;
            }
        }

        var phenotypeChanged = false;
        foreach (var row in rows)
        {
            if (!byCode.TryGetValue(row.Code, out var attrDef))
            {
                continue;
            }

            if (updatesUnit)
            {
                if (unitId is not null && _unitBloodAttributes is not null)
                {
                    await UpsertUnitBloodAttributeAsync(unitId.Value, attrDef.Id, kind, row.Result, result.Id, ct);
                }

                continue;
            }

            if (kind == BloodAttributeKind.Antigen && _antigenProfiles is not null)
            {
                phenotypeChanged |= await UpsertAntigenProfileAsync(result.PatientId, attrDef.Id, row.Result, result.Id, ct);
            }
            else if (kind == BloodAttributeKind.Antibody && _antibodies is not null && !skipAntibodyHistory)
            {
                await ApplyPatientAntibodyResultAsync(result.PatientId, attrDef, row.Result, result.Id, ct);
            }
        }

        return phenotypeChanged;
    }

    private static BloodUnit? FindExactUnit(IReadOnlyList<BloodUnit> units, string unitNumber) =>
        units.FirstOrDefault(u => string.Equals(u.UnitNumber, unitNumber, StringComparison.OrdinalIgnoreCase));

    private static string? ParseUnitNumberFromInterpretation(string? interpretation)
    {
        if (string.IsNullOrWhiteSpace(interpretation))
        {
            return null;
        }

        const string prefix = "Unit: ";
        return interpretation.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? interpretation[prefix.Length..].Trim()
            : null;
    }

    private async Task<RuleResult?> EvaluateResultSourcedAntigenLockAsync(TestResult result, CancellationToken ct)
    {
        if (_testDefinitions is null || _bloodAttributes is null || _antigenProfiles is null)
        {
            return null;
        }

        var def = await _testDefinitions.FirstOrDefaultAsync(
            d => d.IsActive && d.Code == result.TestCode, ct);
        if (def is null
            || def.ResultValueType != ResultValueType.BloodAttribute
            || def.BloodAttributeScopeKind != BloodAttributeKind.Antigen
            || def.ContributesToUnitBloodAttributes)
        {
            return null;
        }

        if (!BloodAttributeResultValue.TryParse(result.Value, out var rows))
        {
            return null;
        }

        var catalog = await _bloodAttributes.ListAsync(d => d.IsActive, ct);
        var byCode = catalog.ToDictionary(d => d.Code, StringComparer.Ordinal);
        var hasOverride = _permissions is null
            || await _permissions.HasPermissionAsync(_currentUser.UserName, PermissionCodes.ImmunoOverride, ct);

        foreach (var row in rows)
        {
            if (!byCode.TryGetValue(row.Code, out var attrDef))
            {
                continue;
            }

            var existing = await _antigenProfiles.FirstOrDefaultAsync(
                p => p.PatientId == result.PatientId && p.BloodAttributeDefinitionId == attrDef.Id, ct);
            if (existing is null)
            {
                continue;
            }

            var gate = ImmunoAuthorizationRule.EvaluateResultSourcedAntigenChange(
                existing.SourceResultId, existing.Result, row.Result, hasOverride);
            if (gate.Severity == RuleSeverity.HardStop)
            {
                return gate;
            }
        }

        return null;
    }

    private async Task<bool> UpsertAntigenProfileAsync(
        long patientId, long attributeDefinitionId, AntigenResult resultValue, long sourceResultId, CancellationToken ct)
    {
        var existing = await _antigenProfiles!.FirstOrDefaultAsync(
            p => p.PatientId == patientId && p.BloodAttributeDefinitionId == attributeDefinitionId, ct);
        if (existing is null)
        {
            await _antigenProfiles.AddAsync(new AntigenProfile
            {
                PatientId = patientId,
                BloodAttributeDefinitionId = attributeDefinitionId,
                Result = resultValue,
                TestedUtc = _clock.UtcNow,
                TestedBy = _currentUser.UserName,
                SourceResultId = sourceResultId
            }, ct);
            return true;
        }

        var changed = existing.Result != resultValue;
        existing.Result = resultValue;
        existing.TestedUtc = _clock.UtcNow;
        existing.TestedBy = _currentUser.UserName;
        existing.SourceResultId = sourceResultId;
        _antigenProfiles.Update(existing);
        return changed;
    }

    private async Task<AntibodyHistory?> ApplyPatientAntibodyResultAsync(
        long patientId, BloodAttributeDefinition attrDef, AntigenResult resultValue, long sourceResultId, CancellationToken ct)
    {
        if (resultValue == AntigenResult.Positive)
        {
            var existing = await _antibodies!.FirstOrDefaultAsync(
                a => a.PatientId == patientId
                     && a.BloodAttributeDefinitionId == attrDef.Id
                     && a.IsActive, ct);
            if (existing is null)
            {
                var row = new AntibodyHistory
                {
                    PatientId = patientId,
                    BloodAttributeDefinitionId = attrDef.Id,
                    AntibodySpecificity = attrDef.AntibodyName,
                    Status = AntibodyStatus.Identified,
                    IsActive = true,
                    SourceResultId = sourceResultId
                };
                await _antibodies.AddAsync(row, ct);
                return row;
            }

            existing.AntibodySpecificity = attrDef.AntibodyName;
            existing.Status = AntibodyStatus.Identified;
            existing.SourceResultId = sourceResultId;
            _antibodies.Update(existing);
            return existing;
        }

        if (resultValue == AntigenResult.Negative)
        {
            var active = await _antibodies!.FirstOrDefaultAsync(
                a => a.PatientId == patientId
                     && a.BloodAttributeDefinitionId == attrDef.Id
                     && a.IsActive, ct);
            if (active is not null)
            {
                active.IsActive = false;
                active.DeactivationReason = "Negative on verified blood attribute test result.";
                active.SourceResultId = sourceResultId;
                _antibodies.Update(active);
                return active;
            }
        }

        return null;
    }

    private async Task UpsertUnitBloodAttributeAsync(
        long unitId, long attributeDefinitionId, BloodAttributeKind kind, AntigenResult resultValue, long sourceResultId, CancellationToken ct)
    {
        var existing = await _unitBloodAttributes!.FirstOrDefaultAsync(
            a => a.BloodProductId == unitId
                 && a.BloodAttributeDefinitionId == attributeDefinitionId
                 && a.AttributeKind == kind, ct);
        if (existing is null)
        {
            await _unitBloodAttributes.AddAsync(new UnitBloodAttribute
            {
                BloodProductId = unitId,
                BloodAttributeDefinitionId = attributeDefinitionId,
                AttributeKind = kind,
                Result = resultValue,
                SourceResultId = sourceResultId,
                TypingSource = UnitAttributeTypingSource.TestResult
            }, ct);
        }
        else
        {
            existing.Result = resultValue;
            existing.SourceResultId = sourceResultId;
            existing.TypingSource = UnitAttributeTypingSource.TestResult;
            _unitBloodAttributes.Update(existing);
        }
    }

    private async Task SyncOrderLineStatusAsync(long orderLineId, TestResult result, CancellationToken ct)
    {
        if (_orderLines is null || _orders is null)
        {
            return;
        }

        var line = await _orderLines.GetByIdAsync(orderLineId, ct);
        if (line is null)
        {
            return;
        }

        line.ResultStatus = result.Status switch
        {
            ResultStatus.Verified => ResultStatus.Verified,
            ResultStatus.Corrected => ResultStatus.Corrected,
            ResultStatus.Entered => ResultStatus.Entered,
            ResultStatus.PendingVerification => ResultStatus.PendingVerification,
            ResultStatus.Invalidated => ResultStatus.Pending,
            _ => ResultStatus.Pending
        };
        _orderLines.Update(line);

        var order = await _orders.GetByIdAsync(line.OrderId, ct);
        if (order is null)
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return;
        }

        var testLines = await _orderLines.ListAsync(
            l => l.OrderId == line.OrderId && l.IsActive && l.LineCategory == OrderCategory.Test, ct);
        if (testLines.Count == 0)
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return;
        }

        var lineStatuses = testLines
            .Select(l => l.Id == line.Id ? line.ResultStatus : l.ResultStatus)
            .ToList();
        order.ResultStatus = lineStatuses.All(s => s == ResultStatus.Verified)
            ? ResultStatus.Verified
            : lineStatuses.Any(s => s is ResultStatus.Entered or ResultStatus.Corrected or ResultStatus.PendingVerification or ResultStatus.Verified)
                ? ResultStatus.Entered
                : ResultStatus.Pending;
        _orders.Update(order);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<string?> RejectMergedPatientMessageAsync(long patientId, CancellationToken ct)
    {
        if (_patients is null)
        {
            return null;
        }

        var patient = await _patients.GetByIdAsync(patientId, ct);
        if (patient is null)
        {
            return null;
        }

        var clinical = PatientMergeRule.EvaluateClinicalUse(patient.Status, _policy is not null && await _policy.GetBlockInactivePatientClinicalUseAsync(ct));
        return clinical.Severity == RuleSeverity.HardStop ? clinical.Message : null;
    }

    private async Task<EvaluationResult<TestResult>?> RejectUnauthorizedVerifyAsync(CancellationToken ct)
    {
        var auth = await AuthorizeAsync(PermissionCodes.ResultVerify, ResultAuthorizationRule.EvaluateVerify, ct);
        return auth is null
            ? null
            : EvaluationResult<TestResult>.Blocked(new RuleEvaluation([auth]));
    }

    private async Task<OperationResult<TestResult>?> RejectUnauthorizedEnterAsync(CancellationToken ct)
    {
        var auth = await AuthorizeAsync(PermissionCodes.ResultEnter, ResultAuthorizationRule.EvaluateEnter, ct);
        return auth is null ? null : OperationResult<TestResult>.Fail(auth.Message);
    }

    private async Task<OperationResult<TestResult>?> RejectUnauthorizedCorrectAsync(CancellationToken ct)
    {
        var auth = await AuthorizeAsync(PermissionCodes.ResultCorrect, ResultAuthorizationRule.EvaluateCorrect, ct);
        return auth is null ? null : OperationResult<TestResult>.Fail(auth.Message);
    }

    private async Task<OperationResult<TestResult>?> RejectUnauthorizedInvalidateAsync(CancellationToken ct)
    {
        var auth = await AuthorizeAsync(PermissionCodes.ResultInvalidate, ResultAuthorizationRule.EvaluateInvalidate, ct);
        return auth is null ? null : OperationResult<TestResult>.Fail(auth.Message);
    }

    private async Task<RuleResult?> AuthorizeAsync(
        string permissionCode,
        Func<bool, RuleResult> evaluate,
        CancellationToken ct)
    {
        if (_permissions is null)
        {
            return null;
        }

        var allowed = await _permissions.HasPermissionAsync(_currentUser.UserName, permissionCode, ct);
        var auth = evaluate(allowed);
        return auth.Severity == RuleSeverity.HardStop ? auth : null;
    }

    private async Task<bool> IsAntibodyScreenResultAsync(TestResult result, CancellationToken ct)
    {
        if (string.Equals(result.TestCode, AntibodyScreenCompatLoader.AntibodyScreenTestCode, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (_testDefinitions is null || string.IsNullOrWhiteSpace(result.TestCode))
        {
            return false;
        }

        var code = result.TestCode.Trim().ToUpperInvariant();
        var def = await _testDefinitions.FirstOrDefaultAsync(t => t.Code == code, ct);
        return def?.Category == TestCategory.AntibodyScreen;
    }
}
