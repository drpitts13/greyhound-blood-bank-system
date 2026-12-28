namespace BloodBankLIS.Domain.Enums;

public enum ProcedureVersionState
{
    Draft = 0,
    /// <summary>Approved, but not in force until a later day.</summary>
    Scheduled = 1,
    InForce = 2,
    Replaced = 3,
    Withdrawn = 4
}

public enum InspectionResult
{
    Meets = 0,
    Finding = 1,
    NotApplicable = 2
}
