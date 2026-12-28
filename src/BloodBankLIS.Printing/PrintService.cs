using System.Text.Json;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Printing;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Printing.Rendering;
using BloodBankLIS.Printing.Templates;

namespace BloodBankLIS.Printing;

/// <summary>
/// Orchestrates label/tag printing. It assembles the data model from audited domain
/// records, renders via the selected <see cref="ILabelRenderer"/>, and records a
/// <see cref="PrintJob"/> with the payload and rendered output. Reprints are a
/// dangerous action: they require a reason and write a Reprint audit event.
/// First prints write Print after the job has an id (interceptor Create still writes).
/// </summary>
public sealed class PrintService
{
    private readonly IRepository<PrintJob> _printJobs;
    private readonly IRepository<Specimen> _specimens;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<Issue> _issues;
    private readonly IRepository<BloodUnit> _units;
    private readonly IRepository<ProductType> _productTypes;
    private readonly IRepository<Crossmatch> _crossmatches;
    private readonly IRepository<PatientBloodTypeHistory> _bloodTypes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _audit;
    private readonly IPermissionEvaluator? _permissions;
    private readonly IRepository<LabelLayout>? _layouts;
    private readonly IRepository<PtagIdentifier>? _ptagIdentifiers;
    private readonly IRepository<SpecimenLabelDesign>? _designs;
    private readonly IReadOnlyDictionary<LabelFormat, ILabelRenderer> _renderers;

    // Pass 314: labels print the facility's local time with its offset, not UTC.
    private readonly string? _timeZoneId;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public PrintService(
        IRepository<PrintJob> printJobs,
        IRepository<Specimen> specimens,
        IRepository<Patient> patients,
        IRepository<Issue> issues,
        IRepository<BloodUnit> units,
        IRepository<ProductType> productTypes,
        IRepository<Crossmatch> crossmatches,
        IRepository<PatientBloodTypeHistory> bloodTypes,
        IUnitOfWork unitOfWork,
        IClock clock,
        ICurrentUser currentUser,
        IAuditWriter audit,
        IEnumerable<ILabelRenderer> renderers,
        IPermissionEvaluator? permissions = null,
        IRepository<LabelLayout>? layouts = null,
        IRepository<PtagIdentifier>? ptagIdentifiers = null,
        IRepository<SpecimenLabelDesign>? designs = null,
        IFacilityTimeZone? timeZone = null)
    {
        _timeZoneId = timeZone?.Zone.Id;
        _designs = designs;
        _printJobs = printJobs;
        _specimens = specimens;
        _patients = patients;
        _issues = issues;
        _units = units;
        _productTypes = productTypes;
        _crossmatches = crossmatches;
        _bloodTypes = bloodTypes;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
        _audit = audit;
        _renderers = renderers.ToDictionary(r => r.Format);
        _permissions = permissions;
        _layouts = layouts;
        _ptagIdentifiers = ptagIdentifiers;
    }

