using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Immunohematology;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Application.Specimens;

/// <summary>
/// Specimen accessioning, receipt, acceptance, metadata edit, and rejection.
/// In-lab accession still accepts immediately. Collection without acceptance
/// leaves Collected until Receive then Accept. Expiration is computed from the
/// specimen-type catalog offset, then shortened to the 72-hour alloimmunization
/// window when recent transfusion or pregnancy risk applies.
/// </summary>
public sealed class SpecimenService
{
    /// <summary>Default specimen validity window when no facility policy is registered.</summary>
    public const int DefaultValidityHours = SpecimenValidityPolicy.DefaultStandardHours;

    private readonly IRepository<Encounter>? _encounters;
    private readonly IRepository<Specimen> _specimens;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<SpecimenTypeDefinition> _specimenTypes;
    private readonly IRepository<TransfusionEvent>? _transfusions;
    private readonly IRepository<SpecimenRejection>? _rejections;
    private readonly FacilityPolicyService? _policy;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly IAuditWriter? _audit;
    private readonly ICurrentUser? _currentUser;
    private readonly IPermissionEvaluator? _permissions;
    private readonly IRepository<AntibodyIdentificationWorkup>? _antibodyWorkups;
    private readonly IRepository<AntibodyIdentificationFinding>? _antibodyFindings;
    private readonly IRepository<ExceptionDefinition>? _exceptionDefinitions;
    private readonly IRepository<Override>? _overrides;
    private readonly IRepository<TestResult>? _results;
    private readonly IRepository<Allocation>? _allocations;
    private readonly IRepository<OrderSpecimen>? _orderSpecimens;
    private readonly IRepository<Order>? _orders;
    private readonly IRepository<BloodUnit>? _units;
    private readonly IRepository<SpecimenRejectionReason>? _rejectionReasons;
    private readonly ISpecimenRejectionPublisher? _rejectionNotices;
    private readonly AntibodyScreenCompatLoader? _antibodyScreen;

    public SpecimenService(
        IRepository<Specimen> specimens,
        IRepository<Patient> patients,
        IRepository<SpecimenTypeDefinition> specimenTypes,
        IUnitOfWork unitOfWork,
        IClock clock,
        IRepository<TransfusionEvent>? transfusions = null,
        FacilityPolicyService? policy = null,
        IAuditWriter? audit = null,
        ICurrentUser? currentUser = null,
        IPermissionEvaluator? permissions = null,
        IRepository<AntibodyIdentificationWorkup>? antibodyWorkups = null,
        IRepository<AntibodyIdentificationFinding>? antibodyFindings = null,
        IRepository<ExceptionDefinition>? exceptionDefinitions = null,
        IRepository<Override>? overrides = null,
        AntibodyScreenCompatLoader? antibodyScreen = null,
        IRepository<SpecimenRejection>? rejections = null,
        IRepository<TestResult>? results = null,
        IRepository<Allocation>? allocations = null,
        IRepository<BloodUnit>? units = null,
        IRepository<SpecimenRejectionReason>? rejectionReasons = null,
        IRepository<OrderSpecimen>? orderSpecimens = null,
        IRepository<Order>? orders = null,
        ISpecimenRejectionPublisher? rejectionNotices = null,
        IRepository<Encounter>? encounters = null)
    {
        _rejections = rejections;
        _encounters = encounters;
        _rejectionNotices = rejectionNotices;
        _orderSpecimens = orderSpecimens;
        _orders = orders;
        _specimens = specimens;
        _patients = patients;
        _specimenTypes = specimenTypes;
        _transfusions = transfusions;
        _policy = policy;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _audit = audit;
        _currentUser = currentUser;
        _permissions = permissions;
        _antibodyWorkups = antibodyWorkups;
        _antibodyFindings = antibodyFindings;
        _exceptionDefinitions = exceptionDefinitions;
        _results = results;
        _allocations = allocations;
        _units = units;
        _rejectionReasons = rejectionReasons;
        _overrides = overrides;
        _antibodyScreen = antibodyScreen;
    }

    public async Task<SpecimenDto?> GetAsync(long id, CancellationToken ct = default)
    {
        var specimen = await _specimens.GetByIdAsync(id, ct);
        return specimen is null ? null : await MapAsync(specimen, ct);
    }

    /// <summary>
    /// Finds a specimen by its accession number (unique), ignoring case and surrounding spaces,
    /// so screens can ask for the number staff read off the tube instead of an internal id.
    /// </summary>
    public async Task<SpecimenDto?> GetByAccessionAsync(string accessionNumber, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(accessionNumber))
        {
            return null;
        }

