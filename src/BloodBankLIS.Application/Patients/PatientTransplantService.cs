using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Patients;

public sealed record SaveTransplantRequest(
    AboGroup RecipientAbo,
    RhType RecipientRh,
    AboGroup DonorAbo,
    RhType DonorRh,
    DateOnly? TransplantDate,
    TransplantPhase Phase,
    string Reason);

public sealed record EndTransplantRequest(string Reason);

public sealed record PatientTransplantDto(
    long Id,
    string RecipientType,
    string DonorType,
    AboGroup RecipientAbo,
    RhType RecipientRh,
    AboGroup DonorAbo,
    RhType DonorRh,
    DateOnly? TransplantDate,
    TransplantPhase Phase,
    string PhaseLabel,
    string ProductsMustSuit,
    DateTime PhaseSetUtc,
    string PhaseSetBy,
    string Reason,
    bool IsActive)
{
    public static PatientTransplantDto From(PatientTransplant t) => new(
        t.Id, t.RecipientType.ToString(), t.DonorType.ToString(),
        t.RecipientAbo, t.RecipientRh, t.DonorAbo, t.DonorRh,
        t.TransplantDate, t.Phase, TransplantPhaseRule.Label(t.Phase),
        string.Join(" and ", TransplantPhaseRule.TypesToMatch(new(t.RecipientType, t.DonorType, t.Phase)).Select(m => $"{m.Type} ({m.Label})")),
        t.PhaseSetUtc, t.PhaseSetBy, t.Reason, t.IsActive);
}

/// <summary>Records a patient's transplant and its phase. Allocation and issue read the active one.</summary>
public sealed class PatientTransplantService
{
    private readonly IRepository<PatientTransplant> _transplants;
    private readonly IRepository<Patient> _patients;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public PatientTransplantService(
        IRepository<PatientTransplant> transplants,
        IRepository<Patient> patients,
        IUnitOfWork unitOfWork,
        IClock clock,
        ICurrentUser currentUser)
    {
        _transplants = transplants;
        _patients = patients;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    public static async Task<IReadOnlyList<TransplantPhaseRule.Transplant>> LoadActiveAsync(
        IRepository<PatientTransplant>? transplants, long patientId, CancellationToken ct) =>
        transplants is null
            ? []
            : (await transplants.ListAsync(t => t.PatientId == patientId && t.IsActive, ct))
                .Select(t => new TransplantPhaseRule.Transplant(t.RecipientType, t.DonorType, t.Phase))
                .ToList();

    public async Task<IReadOnlyList<PatientTransplantDto>> ListAsync(long patientId, CancellationToken ct = default) =>
        (await _transplants.ListAsync(t => t.PatientId == patientId, ct))
            .OrderByDescending(t => t.IsActive).ThenByDescending(t => t.Id)
            .Select(PatientTransplantDto.From)
            .ToList();

    /// <summary>Adds the active transplant, or changes it when one is already active.</summary>
    public async Task<OperationResult<PatientTransplantDto>> SaveAsync(
        long patientId, SaveTransplantRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.RecipientAbo == AboGroup.Unknown || request.RecipientRh == RhType.Unknown
            || request.DonorAbo == AboGroup.Unknown || request.DonorRh == RhType.Unknown)
        {
            return OperationResult<PatientTransplantDto>.Fail("Enter the full ABO/Rh of the recipient and the donor.");
        }

        if (!Enum.IsDefined(request.Phase) || string.IsNullOrWhiteSpace(request.Reason))
        {
            return OperationResult<PatientTransplantDto>.Fail("Choose a phase and give the reason or source for it.");
        }

        var patient = await _patients.GetByIdAsync(patientId, ct);
        if (patient is null)
        {
            return OperationResult<PatientTransplantDto>.Fail("Patient not found.");
        }

        var clinical = PatientMergeRule.EvaluateClinicalUse(patient.Status);
        if (clinical.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<PatientTransplantDto>.Fail(clinical.Message);
        }

        var active = (await _transplants.ListAsync(t => t.PatientId == patientId && t.IsActive, ct)).OrderBy(t => t.Id).LastOrDefault();
        var row = active is null ? new PatientTransplant { PatientId = patientId } : (await _transplants.GetByIdAsync(active.Id, ct))!;
        if (active is null || row.Phase != request.Phase)
        {
            row.PhaseSetUtc = _clock.UtcNow;
            row.PhaseSetBy = _currentUser.UserName;
        }

        row.RecipientAbo = request.RecipientAbo;
        row.RecipientRh = request.RecipientRh;
        row.DonorAbo = request.DonorAbo;
        row.DonorRh = request.DonorRh;
        row.TransplantDate = request.TransplantDate;
        row.Phase = request.Phase;
        row.Reason = request.Reason.Trim();
        if (active is null) await _transplants.AddAsync(row, ct);
        else _transplants.Update(row);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<PatientTransplantDto>.Ok(PatientTransplantDto.From(row));
    }

    /// <summary>Stops the phase checks. The record stays on the chart.</summary>
    public async Task<OperationResult<PatientTransplantDto>> EndAsync(
        long patientId, long id, string? reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return OperationResult<PatientTransplantDto>.Fail("A reason is required.");
        }

        var row = await _transplants.GetByIdAsync(id, ct);
        if (row is null || row.PatientId != patientId || !row.IsActive)
        {
            return OperationResult<PatientTransplantDto>.Fail("No active transplant record was found.");
        }

        row.IsActive = false;
        row.Reason = reason.Trim();
        _transplants.Update(row);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<PatientTransplantDto>.Ok(PatientTransplantDto.From(row));
    }
}
