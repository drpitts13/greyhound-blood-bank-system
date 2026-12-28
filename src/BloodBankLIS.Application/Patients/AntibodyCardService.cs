using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Application.Patients;

public sealed record AntibodyCardModel(
    string PatientName,
    string MedicalRecordNumber,
    DateOnly DateOfBirth,
    string? BloodType,
    IReadOnlyList<string> Antibodies,
    IReadOnlyList<string> Requirements,
    DateTime PrintedUtc,
    string PrintedBy);

public interface IAntibodyCardRenderer
{
    byte[] ToPdf(AntibodyCardModel model);
}

/// <summary>The wallet card and letter a patient with antibodies carries to other hospitals.</summary>
public sealed class AntibodyCardService
{
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<AntibodyHistory> _antibodies;
    private readonly IRepository<PatientBloodTypeHistory> _bloodTypes;
    private readonly IRepository<SpecialTransfusionRequirement> _requirements;
    private readonly IAntibodyCardRenderer _renderer;
    private readonly IAuditWriter _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public AntibodyCardService(
        IRepository<Patient> patients,
        IRepository<AntibodyHistory> antibodies,
        IRepository<PatientBloodTypeHistory> bloodTypes,
        IRepository<SpecialTransfusionRequirement> requirements,
        IAntibodyCardRenderer renderer,
        IAuditWriter audit,
        IUnitOfWork unitOfWork,
        IClock clock,
        ICurrentUser currentUser)
    {
        _patients = patients;
        _antibodies = antibodies;
        _bloodTypes = bloodTypes;
        _requirements = requirements;
        _renderer = renderer;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    public async Task<Common.OperationResult<byte[]>> PrintAsync(long patientId, CancellationToken ct = default)
    {
        var patient = await _patients.GetByIdAsync(patientId, ct);
        if (patient is null || patient.Status == PatientStatus.Merged)
        {
            return Common.OperationResult<byte[]>.Fail(patient is null
                ? "Patient not found."
                : "This record is merged. Print the card from the surviving record.");
        }

        // An antibody once identified stays on the card even when it can no longer be detected. One only
        // suspected does not: other hospitals would read it as identified.
        var antibodies = (await _antibodies.ListAsync(a => a.PatientId == patientId, ct))
            .Where(a => a.Status != AntibodyStatus.Suspected)
            .Select(a => a.IsActive ? a.AntibodySpecificity : $"{a.AntibodySpecificity} (past; may not be detectable now)")
            .Distinct(StringComparer.Ordinal).Order(StringComparer.OrdinalIgnoreCase).ToList();
        if (antibodies.Count == 0)
        {
            return Common.OperationResult<byte[]>.Fail("There is no identified antibody on this record to put on a card.");
        }

        var now = _clock.UtcNow;
        var type = await _bloodTypes.FirstOrDefaultAsync(h => h.PatientId == patientId && h.IsCurrent, ct);
        var requirements = (await _requirements.ListAsync(r => r.PatientId == patientId && r.IsActive, ct))
            .Where(r => SpecialRequirementCatalog.IsClinicallyActive(r.IsActive, r.EffectiveUtc, r.ExpiresUtc, now))
            .Select(r => r.AntigenCode is null ? Words(r.RequirementType.ToString()) : $"{Words(r.RequirementType.ToString())}: {r.AntigenCode}")
            .Distinct().ToList();

        var pdf = _renderer.ToPdf(new AntibodyCardModel(
            $"{patient.LastName}, {patient.FirstName}", patient.MedicalRecordNumber, patient.DateOfBirth,
            type is { BloodType.IsKnown: true } ? TypeText(type.BloodType) : null,
            antibodies, requirements, now, _currentUser.UserName));
        _audit.Record(AuditEventType.PatientAccess, nameof(Patient), patientId,
            newValue: new { Antibodies = antibodies, Requirements = requirements }, reason: "Antibody card printed.");
        await _unitOfWork.SaveChangesAsync(ct);
        return Common.OperationResult<byte[]>.Ok(pdf);
    }

    private static string TypeText(AboRh type) => $"{type.Abo} {(type.Rh == RhType.Positive ? "Positive" : "Negative")}";

    private static string Words(string name) =>
        string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) && !char.IsUpper(name[i - 1]) ? $" {char.ToLowerInvariant(c)}" : c.ToString()));
}
