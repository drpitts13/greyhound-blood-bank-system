using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Domain.Entities;

/// <summary>
/// A hematopoietic transplant on a patient's record. The phase is set by a person, never
/// worked out from a date or a result. Changes keep the prior values in the audit trail.
/// </summary>
public class PatientTransplant : BaseEntity
{
    public long PatientId { get; set; }

    public AboGroup RecipientAbo { get; set; }

    public RhType RecipientRh { get; set; }

    public AboGroup DonorAbo { get; set; }

    public RhType DonorRh { get; set; }

    public DateOnly? TransplantDate { get; set; }

    public TransplantPhase Phase { get; set; }

    public DateTime PhaseSetUtc { get; set; }

    public string PhaseSetBy { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public AboRh RecipientType => new(RecipientAbo, RecipientRh);

    public AboRh DonorType => new(DonorAbo, DonorRh);
}