        var wanted = accessionNumber.Trim().ToUpper();
        var matches = await _specimens.ListAsync(s => s.AccessionNumber.ToUpper() == wanted, ct);
        return matches.Count == 1 ? await MapAsync(matches[0], ct) : null;
    }

    public async Task<IReadOnlyList<SpecimenDto>> GetByPatientAsync(long patientId, CancellationToken ct = default)
    {
        var specimens = await _specimens.ListAsync(s => s.PatientId == patientId, ct);
        var descriptions = await LoadActiveDescriptionMapAsync(ct);
        var completed = _antibodyScreen is null
            ? []
            : await _antibodyScreen.ListCompletedTypeAndScreenSpecimenIdsAsync(patientId, _clock.UtcNow, ct);
        return specimens
            .OrderByDescending(s => s.CollectedUtc)
            .Select(s => SpecimenDto.From(
                s,
                ResolveDescription(s.SpecimenType, descriptions),
                completed.Contains(s.Id)))
            .ToList();
    }

    public async Task<OperationResult<Specimen>> AccessionAsync(AccessionSpecimenRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var denied = await RejectUnauthorizedAsync(
            PermissionCodes.SpecimenAccession, SpecimenAuthorizationRule.EvaluateAccession, ct);
        if (denied is not null)
        {
            return denied;
        }

        if (string.IsNullOrWhiteSpace(request.AccessionNumber))
        {
            return OperationResult<Specimen>.Fail("Accession number is required.");
        }

        var typeCode = request.SpecimenType?.Trim().ToUpperInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(typeCode))
        {
            return OperationResult<Specimen>.Fail("Specimen type is required.");
        }

        var typeDef = await _specimenTypes.FirstOrDefaultAsync(
            t => t.IsActive && !t.IsDraft && t.Code == typeCode, ct);
        if (typeDef is null)
        {
            return OperationResult<Specimen>.Fail($"Specimen type '{typeCode}' is not in the active catalog.");
        }

        if (request.CollectedUtc > _clock.UtcNow)
        {
            return OperationResult<Specimen>.Fail("Collection date/time cannot be in the future.");
        }

        if (await _patients.GetByIdAsync(request.PatientId, ct) is not { } patient)
        {
            return OperationResult<Specimen>.Fail("Patient not found.");
        }

        var clinical = PatientMergeRule.EvaluateClinicalUse(patient.Status, _policy is not null && await _policy.GetBlockInactivePatientClinicalUseAsync(ct));
        if (clinical.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Specimen>.Fail(clinical.Message);
        }

        if (await _specimens.AnyAsync(s => s.AccessionNumber == request.AccessionNumber, ct))
        {
            return OperationResult<Specimen>.Fail($"Accession number '{request.AccessionNumber}' already exists.");
        }

        // The identifiers come from the tube label. Without a policy service (unit tests) the record is used, as before.
        var prefill = _policy is null || await _policy.GetPrefillPatientIdentifiersAsync(ct);
        var label = SpecimenLabelIdentityRule.Evaluate(request.Identifier1Value, request.Identifier2Value, prefill);
        if (label.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Specimen>.Fail($"{label.Code}: {label.Message}");
        }

        var id1Type = request.Identifier1Type ?? IdentityTokenType.MedicalRecordNumber;
        var id1Value = string.IsNullOrWhiteSpace(request.Identifier1Value) ? patient.MedicalRecordNumber : request.Identifier1Value;
        var id2Type = request.Identifier2Type ?? IdentityTokenType.DateOfBirth;
        var id2Value = string.IsNullOrWhiteSpace(request.Identifier2Value)
            ? patient.DateOfBirth.ToString("yyyy-MM-dd")
            : request.Identifier2Value;

        var identity = PatientIdentityMatchRule.Evaluate(
            patient.MedicalRecordNumber,
            patient.DateOfBirth,
            patient.LastName,
            patient.FirstName,
            new PatientIdentityMatchRule.IdentityToken(id1Type, id1Value),
            new PatientIdentityMatchRule.IdentityToken(id2Type, id2Value));
        if (identity.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Specimen>.Fail(identity.Message);
        }

        var (visitId, visitError) = await ResolveVisitAsync(patient.Id, request.EncounterId, ct);
        if (visitError is not null)
        {
            return OperationResult<Specimen>.Fail(visitError);
        }

        var expiresUtc = await ComputeExpiresUtcAsync(
            request.CollectedUtc, typeDef, patient, request.ValidityHours, ct);
        // OCD-074: an infant's specimen collected during a visit stays valid for the admission.
        DateTime? neonatalStandard = null;
        if (request.ValidityHours is not > 0 && await NeonatalAdmissionExpiresAsync(patient, visitId, request.CollectedUtc, expiresUtc, ct) is { } admission)
        {
            neonatalStandard = expiresUtc;
            expiresUtc = admission;
        }

        var acceptNow = request.AcceptImmediately;
        if (acceptNow)
        {
            var collector = SpecimenCollectorRule.EvaluateAccept(request.Collector, await CollectorRequiredAsync(ct));
            if (collector.Severity == RuleSeverity.HardStop)
            {
                return OperationResult<Specimen>.Fail($"{collector.Code}: {collector.Message}");
            }
        }

        var specimen = new Specimen
        {
            AccessionNumber = request.AccessionNumber,
            PatientId = request.PatientId,
            EncounterId = visitId,
            SpecimenType = typeCode,
            Barcode = request.Barcode,
            CollectedUtc = request.CollectedUtc,
            ReceivedUtc = acceptNow ? _clock.UtcNow : null,
            ExpiresUtc = expiresUtc,
            NeonatalStandardExpiresUtc = neonatalStandard,
            DrawLocation = request.DrawLocation,
            Collector = string.IsNullOrWhiteSpace(request.Collector) ? null : request.Collector.Trim(),
            Identifier1Type = id1Type,
            Identifier1Value = id1Value,
            Identifier2Type = id2Type,
            Identifier2Value = id2Value,
            Status = acceptNow ? SpecimenStatus.Accepted : SpecimenStatus.Collected,
            Comment = NormalizeComment(request.Comment)
        };

        await _specimens.AddAsync(specimen, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        _audit?.Record(
            AuditEventType.Specimen,
            nameof(Specimen),
            specimen.Id,
            newValue: new { specimen.AccessionNumber, specimen.SpecimenType, specimen.CollectedUtc, specimen.ExpiresUtc, specimen.Status, specimen.Collector, specimen.DrawLocation, specimen.NeonatalStandardExpiresUtc },
            reason: (acceptNow ? "Specimen accessioned." : "Specimen collected; awaiting receipt.")
                + (neonatalStandard is null ? string.Empty : " Infant: valid for the admission (OCD-074)."));
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Specimen>.Ok(specimen);
    }

    /// <summary>
    /// Updates collection metadata on an accepted specimen. Accession number, type,
    /// patient, identity tokens, barcode, and status are immutable here. Use
    /// <see cref="RelabelAsync"/> to change the barcode with a required reason.
    /// </summary>
    /// <summary>
    /// The policy expiration the save uses (<see cref="ComputeExpiresUtcAsync"/>), so a form can show it and decide
    /// whether an override is needed without recomputing the policy itself.
    /// </summary>
    public async Task<OperationResult<SpecimenExpirationPreviewDto>> PreviewExpirationAsync(
        long patientId, string? specimenType, DateTime collectedUtc, CancellationToken ct = default, int? validityHours = null)
    {
        var patient = await _patients.GetByIdAsync(patientId, ct);
        if (patient is null)
        {
            return OperationResult<SpecimenExpirationPreviewDto>.Fail("Patient not found.");
        }

        var code = specimenType?.Trim();
        var typeDef = string.IsNullOrEmpty(code)
            ? null
            : await _specimenTypes.FirstOrDefaultAsync(t => t.IsActive && !t.IsDraft && t.Code == code, ct);
        var collected = DateTime.SpecifyKind(collectedUtc, DateTimeKind.Utc);
        var hours = validityHours is > 0 ? validityHours : null;
        var withRisk = await ComputeExpiresUtcAsync(collected, typeDef, patient, hours, ct);
        var catalogOnly = await ComputeExpiresUtcAsync(collected, typeDef, null, hours, ct);
        return OperationResult<SpecimenExpirationPreviewDto>.Ok(
            new SpecimenExpirationPreviewDto(withRisk, withRisk < catalogOnly));
    }

    public async Task<OperationResult<Specimen>> UpdateAsync(long specimenId, UpdateSpecimenRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var denied = await RejectUnauthorizedAsync(
            PermissionCodes.SpecimenEdit, SpecimenAuthorizationRule.EvaluateEdit, ct);
        if (denied is not null)
        {
            return denied;
        }

        var specimen = await _specimens.GetByIdAsync(specimenId, ct);
        if (specimen is null)
        {
            return OperationResult<Specimen>.Fail("Specimen not found.");
        }

        // An expired tube still in storage may have its expiration extended by the medical director (facility policy).
        var reopeningExpired = specimen.Status == SpecimenStatus.Expired && specimen.DiscardedUtc is null;
        if (specimen.Status is not SpecimenStatus.Accepted && !reopeningExpired)
        {
            return OperationResult<Specimen>.Fail($"A specimen with status {specimen.Status} cannot be edited.");
        }

        if (request.CollectedUtc > _clock.UtcNow)
        {
            return OperationResult<Specimen>.Fail("Collection date/time cannot be in the future.");
        }

        var requestedBarcode = string.IsNullOrWhiteSpace(request.Barcode) ? null : request.Barcode.Trim();
        var currentBarcode = string.IsNullOrWhiteSpace(specimen.Barcode) ? null : specimen.Barcode.Trim();
        if (!string.Equals(requestedBarcode, currentBarcode, StringComparison.Ordinal))
        {
            return OperationResult<Specimen>.Fail(
                "Barcode changes require Relabel with a reason. Collection metadata edit does not change the barcode.");
        }

        var patient = await _patients.GetByIdAsync(specimen.PatientId, ct);
        var typeDef = await _specimenTypes.FirstOrDefaultAsync(
            t => t.IsActive && !t.IsDraft && t.Code == specimen.SpecimenType, ct);
        var policyExpires = await ComputeExpiresUtcAsync(
            request.CollectedUtc, typeDef, patient, request.ValidityHours, ct);
        var nextExpires = request.ExpiresUtc ?? policyExpires;
        if (nextExpires < request.CollectedUtc)
        {
            return OperationResult<Specimen>.Fail("Expiration cannot be before collection.");
        }

        var collectionChanged = specimen.CollectedUtc != request.CollectedUtc;
        var overrideNeeded = request.ExpiresUtc is DateTime requested
            && SpecimenExpirationOverrideRule.NeedsOverride(policyExpires, requested, specimen.ExpiresUtc, collectionChanged);
        var expirationRule = overrideNeeded
            ? SpecimenExpirationOverrideRule.Evaluate(policyExpires, request.ExpiresUtc!.Value, overrideAuthorized: false)
            : RuleResult.Pass(SpecimenExpirationOverrideRule.Code);
        var extending = overrideNeeded && SpecimenExpirationOverrideRule.IsExtension(policyExpires, request.ExpiresUtc!.Value);
        if (extending)
        {
            // Facility policy Medical director may extend tube expiration (default on): off, an extension is refused.
            expirationRule = SpecimenExpirationOverrideRule.EvaluateExtension(
                _policy is null || await _policy.GetAllowSpecimenExpirationExtensionAsync(ct));
            if (expirationRule.Severity == RuleSeverity.HardStop)
            {
                return OperationResult<Specimen>.Fail(expirationRule.Message);
            }
        }

        if (reopeningExpired && (!extending || collectionChanged || nextExpires <= _clock.UtcNow))
        {
            return OperationResult<Specimen>.Fail(
                "An expired tube can only have its expiration extended to a later time, approved by the medical director; collection cannot be changed.");
        }
        if (overrideNeeded)
        {
            var blocked = await EvaluateExpirationOverrideAccessAsync(request, expirationRule, ct);
            if (blocked is not null)
            {
                return blocked;
            }
        }

        var previous = new
        {
            specimen.CollectedUtc,
            specimen.Barcode,
            specimen.DrawLocation,
            specimen.Collector,
            specimen.ExpiresUtc,
            specimen.Comment
        };

        var validityChanged = specimen.CollectedUtc != request.CollectedUtc
            || specimen.ExpiresUtc != nextExpires;

        specimen.CollectedUtc = request.CollectedUtc;
        specimen.DrawLocation = string.IsNullOrWhiteSpace(request.DrawLocation) ? null : request.DrawLocation.Trim();
        specimen.Collector = string.IsNullOrWhiteSpace(request.Collector) ? null : request.Collector.Trim();
        specimen.ExpiresUtc = nextExpires;
        specimen.Comment = NormalizeComment(request.Comment);
        var previousStatus = specimen.Status;
        if (reopeningExpired)
        {
            // Accepted again before testing, so the acceptance checks run on the extended tube.
            specimen.Status = specimen.ReceivedUtc is null ? SpecimenStatus.Collected : SpecimenStatus.Received;
        }

        if (overrideNeeded && _overrides is not null)
        {
            await _overrides.AddAsync(new Override
            {
                Action = OverrideAction.WarningOverride,
                ContextType = nameof(Specimen),
                ContextId = specimen.Id,
                RuleCode = SpecimenExpirationOverrideRule.Code,
                Reason = request.OverrideReason!.Trim(),
                AuthorizedBy = request.AuthorizedBy!.Trim(),
                OverriddenUtc = _clock.UtcNow
            }, ct);
        }

        _specimens.Update(specimen);
        _audit?.Record(
            AuditEventType.Specimen,
            nameof(Specimen),
            specimen.Id,
            oldValue: previous,
            newValue: new
            {
                specimen.CollectedUtc,
                specimen.Barcode,
                specimen.DrawLocation,
                specimen.Collector,
                specimen.ExpiresUtc,
                specimen.Comment,
                RuleCode = overrideNeeded ? SpecimenExpirationOverrideRule.Code : null,
                OverrideReason = overrideNeeded ? request.OverrideReason : null,
                ExtendedBy = extending ? request.AuthorizedBy : null,
                Status = specimen.Status != previousStatus ? specimen.Status.ToString() : null
            },
            reason: extending
                ? $"Specimen expiration extended past the policy window, approved by {request.AuthorizedBy!.Trim()} ({SpecimenExpirationOverrideRule.Code}){(reopeningExpired ? $"; the expired tube is {specimen.Status} again and is accepted before testing" : string.Empty)}."
                : overrideNeeded
                ? $"Specimen metadata updated with {SpecimenExpirationOverrideRule.Code}."
                : "Specimen metadata updated.");
        await _unitOfWork.SaveChangesAsync(ct);

        var warnings = new List<RuleResult>();
        if (validityChanged)
        {
            warnings.AddRange(await WarnAndWithdrawOpenWorkupAsync(
                specimen.Id,
                AntibodyIdentificationHistoryPostRule.EvaluateSpecimenEditedOpenWorkup,
                "Linked specimen collection or expiration changed while an antibody-identification workup was open. Interpretation and supervisor review must be repeated against the current specimen validity. This does not identify antibodies.",
                ct));
        }

        return OperationResult<Specimen>.Ok(specimen, warnings);
    }

    /// <summary>
    /// Changes the specimen barcode with a required reason. Accession number stays
    /// immutable. Does not change collection time, expiration, or status.
    /// </summary>
    public async Task<OperationResult<Specimen>> RelabelAsync(
        long specimenId,
        RelabelSpecimenRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var denied = await RejectUnauthorizedAsync(
            PermissionCodes.SpecimenEdit, SpecimenAuthorizationRule.EvaluateEdit, ct);
        if (denied is not null)
        {
            return denied;
        }

        var specimen = await _specimens.GetByIdAsync(specimenId, ct);
        if (specimen is null)
        {
            return OperationResult<Specimen>.Fail("Specimen not found.");
        }

        var status = SpecimenRelabelRule.EvaluateStatus(specimen.Status);
        if (status.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Specimen>.Fail(status.Message);
        }

        var barcodeRule = SpecimenRelabelRule.EvaluateBarcode(request.Barcode);
        if (barcodeRule.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Specimen>.Fail(barcodeRule.Message);
        }

        var reasonRule = SpecimenRelabelRule.EvaluateReason(request.Reason);
        if (reasonRule.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Specimen>.Fail(reasonRule.Message);
        }

        var nextBarcode = request.Barcode.Trim();
        var change = SpecimenRelabelRule.EvaluateChange(specimen.Barcode, nextBarcode);
        if (change.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Specimen>.Fail(change.Message);
        }

        if (await _specimens.AnyAsync(
                s => s.Id != specimenId
                     && s.Barcode != null
                     && s.Barcode == nextBarcode, ct))
        {
            return OperationResult<Specimen>.Fail($"Barcode '{nextBarcode}' is already assigned to another specimen.");
        }

        var previous = specimen.Barcode;
        specimen.Barcode = nextBarcode;
        _specimens.Update(specimen);
        _audit?.Record(
            AuditEventType.Specimen,
            nameof(Specimen),
            specimen.Id,
            oldValue: new { Barcode = previous },
            newValue: new { Barcode = specimen.Barcode },
            reason: $"Specimen relabeled: {request.Reason.Trim()}");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Specimen>.Ok(specimen);
    }

    /// <summary>
    /// Rejects with a coded reason from the catalog (and a comment when the code requires one). Without the catalog
    /// (unit tests that construct the service directly) the code is stored as the reason text.
    /// </summary>
    public async Task<OperationResult<Specimen>> RejectAsync(
        long specimenId, string reasonCode, CancellationToken ct = default) =>
        await RejectAsync(specimenId, reasonCode, null, ct);

    public async Task<OperationResult<Specimen>> RejectAsync(
        long specimenId, string? reasonCode, string? comment, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reasonCode))
        {
            if (_rejectionReasons is not null)
            {
                var blank = SpecimenRejectionReasonRule.Evaluate(reasonCode, null, comment);
                return OperationResult<Specimen>.Fail($"{blank.Code}: {blank.Message}");
            }

            return OperationResult<Specimen>.Fail("A reason is required to reject a specimen.");
        }

        string reason;
        string? storedCode = null;
        if (_rejectionReasons is not null)
        {
            var code = reasonCode.Trim().ToUpperInvariant();
            var catalog = await _rejectionReasons.FirstOrDefaultAsync(r => r.Code == code, ct);
            var coded = SpecimenRejectionReasonRule.Evaluate(code, catalog, comment);
            if (coded.Severity == RuleSeverity.HardStop)
            {
                return OperationResult<Specimen>.Fail($"{coded.Code}: {coded.Message}");
            }

            reason = SpecimenRejectionReasonRule.StoredText(catalog!, comment);
            storedCode = catalog!.Code;
        }
        else
        {
            reason = string.IsNullOrWhiteSpace(comment) ? reasonCode.Trim() : $"{reasonCode.Trim()}: {comment.Trim()}";
        }

        var denied = await RejectUnauthorizedAsync(
            PermissionCodes.SpecimenReject, SpecimenAuthorizationRule.EvaluateReject, ct);
        if (denied is not null)
        {
            return denied;
        }

        var specimen = await _specimens.GetByIdAsync(specimenId, ct);
        if (specimen is null)
        {
            return OperationResult<Specimen>.Fail("Specimen not found.");
        }

        if (specimen.Status is SpecimenStatus.Rejected or SpecimenStatus.Cancelled or SpecimenStatus.Expired)
        {
            return OperationResult<Specimen>.Fail($"A specimen with status {specimen.Status} cannot be rejected.");
        }

        if (_results is not null)
        {
            var active = (await _results.ListAsync(
                    r => r.SpecimenId == specimen.Id && r.SupersededByResultId == null && r.Status != ResultStatus.Invalidated, ct))
                .Select(r => r.TestCode)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var withResults = DerivedFromSourceRule.EvaluateReject(active);
            if (withResults.Severity == RuleSeverity.HardStop)
            {
                return OperationResult<Specimen>.Fail($"{withResults.Code}: {withResults.Message}");
            }
        }

        var previousStatus = specimen.Status;
        specimen.Status = SpecimenStatus.Rejected;
        specimen.RejectionReason = reason;
        specimen.RejectionReasonCode = storedCode;
        specimen.RejectedUtc = _clock.UtcNow;
        specimen.RejectedBy = string.IsNullOrWhiteSpace(_currentUser?.UserName) ? null : _currentUser.UserName;
        _specimens.Update(specimen);
        if (_rejections is not null)
        {
            await _rejections.AddAsync(new SpecimenRejection
            {
                PatientId = specimen.PatientId,
                SpecimenId = specimen.Id,
                Reason = specimen.RejectionReason,
                RejectedUtc = _clock.UtcNow,
                RejectedBy = _currentUser?.UserName ?? "system"
            }, ct);
        }
        _audit?.Record(
            AuditEventType.Specimen,
            nameof(Specimen),
            specimen.Id,
            oldValue: new { Status = previousStatus },
            newValue: new { specimen.Status, specimen.RejectionReason, specimen.RejectionReasonCode, specimen.RejectedUtc },
            reason: reason.Trim());
        await _unitOfWork.SaveChangesAsync(ct);

        var warnings = (await WarnAndWithdrawOpenWorkupAsync(
            specimen.Id,
            AntibodyIdentificationHistoryPostRule.EvaluateSpecimenRejectedOpenWorkup,
            "Linked specimen was rejected while an antibody-identification workup was open. Interpretation and supervisor review must be repeated, or the workup voided, before completing. This does not identify antibodies.",
            ct)).ToList();

        // Open orders on this tube now wait for a new specimen: name them, so recollection is asked for.
        if (_orderSpecimens is not null && _orders is not null)
        {
            var orderIds = (await _orderSpecimens.ListAsync(
                    os => os.SpecimenId == specimen.Id && os.UnlinkedUtc == null, ct))
                .Select(os => os.OrderId)
                .Distinct()
                .ToList();
            var waiting = orderIds.Count == 0
                ? []
                : (await _orders.ListAsync(o => orderIds.Contains(o.Id), ct))
                    .Where(o => o.Status is not (OrderStatus.Completed or OrderStatus.Cancelled or OrderStatus.Discontinued))
                    .Select(o => o.OrderNumber)
                    .Order(StringComparer.OrdinalIgnoreCase)
                    .ToList();
            if (waiting.Count > 0)
            {
                warnings.Add(SpecimenRecollectionRule.OrdersWaiting(waiting));
            }
        }

        // OCD-062: the EHR is told the tests on this tube will have no result. A failure never undoes the rejection.
        if (_rejectionNotices is not null)
        {
            try
            {
                await _rejectionNotices.PublishSpecimenRejectedAsync(specimen.Id, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                warnings.Add(SpecimenRecollectionRule.EhrNotSent(specimen.AccessionNumber));
            }
        }

        // Reservations made on this specimen are not released automatically; the bench decides, but is told.
        if (_allocations is not null)
        {
            var reserved = await _allocations.ListAsync(
                a => a.SpecimenId == specimen.Id && a.Status == AllocationStatus.Reserved, ct);
            if (reserved.Count > 0)
            {
                var unitIds = reserved.Select(a => a.BloodProductId).ToList();
                var numbers = _units is null
                    ? unitIds.Select(id => $"unit {id}").ToList()
                    : (await _units.ListAsync(u => unitIds.Contains(u.Id), ct)).Select(u => u.UnitNumber).OrderBy(n => n).ToList();
                warnings.Add(DerivedFromSourceRule.ReservedUnits(numbers));
            }
        }

        return OperationResult<Specimen>.Ok(specimen, warnings);
    }

    public async Task<IReadOnlyList<PendingSpecimenWorkItemDto>> ListPendingReceiptAsync(CancellationToken ct = default)
    {
        var specimens = await _specimens.ListAsync(
            s => s.Status == SpecimenStatus.Collected || s.Status == SpecimenStatus.Received, ct);
        var patientIds = specimens.Select(s => s.PatientId).Distinct().ToList();
        var patients = patientIds.Count == 0
            ? new Dictionary<long, Patient>()
            : (await _patients.ListAsync(p => patientIds.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        var now = _clock.UtcNow;
        return specimens
            .OrderBy(s => s.CollectedUtc)
            .ThenBy(s => s.AccessionNumber, StringComparer.OrdinalIgnoreCase)
            .Select(s =>
            {
                patients.TryGetValue(s.PatientId, out var patient);
                return PendingSpecimenWorkItemDto.From(s, patient, now);
            })
            .ToList();
    }

    public async Task<OperationResult<Specimen>> ReceiveAsync(long specimenId, CancellationToken ct = default)
    {
        var denied = await RejectUnauthorizedAsync(
            PermissionCodes.SpecimenAccession, SpecimenAuthorizationRule.EvaluateAccession, ct);
        if (denied is not null)
        {
            return denied;
        }

        // OCD-056: the facility may require the tube in hand to be scanned.
        var listReceipt = SpecimenReceiptScanRule.EvaluateListReceipt(await ScanRequiredAsync(ct));
        if (listReceipt.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Specimen>.Fail($"{listReceipt.Code}: {listReceipt.Message}");
        }

        var specimen = await _specimens.GetByIdAsync(specimenId, ct);
        if (specimen is null)
        {
            return OperationResult<Specimen>.Fail("Specimen not found.");
        }

        return await ReceiveCoreAsync(specimen, "Selected from the worklist", nameTheTube: false, ct);
    }

    /// <summary>
    /// Receives the tube in hand by its scanned accession number or label barcode, so the specimen received is the
    /// one scanned, not a row picked from a list. Recorded as received by scan.
    /// </summary>
    public async Task<OperationResult<Specimen>> ReceiveByScanAsync(string? scan, CancellationToken ct = default)
    {
        var denied = await RejectUnauthorizedAsync(
            PermissionCodes.SpecimenAccession, SpecimenAuthorizationRule.EvaluateAccession, ct);
        if (denied is not null)
        {
            return denied;
        }

        var (found, error) = await FindByScanAsync(scan, ct);
        return found is null
            ? OperationResult<Specimen>.Fail(error!)
            : await ReceiveCoreAsync(found, "Scanned tube", nameTheTube: true, ct);
    }

    /// <summary>Accepts the received tube in hand by its scanned accession number or label barcode.</summary>
    public async Task<OperationResult<Specimen>> AcceptByScanAsync(string? scan, CancellationToken ct = default)
    {
        var denied = await RejectUnauthorizedAsync(
            PermissionCodes.SpecimenAccession, SpecimenAuthorizationRule.EvaluateAccession, ct);
        if (denied is not null)
        {
            return denied;
        }

        var (found, error) = await FindByScanAsync(scan, ct);
        return found is null
            ? OperationResult<Specimen>.Fail(error!)
            : await AcceptCoreAsync(found, "Scanned tube", nameTheTube: true, ct);
    }

    /// <summary>The one specimen whose accession or label barcode is the scan, or a plain refusal.</summary>
    private async Task<(Specimen? Specimen, string? Error)> FindByScanAsync(string? scan, CancellationToken ct)
    {
        var normalized = SpecimenReceiptScanRule.Normalize(scan);
        if (normalized.Length == 0)
        {
            var empty = SpecimenReceiptScanRule.NotFound(normalized);
            return (null, $"{empty.Code}: {empty.Message}");
        }

        var candidates = (await _specimens.ListAsync(
                s => s.AccessionNumber.ToUpper() == normalized || (s.Barcode != null && s.Barcode.ToUpper() == normalized), ct))
            .Where(s => SpecimenReceiptScanRule.Matches(normalized, s.AccessionNumber, s.Barcode))
            .ToList();
        if (candidates.Count == 1)
        {
            // Load by id so an instance this unit of work already tracks is the one changed.
            return (await _specimens.GetByIdAsync(candidates[0].Id, ct) ?? candidates[0], null);
        }

        var miss = candidates.Count == 0
            ? SpecimenReceiptScanRule.NotFound(normalized)
            : SpecimenReceiptScanRule.Ambiguous(normalized, await ScanRequiredAsync(ct));
        return (null, $"{miss.Code}: {miss.Message}");
    }

    /// <summary>
    /// The visit a new tube belongs to: the one named, which must be this patient's and not cancelled; otherwise the
    /// patient's open visit (active, not discharged) when there is exactly one. With several open visits none is guessed.
    /// </summary>
    private async Task<(long? VisitId, string? Error)> ResolveVisitAsync(long patientId, long? requested, CancellationToken ct)
    {
        if (_encounters is null)
        {
            return (requested is > 0 ? requested : null, null);
        }

        if (requested is > 0)
        {
            var visit = await _encounters.GetByIdAsync(requested.Value, ct);
            if (visit is null || visit.PatientId != patientId)
            {
                return (null, "That visit is not this patient's. Choose one of the patient's visits.");
            }

            return visit.Status == EncounterStatus.Cancelled
                ? (null, $"Visit {visit.VisitNumber} is cancelled. Choose an open visit.")
                : (visit.Id, null);
        }

        var open = await _encounters.ListAsync(e => e.PatientId == patientId && e.Status == EncounterStatus.Active && e.DischargeUtc == null, ct);
        return (open.Count == 1 ? open[0].Id : null, null);
    }

    private async Task<bool> CollectorRequiredAsync(CancellationToken ct) =>
        _policy is not null && await _policy.GetRequireSpecimenCollectorAsync(ct);

    private async Task<bool> ScanRequiredAsync(CancellationToken ct) =>
        _policy is not null && await _policy.GetRequireSpecimenReceiptByScanAsync(ct);

    // A scan does not show which row it matched, so its refusal names the tube.
    private async Task<OperationResult<Specimen>> ReceiveCoreAsync(Specimen specimen, string method, bool nameTheTube, CancellationToken ct)
    {
        var gate = SpecimenReceiptRule.EvaluateReceive(specimen.Status, specimen.ExpiresUtc, _clock.UtcNow);
        if (gate.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Specimen>.Fail(nameTheTube ? $"{specimen.AccessionNumber}: {gate.Message}" : gate.Message);
        }

        var previous = new { specimen.Status, specimen.ReceivedUtc };
        specimen.Status = SpecimenStatus.Received;
        specimen.ReceivedUtc = _clock.UtcNow;
        _specimens.Update(specimen);
        _audit?.Record(
            AuditEventType.Specimen,
            nameof(Specimen),
            specimen.Id,
            oldValue: previous,
            newValue: new { specimen.Status, specimen.ReceivedUtc, ReceiptMethod = method },
            reason: "Specimen received in the blood bank.");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Specimen>.Ok(specimen);
    }

    /// <summary>
    /// Records who collected a tube that is collected or received but not yet accepted, so it can be accepted where the
    /// facility requires the collector (OCD-064). An accepted tube is changed through the specimen edit instead. Audited.
    /// </summary>
    public async Task<OperationResult<Specimen>> RecordCollectorAsync(long specimenId, string? collector, CancellationToken ct = default)
    {
        var denied = await RejectUnauthorizedAsync(
            PermissionCodes.SpecimenAccession, SpecimenAuthorizationRule.EvaluateAccession, ct);
        if (denied is not null)
        {
            return denied;
        }

        var name = collector?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            return OperationResult<Specimen>.Fail("Enter who collected the tube, as shown on the label.");
        }

        if (name.Length > 100)
        {
            return OperationResult<Specimen>.Fail("The collector cannot exceed 100 characters.");
        }

        var specimen = await _specimens.GetByIdAsync(specimenId, ct);
        if (specimen is null)
        {
            return OperationResult<Specimen>.Fail("Specimen not found.");
        }

        if (specimen.Status is not (SpecimenStatus.Collected or SpecimenStatus.Received))
        {
            return OperationResult<Specimen>.Fail(specimen.Status == SpecimenStatus.Accepted
                ? "This specimen is accepted; change the collector by editing the specimen."
                : $"A specimen with status {specimen.Status} cannot be changed.");
        }

        var previous = new { specimen.Collector };
        specimen.Collector = name;
        _specimens.Update(specimen);
        _audit?.Record(
            AuditEventType.Specimen,
            nameof(Specimen),
            specimen.Id,
            oldValue: previous,
            newValue: new { specimen.Collector },
            reason: "Collector recorded before acceptance.");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Specimen>.Ok(specimen);
    }

    public async Task<OperationResult<Specimen>> AcceptAsync(long specimenId, CancellationToken ct = default)
    {
        var denied = await RejectUnauthorizedAsync(
            PermissionCodes.SpecimenAccession, SpecimenAuthorizationRule.EvaluateAccession, ct);
        if (denied is not null)
        {
            return denied;
        }

        var specimen = await _specimens.GetByIdAsync(specimenId, ct);
        if (specimen is null)
        {
            return OperationResult<Specimen>.Fail("Specimen not found.");
        }

        return await AcceptCoreAsync(specimen, "Selected from the worklist", nameTheTube: false, ct);
    }

    private async Task<OperationResult<Specimen>> AcceptCoreAsync(Specimen specimen, string method, bool nameTheTube, CancellationToken ct)
    {
        var gate = SpecimenReceiptRule.EvaluateAccept(specimen.Status, specimen.ExpiresUtc, _clock.UtcNow);
        if (gate.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Specimen>.Fail(nameTheTube ? $"{specimen.AccessionNumber}: {gate.Message}" : gate.Message);
        }

        var collector = SpecimenCollectorRule.EvaluateAccept(specimen.Collector, await CollectorRequiredAsync(ct));
        if (collector.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Specimen>.Fail(
                nameTheTube ? $"{specimen.AccessionNumber}: {collector.Code}: {collector.Message}" : $"{collector.Code}: {collector.Message}");
        }

        var previous = new { specimen.Status };
        specimen.Status = SpecimenStatus.Accepted;
        specimen.ReceivedUtc ??= _clock.UtcNow;
        _specimens.Update(specimen);
        _audit?.Record(
            AuditEventType.Specimen,
            nameof(Specimen),
            specimen.Id,
            oldValue: previous,
            newValue: new { specimen.Status, specimen.ReceivedUtc, AcceptMethod = method },
            reason: "Specimen accepted for testing.");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Specimen>.Ok(specimen);
    }

    /// <summary>
    /// Recomputes expiry for accepted specimens when alloimmunization risk changes
    /// (recent transfusion or documented pregnancy).
    /// </summary>
    public async Task RecomputeValidityForPatientAsync(long patientId, CancellationToken ct = default)
    {
        var patient = await _patients.GetByIdAsync(patientId, ct);
        if (patient is null)
        {
            return;
        }

        var types = await _specimenTypes.ListAsync(t => t.IsActive && !t.IsDraft, ct);
        var typesByCode = types.ToDictionary(t => t.Code, StringComparer.OrdinalIgnoreCase);
        var specimens = await _specimens.ListAsync(
            s => s.PatientId == patientId && s.Status == SpecimenStatus.Accepted, ct);
        var changedIds = new List<long>();
        HashSet<long> overriddenIds = [];
        if (_overrides is not null)
        {
            var overrides = await _overrides.ListAsync(
                o => o.ContextType == nameof(Specimen)
                    && o.RuleCode == SpecimenExpirationOverrideRule.Code,
                ct);
            overriddenIds = overrides.Select(o => o.ContextId).ToHashSet();
        }

        foreach (var specimen in specimens)
        {
            // An infant's admission-long specimen keeps its admission dating (OCD-074).
            if (overriddenIds.Contains(specimen.Id) || specimen.NeonatalStandardExpiresUtc is not null)
            {
                continue;
            }

            typesByCode.TryGetValue(specimen.SpecimenType, out var typeDef);
            var next = await ComputeExpiresUtcAsync(specimen.CollectedUtc, typeDef, patient, validityHoursOverride: null, ct);
            if (specimen.ExpiresUtc == next)
            {
                continue;
            }

            var previous = specimen.ExpiresUtc;
            specimen.ExpiresUtc = next;
            _specimens.Update(specimen);
            changedIds.Add(specimen.Id);
            _audit?.Record(
                AuditEventType.Specimen,
                nameof(Specimen),
                specimen.Id,
                oldValue: new { ExpiresUtc = previous },
                newValue: new { ExpiresUtc = next },
                reason: "Specimen validity recomputed after alloimmunization-risk change.");
        }

        await _unitOfWork.SaveChangesAsync(ct);
        foreach (var specimenId in changedIds)
        {
            await WarnAndWithdrawOpenWorkupAsync(
                specimenId,
                AntibodyIdentificationHistoryPostRule.EvaluateSpecimenEditedOpenWorkup,
                "Linked specimen expiration was recomputed while an antibody-identification workup was open. Interpretation and supervisor review must be repeated against the current specimen validity. This does not identify antibodies.",
                ct);
        }
    }

    private async Task<List<RuleResult>> WarnAndWithdrawOpenWorkupAsync(
        long specimenId,
        Func<bool, RuleResult> evaluate,
        string withdrawReason,
        CancellationToken ct)
    {
        var warnings = new List<RuleResult>();
        if (_antibodyWorkups is null)
        {
            return warnings;
        }

        var hasOpen = await _antibodyWorkups.AnyAsync(
            w => w.SpecimenId == specimenId
                && (w.Status == AntibodyWorkupStatus.InProgress
                    || w.Status == AntibodyWorkupStatus.PendingInterpretation
                    || w.Status == AntibodyWorkupStatus.PendingSupervisorReview),
            ct);
        var open = evaluate(hasOpen);
        if (open.Severity != RuleSeverity.Warning)
        {
            return warnings;
        }

        await AntibodyIdentificationJudgmentWithdrawal.WithdrawAfterLinkedSpecimenUnusableAsync(
            _antibodyWorkups,
            _antibodyFindings,
            _audit,
            _unitOfWork,
            specimenId,
            withdrawReason,
            ct);
        warnings.Add(open);
        return warnings;
    }

    private async Task<DateTime?> NeonatalAdmissionExpiresAsync(
        Patient patient, long? visitId, DateTime collectedUtc, DateTime standardExpiresUtc, CancellationToken ct)
    {
        if (_policy is null || _encounters is null || visitId is not long id)
        {
            return null;
        }

        var (enabled, ageLimitDays) = await _policy.GetNeonatalSettingsAsync(ct);
        if (!enabled)
        {
            return null;
        }

        var visit = await _encounters.GetByIdAsync(id, ct);
        return NeonatalTestingRule.AdmissionExpiresUtc(enabled, ageLimitDays, patient.DateOfBirth,
            DateTime.SpecifyKind(collectedUtc, DateTimeKind.Utc), visit is not null, visit?.DischargeUtc, standardExpiresUtc);
    }

    private async Task<DateTime> ComputeExpiresUtcAsync(
        DateTime collectedUtc,
        SpecimenTypeDefinition? typeDef,
        Patient? patient,
        int? validityHoursOverride,
        CancellationToken ct)
    {
        DateTime catalogExpires;
        if (validityHoursOverride is > 0)
        {
            catalogExpires = collectedUtc.AddHours(validityHoursOverride.Value);
        }
        else if (typeDef is not null && SpecimenExpirationCode.TryParse(typeDef.ExpirationCode, out var code))
        {
            catalogExpires = SpecimenExpirationCalculator.ComputeExpiresUtc(
                collectedUtc, code, typeDef.ExpirationMode);
        }
        else
        {
            catalogExpires = collectedUtc.AddHours(DefaultValidityHours);
        }

        if (patient is null)
        {
            return catalogExpires;
        }

        var (hasRisk, alloHours) = await ResolveAlloRiskAsync(patient, ct);
        if (!hasRisk)
        {
            return catalogExpires;
        }

        var alloExpires = collectedUtc.AddHours(alloHours);
        return catalogExpires <= alloExpires ? catalogExpires : alloExpires;
    }

    /// <summary>
    /// Why the patient's new specimens take the shorter alloimmunization-risk window, if they do: the recent pregnancy and
    /// the last transfusion within the facility's look-back, with the window in hours (end-user testing pass 310: the
    /// chart header named only a pregnancy, from the default look-back, and never a recent transfusion).
    /// </summary>
    public async Task<SpecimenWindowDto?> GetSpecimenWindowAsync(long patientId, CancellationToken ct = default)
    {
        var patient = await _patients.GetByIdAsync(patientId, ct);
        if (patient is null)
        {
            return null;
        }

        var alloHours = _policy is null ? SpecimenValidityPolicy.DefaultAlloimmunizationRiskHours : await _policy.GetSpecimenAlloHoursAsync(ct);
        var lookbackDays = _policy is null ? SpecimenValidityPolicy.DefaultLookbackDays : await _policy.GetSpecimenLookbackDaysAsync(ct);
        DateTime? lastTransfusion = null;
        if (_transfusions is not null)
        {
            var events = await _transfusions.ListAsync(t => t.PatientId == patient.Id, ct);
            if (events.Count > 0)
            {
                lastTransfusion = events.Max(t => t.StartUtc ?? t.CreatedUtc);
            }
        }

        var now = _clock.UtcNow;
        var pregnancy = SpecimenValidityPolicy.HasAlloimmunizationRisk(now, null, patient.RecentPregnancyUtc, lookbackDays) ? patient.RecentPregnancyUtc : null;
        var transfused = SpecimenValidityPolicy.HasAlloimmunizationRisk(now, lastTransfusion, null, lookbackDays) ? lastTransfusion : null;
        return new SpecimenWindowDto(pregnancy is not null || transfused is not null, alloHours, lookbackDays, pregnancy, transfused);
    }

    private async Task<(bool HasRisk, int AlloHours)> ResolveAlloRiskAsync(Patient patient, CancellationToken ct)
    {
        var alloHours = _policy is null
            ? SpecimenValidityPolicy.DefaultAlloimmunizationRiskHours
            : await _policy.GetSpecimenAlloHoursAsync(ct);
        var lookbackDays = _policy is null
            ? SpecimenValidityPolicy.DefaultLookbackDays
            : await _policy.GetSpecimenLookbackDaysAsync(ct);

        DateTime? lastTransfusion = null;
        if (_transfusions is not null)
        {
            var events = await _transfusions.ListAsync(t => t.PatientId == patient.Id, ct);
            if (events.Count > 0)
            {
                lastTransfusion = events.Max(t => t.StartUtc ?? t.CreatedUtc);
            }
        }

        var risk = SpecimenValidityPolicy.HasAlloimmunizationRisk(
            _clock.UtcNow, lastTransfusion, patient.RecentPregnancyUtc, lookbackDays);
        return (risk, alloHours);
    }

    private async Task<SpecimenDto> MapAsync(Specimen specimen, CancellationToken ct)
    {
        var descriptions = await LoadActiveDescriptionMapAsync(ct);
        var completed = _antibodyScreen is not null
            && await _antibodyScreen.HasCompletedTypeAndScreenAsync(specimen.Id, _clock.UtcNow, ct);
        return SpecimenDto.From(
            specimen,
            ResolveDescription(specimen.SpecimenType, descriptions),
            completed);
    }

    private async Task<Dictionary<string, string>> LoadActiveDescriptionMapAsync(CancellationToken ct)
    {
        var types = await _specimenTypes.ListAsync(t => t.IsActive && !t.IsDraft, ct);
        return types.ToDictionary(t => t.Code, t => t.Description, StringComparer.OrdinalIgnoreCase);
    }

    private static string? ResolveDescription(string typeCode, IReadOnlyDictionary<string, string> descriptions) =>
        descriptions.TryGetValue(typeCode, out var description) ? description : null;

    private static string? NormalizeComment(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task<OperationResult<Specimen>?> EvaluateExpirationOverrideAccessAsync(
        UpdateSpecimenRequest request,
        RuleResult warning,
        CancellationToken ct)
    {
        var overrideAttempted = !string.IsNullOrWhiteSpace(request.OverrideReason)
            && !string.IsNullOrWhiteSpace(request.AuthorizedBy);
        if (!overrideAttempted)
        {
            // OCD-041: once an override is started, say which field is missing as well as why it is needed.
            var missing = OverrideFieldsRule.Missing(request.OverrideReason, request.AuthorizedBy);
            return OperationResult<Specimen>.Fail(missing is null ? warning.Message : $"{warning.Message} {missing.Message}");
        }

        if (_exceptionDefinitions is null || _permissions is null || _currentUser is null)
        {
            return OperationResult<Specimen>.Fail(warning.Message);
        }

        var definition = await _exceptionDefinitions.FirstOrDefaultAsync(
            e => e.RuleCode == SpecimenExpirationOverrideRule.Code && e.IsActive, ct);
        var userLevel = await _permissions.GetMaxSecurityLevelAsync(_currentUser.UserName, ct);
        var access = ExceptionOverridePolicy.EvaluateAccess(
            userLevel, definition, SpecimenExpirationOverrideRule.Code);
        if (access.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Specimen>.Fail(access.Message);
        }

        return null;
    }

    private async Task<OperationResult<Specimen>?> RejectUnauthorizedAsync(
        string permissionCode,
        Func<bool, RuleResult> evaluate,
        CancellationToken ct)
    {
        if (_permissions is null)
        {
            return null;
        }

        var userName = _currentUser?.UserName ?? string.Empty;
        var allowed = await _permissions.HasPermissionAsync(userName, permissionCode, ct);
        var auth = evaluate(allowed);
        return auth.Severity == RuleSeverity.HardStop
            ? OperationResult<Specimen>.Fail(auth.Message)
            : null;
    }
}