    public async Task<OperationResult<PrintJob>> PrintSpecimenLabelAsync(long specimenId, PrintRequest request, CancellationToken ct = default)
    {
        var specimen = await _specimens.GetByIdAsync(specimenId, ct);
        if (specimen is null)
        {
            return OperationResult<PrintJob>.Fail($"Specimen {specimenId} not found.");
        }

        var patient = await _patients.GetByIdAsync(specimen.PatientId, ct);
        if (patient is null)
        {
            return OperationResult<PrintJob>.Fail($"Patient {specimen.PatientId} not found.");
        }

        var model = SpecimenModel(specimen, patient);

        // A design named on the request, or the default tube design (Cycle 657); without designs, the single layout.
        var design = _designs is null ? null : await ResolveDesignAsync(request.TemplateCode, SpecimenLabelPurpose.Tube, ct);
        if (design is not null)
        {
            if (design.Purpose != SpecimenLabelPurpose.Tube)
            {
                return OperationResult<PrintJob>.Fail($"{design.Name} is an aliquot label design. Print aliquot labels with the number of aliquots.");
            }

            if (SpecimenLabelDesignAdminServiceRead(design) is not { } designed)
            {
                return OperationResult<PrintJob>.Fail($"Label design {design.Code} could not be read.");
            }

            // OCD-080: a tube design saved before two identifiers were required does not print new labels.
            if (SpecimenLabelDesignRules.Check(design.Purpose, design.WidthDots, design.HeightDots, designed.Page1).Errors
                .Contains(SpecimenLabelDesignRules.TwoIdentifiersError))
            {
                return OperationResult<PrintJob>.Fail(
                    $"Label design {design.Code} has fewer than two patient identifiers, so it cannot print tube labels. Add one on Admin › Specimen labels.");
            }

            return await CreateJobAsync(PrintJobType.SpecimenLabel, design.Code, request, model,
                LabelLayoutComposer.ComposeSpecimen(designed, model), nameof(Specimen), specimen.Id, ct);
        }

        if (_designs is not null && !string.IsNullOrWhiteSpace(request.TemplateCode)
            && !string.Equals(request.TemplateCode, SpecimenLabelTemplate.TemplateCode, StringComparison.OrdinalIgnoreCase))
        {
            return OperationResult<PrintJob>.Fail($"No active specimen label design has code {request.TemplateCode}.");
        }

        var templateCode = request.TemplateCode ?? SpecimenLabelTemplate.TemplateCode;
        var layout = await LoadLayoutAsync(LabelLayoutKind.Specimen, ct);
        var document = layout is null
            ? SpecimenLabelTemplate.Build(model)
            : LabelLayoutComposer.ComposeSpecimen(layout, model);

        return await CreateJobAsync(PrintJobType.SpecimenLabel, templateCode, request, model, document,
            nameof(Specimen), specimen.Id, ct);
    }

    public const int MaxAliquotLabels = 50;

    /// <summary>
    /// One label per aliquot split from a specimen, each "Aliquot n of N" on an aliquot design (the one named, or the
    /// default). Each label is its own print job, audited like any other. The barcode carries the parent specimen ID,
    /// so scanning an aliquot finds its specimen.
    /// </summary>
    public async Task<OperationResult<IReadOnlyList<PrintJob>>> PrintSpecimenAliquotLabelsAsync(
        long specimenId, int count, PrintRequest request, CancellationToken ct = default)
    {
        if (count < 1 || count > MaxAliquotLabels)
        {
            return OperationResult<IReadOnlyList<PrintJob>>.Fail($"Enter between 1 and {MaxAliquotLabels} aliquots.");
        }

        var specimen = await _specimens.GetByIdAsync(specimenId, ct);
        if (specimen is null)
        {
            return OperationResult<IReadOnlyList<PrintJob>>.Fail($"Specimen {specimenId} not found.");
        }

        var patient = await _patients.GetByIdAsync(specimen.PatientId, ct);
        if (patient is null)
        {
            return OperationResult<IReadOnlyList<PrintJob>>.Fail($"Patient {specimen.PatientId} not found.");
        }

        var design = _designs is null ? null : await ResolveDesignAsync(request.TemplateCode, SpecimenLabelPurpose.Aliquot, ct);
        if (design is null)
        {
            return OperationResult<IReadOnlyList<PrintJob>>.Fail(string.IsNullOrWhiteSpace(request.TemplateCode)
                ? "No default aliquot label design is set. Create one under Administration › Specimen labels."
                : $"No active specimen label design has code {request.TemplateCode}.");
        }

        if (design.Purpose != SpecimenLabelPurpose.Aliquot)
        {
            return OperationResult<IReadOnlyList<PrintJob>>.Fail($"{design.Name} is a tube label design, not an aliquot design.");
        }

        if (SpecimenLabelDesignAdminServiceRead(design) is not { } layout)
        {
            return OperationResult<IReadOnlyList<PrintJob>>.Fail($"Label design {design.Code} could not be read.");
        }

        var jobs = new List<PrintJob>();
        for (var n = 1; n <= count; n++)
        {
            var model = SpecimenModel(specimen, patient) with { AliquotNumber = n, AliquotCount = count };
            var job = await CreateJobAsync(PrintJobType.SpecimenLabel, design.Code, request, model,
                LabelLayoutComposer.ComposeSpecimen(layout, model), nameof(Specimen), specimen.Id, ct);
            if (!job.Succeeded)
            {
                return OperationResult<IReadOnlyList<PrintJob>>.Fail(job.Error ?? "The aliquot labels could not be printed.");
            }

            jobs.Add(job.Value!);
        }

        return OperationResult<IReadOnlyList<PrintJob>>.Ok(jobs);
    }

