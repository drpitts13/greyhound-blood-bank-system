using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Application.Bench;

public sealed record SaveSurgicalCaseRequest(string Mrn, string ProcedureName, DateTime ScheduledUtc, string? Location, string? Surgeon, int UnitsRequested, long? ProductTypeId, string? Comment);

public sealed record SurgicalCaseDto(
    long Id, long PatientId, string PatientName, string Mrn, string ProcedureName, DateTime ScheduledUtc, string? Location, string? Surgeon,
    int UnitsRequested, long? ProductTypeId, string? ProductName, int UnitsAllocated, SurgicalCaseStatus Status, string? Comment, string? CancelReason,
    IReadOnlyList<string> Missing, string? SpecimenAccession, DateTime? SpecimenExpiresUtc, bool PositiveScreen)
{
    public bool IsReady => Status == SurgicalCaseStatus.Scheduled && Missing.Count == 0;
}

/// <summary>The surgical blood schedule. Readiness is worked out each time it is read and never reserves a unit.</summary>
public sealed class SurgicalCaseService
{
    private readonly IRepository<SurgicalCase> _cases;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<Specimen> _specimens;
    private readonly IRepository<TestResult> _results;
    private readonly IRepository<TestDefinition> _tests;
    private readonly IRepository<Allocation> _allocations;
    private readonly IRepository<BloodUnit> _units;
    private readonly IRepository<ProductType> _products;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public SurgicalCaseService(
        IRepository<SurgicalCase> cases, IRepository<Patient> patients, IRepository<Specimen> specimens, IRepository<TestResult> results,
        IRepository<TestDefinition> tests, IRepository<Allocation> allocations, IRepository<BloodUnit> units, IRepository<ProductType> products,
        IUnitOfWork unitOfWork, IClock clock)
    {
        _cases = cases;
        _patients = patients;
        _specimens = specimens;
        _results = results;
        _tests = tests;
        _allocations = allocations;
        _units = units;
        _products = products;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>Scheduled cases from yesterday on, soonest first, or the latest closed ones.</summary>
    public async Task<IReadOnlyList<SurgicalCaseDto>> ListAsync(bool closed, CancellationToken ct = default)
    {
        var rows = closed
            ? await _cases.PageAsync(q => q.Where(c => c.Status != SurgicalCaseStatus.Scheduled).OrderByDescending(c => c.ScheduledUtc), 0, PagedResult<SurgicalCaseDto>.MaxTake, ct)
            : await _cases.ListAsync(c => c.Status == SurgicalCaseStatus.Scheduled, ct);
        var patientIds = rows.Select(c => c.PatientId).Distinct().ToList();
        var patients = (await _patients.ListAsync(p => patientIds.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        var products = (await _products.ListAsync(ct)).ToDictionary(p => p.Id);
        var specimens = (await _specimens.ListAsync(s => patientIds.Contains(s.PatientId) && s.Status == SpecimenStatus.Accepted, ct)).ToLookup(s => s.PatientId);
        var screenCodes = (await _tests.ListAsync(t => t.Category == TestCategory.AntibodyScreen, ct)).Select(t => t.Code)
            .Append(AntibodyScreenCompatLoader.AntibodyScreenTestCode).Select(c => c.ToUpperInvariant()).Distinct().ToList();
        var screens = (await _results.ListAsync(
            r => patientIds.Contains(r.PatientId) && screenCodes.Contains(r.TestCode) && r.Status == ResultStatus.Verified && r.SupersededByResultId == null, ct)).ToLookup(r => r.SpecimenId);
        var now = _clock.UtcNow;
        var allocations = await _allocations.ListAsync(
            a => patientIds.Contains(a.PatientId) && a.Status == AllocationStatus.Reserved && (a.ExpiresUtc == null || a.ExpiresUtc > now), ct);
        var unitIds = allocations.Select(a => a.BloodProductId).Distinct().ToList();
        var units = (await _units.ListAsync(u => unitIds.Contains(u.Id), ct)).ToDictionary(u => u.Id);

        var ordered = closed ? rows.ToList() : rows.OrderBy(c => c.ScheduledUtc).ToList();
        return ordered.Select(c =>
        {
            // A unit that outdates before the case, or is of another product, does not count.
            var allocated = allocations.Where(a => a.PatientId == c.PatientId).Select(a => a.BloodProductId).Distinct().Count(id =>
                units.TryGetValue(id, out var u) && (c.ProductTypeId is null || u.ProductTypeId == c.ProductTypeId) && u.ExpiresUtc > c.ScheduledUtc);
            var ready = SurgicalReadinessRule.Evaluate(c.ScheduledUtc,
                specimens[c.PatientId].Select(s => new SurgicalReadinessRule.SpecimenFacts(s.Id, s.AccessionNumber, s.Status, s.ExpiresUtc, screens[s.Id].Any())),
                allocated, c.UnitsRequested);
            var p = patients.GetValueOrDefault(c.PatientId);
            return new SurgicalCaseDto(c.Id, c.PatientId, PatientText.Name(p), p?.MedicalRecordNumber ?? "\u2014", c.ProcedureName, c.ScheduledUtc, c.Location, c.Surgeon,
                c.UnitsRequested, c.ProductTypeId, c.ProductTypeId is long pid ? products.GetValueOrDefault(pid)?.Name : null, allocated, c.Status, c.Comment, c.CancelReason,
                ready.Missing, ready.Specimen?.AccessionNumber, ready.Specimen?.ExpiresUtc,
                ready.Specimen is { } s && screens[s.Id].Any(r => CriticalResultRule.TextMatches("Positive", r.Value, r.Interpretation)));
        }).ToList();
    }

    public async Task<OperationResult<SurgicalCase>> SaveAsync(long? id, SaveSurgicalCaseRequest request, CancellationToken ct = default)
    {
        var row = id is long existing ? await _cases.GetByIdAsync(existing, ct) : new SurgicalCase();
        if (row is null) return OperationResult<SurgicalCase>.Fail("Case not found.");
        if (row.Status != SurgicalCaseStatus.Scheduled) return OperationResult<SurgicalCase>.Fail($"This case is {row.Status.ToString().ToLowerInvariant()}.");
        var mrn = request.Mrn?.Trim() ?? string.Empty;
        var patient = mrn.Length == 0 ? null : await _patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == mrn, ct);
        if (patient is null) return OperationResult<SurgicalCase>.Fail("Patient not found.");
        var use = PatientMergeRule.EvaluateClinicalUse(patient.Status);
        if (use.Severity == RuleSeverity.HardStop) return OperationResult<SurgicalCase>.Fail(use.Message);
        if (id is not null && row.PatientId != patient.Id) return OperationResult<SurgicalCase>.Fail("A case cannot move to another patient. Cancel it and add a new one.");
        if (string.IsNullOrWhiteSpace(request.ProcedureName)) return OperationResult<SurgicalCase>.Fail("Enter the procedure.");
        if (request.UnitsRequested is < 0 or > 100) return OperationResult<SurgicalCase>.Fail("Units must be between 0 and 100.");
        if (request.ScheduledUtc < _clock.UtcNow && (id is null || request.ScheduledUtc != row.ScheduledUtc)) return OperationResult<SurgicalCase>.Fail("The case time has passed.");
        if (request.ProductTypeId is long productId && !await _products.AnyAsync(p => p.Id == productId && p.IsActive, ct)) return OperationResult<SurgicalCase>.Fail("That product is not active.");

        row.PatientId = patient.Id;
        (row.ProcedureName, row.ScheduledUtc) = (request.ProcedureName.Trim(), request.ScheduledUtc);
        (row.Location, row.Surgeon, row.Comment) = (Clean(request.Location), Clean(request.Surgeon), Clean(request.Comment));
        (row.UnitsRequested, row.ProductTypeId) = (request.UnitsRequested, request.ProductTypeId);
        if (id is null) await _cases.AddAsync(row, ct);
        else _cases.Update(row);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<SurgicalCase>.Ok(row);
    }

    /// <summary>Closes a case. A reason means cancelled; none means the case took place. Allocated units stay allocated.</summary>
    public async Task<OperationResult<SurgicalCase>> CloseAsync(long id, bool cancelled, string? reason, CancellationToken ct = default)
    {
        var row = await _cases.GetByIdAsync(id, ct);
        if (row is null) return OperationResult<SurgicalCase>.Fail("Case not found.");
        if (row.Status != SurgicalCaseStatus.Scheduled) return OperationResult<SurgicalCase>.Fail($"This case is already {row.Status.ToString().ToLowerInvariant()}.");
        if (cancelled && string.IsNullOrWhiteSpace(reason)) return OperationResult<SurgicalCase>.Fail("Enter a reason.");
        (row.Status, row.CancelReason) = cancelled ? (SurgicalCaseStatus.Cancelled, reason!.Trim()) : (SurgicalCaseStatus.Completed, null);
        _cases.Update(row);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<SurgicalCase>.Ok(row);
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
