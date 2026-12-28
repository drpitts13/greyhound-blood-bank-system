using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Bench;

public sealed record RecordTiterRequest(string AntibodyName, int Titer, long? SpecimenId, string? Method, DateTime TestedUtc, string? Comment);

public sealed record VoidRequest(string Reason);

public sealed record AntibodyTiterDto(
    long Id, string AntibodyName, int Titer, string Label, string Change, int Step, long? SpecimenId, string? AccessionNumber,
    string? Method, DateTime TestedUtc, string RecordedBy, string? Comment, bool IsVoided, string? VoidReason);

/// <summary>Antibody titers with the change since the one before.</summary>
public sealed class AntibodyTiterService
{
    private readonly IRepository<AntibodyTiter> _titers;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<Specimen> _specimens;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public AntibodyTiterService(
        IRepository<AntibodyTiter> titers, IRepository<Patient> patients, IRepository<Specimen> specimens,
        IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _titers = titers;
        _patients = patients;
        _specimens = specimens;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>Newest first within each antibody. A change is measured against the last titer that was not voided.</summary>
    public async Task<IReadOnlyList<AntibodyTiterDto>> ListAsync(long patientId, CancellationToken ct = default)
    {
        var rows = await _titers.ListAsync(t => t.PatientId == patientId, ct);
        var specimenIds = rows.Where(r => r.SpecimenId is not null).Select(r => r.SpecimenId!.Value).Distinct().ToList();
        var accessions = (await _specimens.ListAsync(s => specimenIds.Contains(s.Id), ct)).ToDictionary(s => s.Id, s => s.AccessionNumber);
        var result = new List<AntibodyTiterDto>();
        // Grouped in memory: the database may treat anti-C and anti-c as the same text.
        foreach (var group in rows.GroupBy(r => r.AntibodyName, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            int? previous = null;
            var ordered = new List<AntibodyTiterDto>();
            foreach (var t in group.OrderBy(t => t.TestedUtc).ThenBy(t => t.Id))
            {
                var voided = t.VoidedUtc is not null;
                ordered.Add(new(t.Id, t.AntibodyName, t.Titer, AntibodyTiterRule.Label(t.Titer),
                    voided ? "Voided" : AntibodyTiterRule.Change(previous, t.Titer), AntibodyTiterRule.Step(t.Titer), t.SpecimenId,
                    t.SpecimenId is long id ? accessions.GetValueOrDefault(id) : null,
                    t.Method, t.TestedUtc, t.RecordedBy, t.Comment, voided, t.VoidReason));
                if (!voided) previous = t.Titer;
            }

            ordered.Reverse();
            result.AddRange(ordered);
        }

        return result;
    }

    public async Task<OperationResult<AntibodyTiter>> RecordAsync(long patientId, RecordTiterRequest request, CancellationToken ct = default)
    {
        var patient = await _patients.GetByIdAsync(patientId, ct);
        if (patient is null) return OperationResult<AntibodyTiter>.Fail("Patient not found.");
        var use = PatientMergeRule.EvaluateClinicalUse(patient.Status);
        if (use.Severity == RuleSeverity.HardStop) return OperationResult<AntibodyTiter>.Fail(use.Message);
        if (string.IsNullOrWhiteSpace(request.AntibodyName)) return OperationResult<AntibodyTiter>.Fail("Enter the antibody.");
        if (!AntibodyTiterRule.IsValid(request.Titer)) return OperationResult<AntibodyTiter>.Fail("Enter a doubling titer: 0, 1, 2, 4, 8 and so on.");
        if (request.TestedUtc > _clock.UtcNow.AddMinutes(5)) return OperationResult<AntibodyTiter>.Fail("The test time is in the future.");
        if (request.SpecimenId is long specimenId)
        {
            var specimen = await _specimens.GetByIdAsync(specimenId, ct);
            if (specimen is null || specimen.PatientId != patientId) return OperationResult<AntibodyTiter>.Fail("That specimen is not this patient's.");
            if (specimen.Status != SpecimenStatus.Accepted) return OperationResult<AntibodyTiter>.Fail($"Specimen {specimen.AccessionNumber} is {specimen.Status}.");
        }

        var row = new AntibodyTiter
        {
            PatientId = patientId,
            SpecimenId = request.SpecimenId,
            AntibodyName = request.AntibodyName.Trim(),
            Titer = request.Titer,
            Method = Clean(request.Method),
            TestedUtc = request.TestedUtc,
            RecordedBy = _currentUser.UserName,
            Comment = Clean(request.Comment)
        };
        await _titers.AddAsync(row, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<AntibodyTiter>.Ok(row);
    }

    public async Task<OperationResult<AntibodyTiter>> VoidAsync(long patientId, long id, string? reason, CancellationToken ct = default)
    {
        var row = await _titers.GetByIdAsync(id, ct);
        if (row is null || row.PatientId != patientId) return OperationResult<AntibodyTiter>.Fail("Titer not found.");
        if (row.VoidedUtc is not null) return OperationResult<AntibodyTiter>.Fail("This titer is already voided.");
        if (string.IsNullOrWhiteSpace(reason)) return OperationResult<AntibodyTiter>.Fail("Enter a reason.");
        (row.VoidedUtc, row.VoidedBy, row.VoidReason) = (_clock.UtcNow, _currentUser.UserName, reason.Trim());
        _titers.Update(row);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<AntibodyTiter>.Ok(row);
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