    private SpecimenLabelModel SpecimenModel(Specimen specimen, Patient patient) => new(
        specimen.AccessionNumber,
        PatientName(patient),
        patient.MedicalRecordNumber,
        patient.DateOfBirth,
        specimen.SpecimenType,
        specimen.CollectedUtc,
        specimen.DrawLocation,
        specimen.Collector,
        patient.Sex switch { Sex.Female => "F", Sex.Male => "M", _ => "U" },
        TimeZoneId: _timeZoneId);

    private async Task<SpecimenLabelDesign?> ResolveDesignAsync(string? code, SpecimenLabelPurpose purpose, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(code))
        {
            return await FindDesignAsync(code, activeOnly: true, ct);
        }

        var defaults = await _designs!.ListAsync(d => d.IsActive && d.IsDefault && d.Purpose == purpose, ct);
        return defaults.FirstOrDefault();
    }

    private async Task<SpecimenLabelDesign?> FindDesignAsync(string? code, bool activeOnly, CancellationToken ct)
    {
        if (_designs is null || string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var wanted = code.Trim().ToUpperInvariant();
        var matches = await _designs.ListAsync(d => d.Code == wanted, ct);
        return matches.FirstOrDefault(d => !activeOnly || d.IsActive);
    }

    private static LabelLayoutDocument? SpecimenLabelDesignAdminServiceRead(SpecimenLabelDesign design) =>
        BloodBankLIS.Application.Admin.SpecimenLabelDesignAdminService.Read(design);

    public async Task<OperationResult<PrintJob>> PrintCompatibilityTagAsync(long issueId, PrintRequest request, CancellationToken ct = default)
    {
        var issue = await _issues.GetByIdAsync(issueId, ct);
        if (issue is null)
        {
            return OperationResult<PrintJob>.Fail($"Issue {issueId} not found.");
        }

        var unit = await _units.GetByIdAsync(issue.BloodProductId, ct);
        if (unit is null)
        {
            return OperationResult<PrintJob>.Fail($"Blood unit {issue.BloodProductId} not found.");
        }

        var patient = await _patients.GetByIdAsync(issue.PatientId, ct);
        if (patient is null)
        {
            return OperationResult<PrintJob>.Fail($"Patient {issue.PatientId} not found.");
        }

        var productType = await _productTypes.GetByIdAsync(unit.ProductTypeId, ct);
        var crossmatch = (await _crossmatches.ListAsync(
                x => x.BloodProductId == unit.Id && x.PatientId == patient.Id, ct))
            .OrderByDescending(x => x.PerformedUtc)
            .FirstOrDefault();

        var currentType = (await _bloodTypes.ListAsync(b => b.PatientId == patient.Id && b.IsCurrent, ct))
            .FirstOrDefault();

        var layout = await LoadLayoutAsync(LabelLayoutKind.Ptag, ct);
        var ptagId = issue.PtagCode;
        if (layout is not null && LabelFields.RequiresPtagId(layout) && string.IsNullOrWhiteSpace(ptagId))
        {
            ptagId = await AllocatePtagCodeAsync(unit.Id, patient.Id, ct);
        }

        var model = new CompatibilityTagModel(
            PatientName: PatientName(patient),
            MedicalRecordNumber: patient.MedicalRecordNumber,
            DateOfBirth: patient.DateOfBirth,
            PatientBloodType: currentType?.BloodType.ToString() ?? "Unknown",
            UnitNumber: unit.UnitNumber,
            UnitBloodType: unit.BloodType.ToString(),
            ProductName: productType?.Name ?? "Unknown",
            CrossmatchMethod: crossmatch?.Method.ToString() ?? "None",
            CrossmatchResult: crossmatch?.Result.ToString() ?? "None",
            UnitExpiresUtc: unit.ExpiresUtc,
            IssuedUtc: issue.IssuedUtc,
            IssuedBy: issue.IssuedBy,
            IsEmergency: issue.IssueType != IssueType.Standard,
            TestsIncomplete: issue.TestsIncompleteAtIssue,
            PtagId: ptagId,
            TimeZoneId: _timeZoneId);

        var templateCode = request.TemplateCode ?? CompatibilityTagTemplate.TemplateCode;
        var document = layout is null
            ? CompatibilityTagTemplate.Build(model)
            : LabelLayoutComposer.ComposePtag(layout, model);

        return await CreateJobAsync(PrintJobType.CompatibilityTag, templateCode, request, model, document,
            nameof(Issue), issue.Id, ct);
    }

    public async Task<OperationResult<PrintJob>> PrintComponentLabelAsync(long unitId, PrintRequest request, CancellationToken ct = default)
    {
        var unit = await _units.GetByIdAsync(unitId, ct);
        if (unit is null)
        {
            return OperationResult<PrintJob>.Fail($"Blood unit {unitId} not found.");
        }

        // Pass 102: no label for a unit that has expired or is no longer in stock.
        var labelCheck = ComponentLabelRule.Evaluate(unit.UnitNumber, unit.Status, unit.ExpiresUtc, _clock.UtcNow);
        if (labelCheck.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<PrintJob>.Fail(labelCheck.Message);
        }

        var productType = await _productTypes.GetByIdAsync(unit.ProductTypeId, ct);
        var model = new ComponentLabelModel(
            UnitNumber: unit.UnitNumber,
            Din: unit.Din,
            ProductCodeData: unit.ProductCodeData ?? unit.Isbt128ProductCode,
            AboRhdCode: unit.AboRhdCode,
            UnitBloodType: unit.BloodType.ToString(),
            ProductName: productType?.Name ?? "Unknown",
            ExpiresUtc: unit.ExpiresUtc,
            CollectionFacility: unit.CollectionFacility,
            TimeZoneId: _timeZoneId);

        var templateCode = request.TemplateCode ?? ComponentLabelTemplate.TemplateCode;
        var document = ComponentLabelTemplate.Build(model);

        return await CreateJobAsync(PrintJobType.ProductLabel, templateCode, request, model, document,
            nameof(BloodUnit), unit.Id, ct);
    }

    /// <summary>
    /// Prints a compatibility tag before the issue is saved, so the tech can scan its P-tag ID.
    /// Reuses an unconsumed code for the same unit and patient.
    /// </summary>
    public async Task<OperationResult<PrintJob>> PrintPreparedCompatibilityTagAsync(
        long unitId, long patientId, IssueType issueType, PrintRequest request, CancellationToken ct = default)
    {
        var unit = await _units.GetByIdAsync(unitId, ct);
        if (unit is null)
        {
            return OperationResult<PrintJob>.Fail($"Blood unit {unitId} not found.");
        }

        var patient = await _patients.GetByIdAsync(patientId, ct);
        if (patient is null)
        {
            return OperationResult<PrintJob>.Fail($"Patient {patientId} not found.");
        }

        var productType = await _productTypes.GetByIdAsync(unit.ProductTypeId, ct);
        var crossmatch = (await _crossmatches.ListAsync(
                x => x.BloodProductId == unit.Id && x.PatientId == patient.Id, ct))
            .OrderByDescending(x => x.PerformedUtc)
            .FirstOrDefault();
        var currentType = (await _bloodTypes.ListAsync(b => b.PatientId == patient.Id && b.IsCurrent, ct))
            .FirstOrDefault();
        var layout = await LoadLayoutAsync(LabelLayoutKind.Ptag, ct);
        string? ptagId = null;
        if (layout is not null && LabelFields.RequiresPtagId(layout))
        {
            ptagId = await AllocatePtagCodeAsync(unit.Id, patient.Id, ct);
        }

        var now = _clock.UtcNow;
        var model = new CompatibilityTagModel(
            PatientName: PatientName(patient),
            MedicalRecordNumber: patient.MedicalRecordNumber,
            DateOfBirth: patient.DateOfBirth,
            PatientBloodType: currentType?.BloodType.ToString() ?? "Unknown",
            UnitNumber: unit.UnitNumber,
            UnitBloodType: unit.BloodType.ToString(),
            ProductName: productType?.Name ?? "Unknown",
            CrossmatchMethod: crossmatch?.Method.ToString() ?? "None",
            CrossmatchResult: crossmatch?.Result.ToString() ?? "None",
            UnitExpiresUtc: unit.ExpiresUtc,
            IssuedUtc: now,
            IssuedBy: _currentUser.UserName,
            IsEmergency: issueType is IssueType.EmergencyRelease or IssueType.MassiveTransfusion,
            TestsIncomplete: false,
            PtagId: ptagId,
            TimeZoneId: _timeZoneId);

        var templateCode = request.TemplateCode ?? CompatibilityTagTemplate.TemplateCode;
        var document = layout is null
            ? CompatibilityTagTemplate.Build(model)
            : LabelLayoutComposer.ComposePtag(layout, model);
        var created = await CreateJobAsync(PrintJobType.CompatibilityTag, templateCode, request, model, document,
            nameof(BloodUnit), unit.Id, ct);
        if (created.Succeeded && created.Value is not null && !string.IsNullOrWhiteSpace(ptagId))
        {
            await AttachPrintJobAsync(unit.Id, patient.Id, ptagId, created.Value.Id, ct);
        }

        return created;
    }

    public async Task<OperationResult<PrintJob>> ReprintAsync(long printJobId, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return OperationResult<PrintJob>.Fail("A reason is required to reprint.");
        }

        var unauthorized = await RejectUnauthorizedReprintAsync(ct);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var original = await _printJobs.GetByIdAsync(printJobId, ct);
        if (original is null)
        {
            return OperationResult<PrintJob>.Fail($"Print job {printJobId} not found.");
        }

        // Pass 102: a component label is reprinted only while the unit is still in date and in stock.
        if (original.JobType == PrintJobType.ProductLabel && original.ContextType == nameof(BloodUnit) && original.ContextId is long labelledId
            && await _units.GetByIdAsync(labelledId, ct) is { } labelledUnit)
        {
            var labelCheck = ComponentLabelRule.Evaluate(labelledUnit.UnitNumber, labelledUnit.Status, labelledUnit.ExpiresUtc, _clock.UtcNow);
            if (labelCheck.Severity == RuleSeverity.HardStop)
            {
                return OperationResult<PrintJob>.Fail(labelCheck.Message);
            }
        }

        // Re-render from the stored payload so the reprint matches what was printed.
        var document = await RebuildDocumentAsync(original, ct);
        if (document is null)
        {
            return OperationResult<PrintJob>.Fail($"Cannot reprint job type {original.JobType}.");
        }

        if (!_renderers.TryGetValue(original.Format, out var renderer))
        {
            return OperationResult<PrintJob>.Fail($"No renderer registered for format {original.Format}.");
        }

        var now = _clock.UtcNow;
        var reprint = new PrintJob
        {
            JobType = original.JobType,
            TemplateCode = original.TemplateCode,
            Format = original.Format,
            TargetPrinter = original.TargetPrinter,
            ContextType = original.ContextType,
            ContextId = original.ContextId,
            PayloadJson = original.PayloadJson,
            Status = PrintJobStatus.Printed,
            IsReprint = true,
            ReprintReason = reason,
            PrintedBy = _currentUser.UserName,
            PrintedUtc = now
        };
        ApplyRendered(reprint, renderer.Render(document));

        await _printJobs.AddAsync(reprint, ct);

        _audit.Record(
            AuditEventType.Reprint,
            nameof(PrintJob),
            original.Id,
            oldValue: new { original.Id, original.JobType },
            newValue: new { ReprintOfJobId = original.Id, reprint.JobType },
            reason: reason);

        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<PrintJob>.Ok(reprint);
    }

    /// <summary>Prints one label for each scanned number. A number that cannot be printed does not stop the others.</summary>
    public async Task<OperationResult<IReadOnlyList<PrintManyRow>>> PrintManyAsync(PrintManyRequest request, CancellationToken ct = default)
    {
        if (await RejectUnauthorizedLabelAsync(ct) is { } denied) return OperationResult<IReadOnlyList<PrintManyRow>>.Fail(denied.Error!);
        var items = request.Items.Select(i => i.Trim()).Where(i => i.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (items.Count is 0 or > 200) return OperationResult<IReadOnlyList<PrintManyRow>>.Fail("Scan from 1 to 200 numbers.");
        var print = new PrintRequest(request.Format);
        var rows = new List<PrintManyRow>();
        foreach (var item in items)
        {
            if (request.JobType == PrintJobType.SpecimenLabel)
            {
                var specimen = await _specimens.FirstOrDefaultAsync(s => s.AccessionNumber == item, ct);
                if (specimen is null) rows.Add(new(item, null, "No specimen has that accession number."));
                else Add(item, await PrintSpecimenLabelAsync(specimen.Id, print, ct));
                continue;
            }

            var units = await _units.ListAsync(u => u.UnitNumber == item, ct);
            if (units.Count == 0) { rows.Add(new(item, null, "No unit has that number.")); continue; }
            foreach (var unit in units)
            {
                if (request.JobType == PrintJobType.ProductLabel) { Add(item, await PrintComponentLabelAsync(unit.Id, print, ct)); continue; }
                var issue = (await _issues.ListAsync(i => i.BloodProductId == unit.Id, ct)).MaxBy(i => i.IssuedUtc);
                if (issue is not null) Add(item, await PrintCompatibilityTagAsync(issue.Id, print, ct));
                else rows.Add(new(item, null, "This unit has not been issued."));
            }
        }

        return OperationResult<IReadOnlyList<PrintManyRow>>.Ok(rows);

        void Add(string item, OperationResult<PrintJob> result) => rows.Add(new(item, result.Value?.Id, result.Error));
    }

    /// <summary>The PDF of several jobs as one file, in the order asked for. Null when none can be rebuilt.</summary>
    public async Task<byte[]?> GetPdfAsync(IReadOnlyList<long> ids, CancellationToken ct = default)
    {
        var documents = new List<LabelDocument>();
        foreach (var id in ids.Distinct().Take(200))
        {
            if (await _printJobs.GetByIdAsync(id, ct) is { Format: LabelFormat.Pdf } job && await RebuildDocumentAsync(job, ct) is { } document) documents.Add(document);
        }

        return documents.Count == 0 ? null : PdfLabelRenderer.RenderAll(documents).Pdf;
    }

    public async Task<PrintJob?> GetAsync(long id, CancellationToken ct = default) =>
        await _printJobs.GetByIdAsync(id, ct);

    public Task<IReadOnlyList<PrintJob>> ListAsync(CancellationToken ct = default) =>
        _printJobs.ListAsync(ct);

    /// <summary>
    /// The job list, newest first, each job naming what it printed (end-user testing pass 32: "Specimen#16").
    /// </summary>
    public async Task<IReadOnlyList<PrintJobDto>> SummariesAsync(IReadOnlyList<PrintJob> jobs, CancellationToken ct = default)
    {
        var result = new List<PrintJobDto>(jobs.Count);
        foreach (var job in jobs)
        {
            result.Add(PrintJobDto.Summary(job) with { ContextName = await ContextNameAsync(job.ContextType, job.ContextId, ct) });
        }

        return result;
    }

    private async Task<string?> ContextNameAsync(string? type, long? id, CancellationToken ct)
    {
        if (id is not long key)
        {
            return null;
        }

        switch (type)
        {
            case nameof(Specimen):
                return (await _specimens.GetByIdAsync(key, ct)) is { } specimen ? $"Specimen {specimen.AccessionNumber}" : null;
            case nameof(BloodUnit):
                return (await _units.GetByIdAsync(key, ct)) is { } unit ? $"Unit {unit.UnitNumber}" : null;
            case nameof(Issue):
                var issue = await _issues.GetByIdAsync(key, ct);
                if (issue is null)
                {
                    return null;
                }

                var issued = await _units.GetByIdAsync(issue.BloodProductId, ct);
                var patient = await _patients.GetByIdAsync(issue.PatientId, ct);
                return $"Unit {issued?.UnitNumber ?? "?"} issued to {(patient is null ? "the patient" : $"{patient.LastName}, {patient.FirstName} ({patient.MedicalRecordNumber})")}";
            default:
                return null;
        }
    }

    public async Task<byte[]?> GetPdfAsync(long id, CancellationToken ct = default)
    {
        var job = await _printJobs.GetByIdAsync(id, ct);
        return job?.Format == LabelFormat.Pdf && job.RenderedPdf is { Length: > 0 }
            ? job.RenderedPdf
            : null;
    }

    private static void ApplyRendered(PrintJob job, LabelRenderResult rendered)
    {
        job.RenderedZpl = rendered.Text;
        job.RenderedPdf = rendered.Pdf;
    }

    private async Task<OperationResult<PrintJob>> CreateJobAsync(
        PrintJobType jobType,
        string templateCode,
        PrintRequest request,
        object model,
        LabelDocument document,
        string contextType,
        long contextId,
        CancellationToken ct)
    {
        var unauthorized = await RejectUnauthorizedLabelAsync(ct);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        if (!_renderers.TryGetValue(request.Format, out var renderer))
        {
            return OperationResult<PrintJob>.Fail($"No renderer registered for format {request.Format}.");
        }

        var now = _clock.UtcNow;
        var job = new PrintJob
        {
            JobType = jobType,
            TemplateCode = templateCode,
            Format = request.Format,
            TargetPrinter = request.TargetPrinter,
            ContextType = contextType,
            ContextId = contextId,
            PayloadJson = JsonSerializer.Serialize(model, model.GetType(), JsonOptions),
            Status = PrintJobStatus.Printed,
            PrintedBy = _currentUser.UserName,
            PrintedUtc = now
        };
        ApplyRendered(job, renderer.Render(document));

        await _printJobs.AddAsync(job, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        _audit.Record(
            AuditEventType.Print,
            nameof(PrintJob),
            job.Id,
            oldValue: null,
            newValue: new { job.JobType, job.ContextType, job.ContextId, job.TemplateCode },
            reason: $"{job.JobType} printed.");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<PrintJob>.Ok(job);
    }

    private async Task<LabelDocument?> RebuildDocumentAsync(PrintJob job, CancellationToken ct)
    {
        switch (job.JobType)
        {
            case PrintJobType.SpecimenLabel:
            {
                var model = JsonSerializer.Deserialize<SpecimenLabelModel>(job.PayloadJson, JsonOptions)!;
                // A reprint uses the design the label was printed with, even if it has since been deactivated.
                if (await FindDesignAsync(job.TemplateCode, activeOnly: false, ct) is { } printedWith
                    && SpecimenLabelDesignAdminServiceRead(printedWith) is { } printedLayout)
                {
                    return LabelLayoutComposer.ComposeSpecimen(printedLayout, model);
                }

                var layout = await LoadLayoutAsync(LabelLayoutKind.Specimen, ct);
                return layout is null
                    ? SpecimenLabelTemplate.Build(model)
                    : LabelLayoutComposer.ComposeSpecimen(layout, model);
            }
            case PrintJobType.CompatibilityTag:
            {
                var model = JsonSerializer.Deserialize<CompatibilityTagModel>(job.PayloadJson, JsonOptions)!;
                var layout = await LoadLayoutAsync(LabelLayoutKind.Ptag, ct);
                return layout is null
                    ? CompatibilityTagTemplate.Build(model)
                    : LabelLayoutComposer.ComposePtag(layout, model);
            }
            case PrintJobType.ProductLabel:
                return ComponentLabelTemplate.Build(
                    JsonSerializer.Deserialize<ComponentLabelModel>(job.PayloadJson, JsonOptions)!);
            default:
                return null;
        }
    }

    private async Task<LabelLayoutDocument?> LoadLayoutAsync(LabelLayoutKind kind, CancellationToken ct)
    {
        if (_layouts is null)
        {
            return null;
        }

        var rows = await _layouts.ListAsync(l => l.Kind == kind, ct);
        var json = rows.FirstOrDefault()?.DocumentJson;
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<LabelLayoutDocument>(json, LabelFields.JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<string> AllocatePtagCodeAsync(long unitId, long patientId, CancellationToken ct)
    {
        if (_ptagIdentifiers is null)
        {
            return "P" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        }

        var open = await _ptagIdentifiers.ListAsync(
            p => p.BloodProductId == unitId && p.PatientId == patientId && p.IssueId == null, ct);
        var existing = open.FirstOrDefault();
        if (existing is not null)
        {
            return existing.Code;
        }

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var code = "P" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
            var taken = await _ptagIdentifiers.ListAsync(p => p.Code == code, ct);
            if (taken.Count > 0)
            {
                continue;
            }

            await _ptagIdentifiers.AddAsync(new PtagIdentifier
            {
                Code = code,
                BloodProductId = unitId,
                PatientId = patientId
            }, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return code;
        }

        throw new InvalidOperationException("Could not allocate a unique P-tag ID.");
    }

    private async Task AttachPrintJobAsync(long unitId, long patientId, string code, long printJobId, CancellationToken ct)
    {
        if (_ptagIdentifiers is null)
        {
            return;
        }

        var rows = await _ptagIdentifiers.ListAsync(
            p => p.BloodProductId == unitId && p.PatientId == patientId && p.Code == code && p.IssueId == null, ct);
        var row = rows.FirstOrDefault();
        if (row is null)
        {
            return;
        }

        var tracked = await _ptagIdentifiers.GetByIdAsync(row.Id, ct);
        if (tracked is null)
        {
            return;
        }

        tracked.PrintJobId = printJobId;
        await _unitOfWork.SaveChangesAsync(ct);
    }

    private static string PatientName(Patient patient) =>
        string.IsNullOrWhiteSpace(patient.MiddleName)
            ? $"{patient.LastName}, {patient.FirstName}"
            : $"{patient.LastName}, {patient.FirstName} {patient.MiddleName}";

    private Task<OperationResult<PrintJob>?> RejectUnauthorizedLabelAsync(CancellationToken ct) =>
        RejectUnauthorizedAsync(PermissionCodes.PrintLabel, PrintAuthorizationRule.EvaluateLabel, ct);

    private Task<OperationResult<PrintJob>?> RejectUnauthorizedReprintAsync(CancellationToken ct) =>
        RejectUnauthorizedAsync(PermissionCodes.PrintReprint, PrintAuthorizationRule.EvaluateReprint, ct);

    private async Task<OperationResult<PrintJob>?> RejectUnauthorizedAsync(
        string permissionCode, Func<bool, RuleResult> evaluate, CancellationToken ct)
    {
        if (_permissions is null)
        {
            return null;
        }

        var allowed = await _permissions.HasPermissionAsync(_currentUser.UserName, permissionCode, ct);
        var auth = evaluate(allowed);
        return auth.Severity == RuleSeverity.HardStop
            ? OperationResult<PrintJob>.Fail(auth.Message)
            : null;
    }
}
