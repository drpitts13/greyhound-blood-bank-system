using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Entities;

/// <summary>A recorded consent to transfusion, or a refusal. It informs staff and never blocks an issue.</summary>
public class TransfusionConsent : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }
    public ConsentKind Kind { get; set; }

    /// <summary>Component classes it covers, comma separated. Empty means every blood product.</summary>
    public string Components { get; set; } = string.Empty;
    public DateTime SignedUtc { get; set; }

    /// <summary>Last day it applies. Null means until someone ends it.</summary>
    public DateOnly? LastDay { get; set; }
    public string ObtainedBy { get; set; } = string.Empty;
    public string? Comment { get; set; }
    public string RecordedBy { get; set; } = "system";
    public DateTime? EndedUtc { get; set; }
    public string? EndedBy { get; set; }
    public string? EndReason { get; set; }
}

/// <summary>Ties a newborn's chart to the mother's. The row belongs to the newborn.</summary>
public class MaternalLink : BaseEntity, IPatientOwned
{
    /// <summary>The newborn.</summary>
    public long PatientId { get; set; }
    public long MotherPatientId { get; set; }
    public string LinkedBy { get; set; } = "system";
    public DateTime? EndedUtc { get; set; }
    public string? EndedBy { get; set; }
    public string? EndReason { get; set; }
}

/// <summary>Cord blood testing as observed. It does not post the newborn's blood type.</summary>
public class CordBloodWorkup : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }
    public long? SpecimenId { get; set; }
    public AboGroup Abo { get; set; }
    public RhType Rh { get; set; }
    public DatWorkupResult Dat { get; set; }
    public string? DatDetail { get; set; }
    public string? Comment { get; set; }
    public DatElutionWorkupStatus Status { get; set; }
    public string RecordedBy { get; set; } = "system";
    public string? CompletedBy { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public string? VoidedBy { get; set; }
    public DateTime? VoidedUtc { get; set; }
    public string? VoidReason { get; set; }
}

/// <summary>A red cell genotype report from an outside laboratory. A second person accepts it.</summary>
public class GenotypeReport : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }
    public string Laboratory { get; set; } = string.Empty;
    public string ReportNumber { get; set; } = string.Empty;
    public DateOnly ReportedOn { get; set; }
    public GenotypeStatus Status { get; set; }
    public string EnteredBy { get; set; } = "system";
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedUtc { get; set; }

    /// <summary>What the review did, or why the report was rejected.</summary>
    public string? ReviewNote { get; set; }
    public List<GenotypeFinding> Findings { get; set; } = [];
}

public class GenotypeFinding : BaseEntity
{
    public long GenotypeReportId { get; set; }
    public long BloodAttributeDefinitionId { get; set; }
    public AntigenResult Predicted { get; set; }
    public string? Allele { get; set; }
}

/// <summary>Platelet counts around one platelet transfusion.</summary>
public class PlateletResponse : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }
    public long? TransfusionEventId { get; set; }
    public string? UnitNumber { get; set; }
    public DateTime TransfusedUtc { get; set; }

    /// <summary>Counts in units of 10^9 per liter, which is the same number as 10^3 per microliter.</summary>
    public decimal CountBefore { get; set; }
    public decimal CountAfter { get; set; }
    public DateTime AfterUtc { get; set; }
    public decimal BodySurfaceArea { get; set; }

    /// <summary>Platelets given, in units of 10^11.</summary>
    public decimal PlateletsGiven { get; set; }
    public string? Comment { get; set; }
    public string RecordedBy { get; set; } = "system";
    public DateTime? VoidedUtc { get; set; }
    public string? VoidedBy { get; set; }
    public string? VoidReason { get; set; }
}

/// <summary>A value from another laboratory, such as a hemoglobin. It is shown, not verified here.</summary>
public class PatientLabValue : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public string? Unit { get; set; }
    public DateTime CollectedUtc { get; set; }

    /// <summary>The message control id, or null when a person typed it in.</summary>
    public string? MessageControlId { get; set; }
    public string RecordedBy { get; set; } = "system";
}

/// <summary>A standing plan for a patient transfused again and again. It creates no order by itself.</summary>
public class TransfusionCarePlan : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public long ProductTypeId { get; set; }
    public int Quantity { get; set; } = 1;
    public int IntervalDays { get; set; }
    public DateOnly NextDue { get; set; }
    public string? Instructions { get; set; }
    public string SavedBy { get; set; } = "system";
    public DateTime? EndedUtc { get; set; }
    public string? EndedBy { get; set; }
    public string? EndReason { get; set; }
}

/// <summary>Adsorption of a patient's plasma, recorded as observed. It does not identify antibodies.</summary>
public class AdsorptionWorkup : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }
    public long? SpecimenId { get; set; }
    public AdsorptionKind Kind { get; set; }
    public string Cells { get; set; } = string.Empty;
    public string? CellTreatment { get; set; }
    public int TimesAdsorbed { get; set; }
    public string? AdsorbedPlasmaResult { get; set; }
    public string? Comment { get; set; }
    public DatElutionWorkupStatus Status { get; set; }
    public string RecordedBy { get; set; } = "system";
    public string? CompletedBy { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public string? VoidedBy { get; set; }
    public DateTime? VoidedUtc { get; set; }
    public string? VoidReason { get; set; }
}

/// <summary>The follow-up after a specimen was rejected: who was told, and whether a new one is needed.</summary>
public class SpecimenRejection : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }
    public long SpecimenId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime RejectedUtc { get; set; }
    public string RejectedBy { get; set; } = "system";
    public string? NotifiedPerson { get; set; }
    public DateTime? NotifiedUtc { get; set; }
    public string? NotifiedBy { get; set; }
    public DateTime? ClosedUtc { get; set; }
    public string? ClosedBy { get; set; }
    public string? CloseReason { get; set; }
}
