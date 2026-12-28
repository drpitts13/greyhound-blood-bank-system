namespace BloodBankLIS.Domain.Enums;

/// <summary>Which ABO/Rh type products must suit at this point of a transplant.</summary>
public enum TransplantPhase
{
    /// <summary>Before transplant: products suit the recipient's original type.</summary>
    BeforeTransplant = 0,

    /// <summary>Red cells of both types may be present: products suit both types.</summary>
    Transition = 1,

    /// <summary>The donor type is established: products suit the donor type.</summary>
    DonorEstablished = 2
}

public enum HistoricalImportStatus
{
    Pending = 0,
    Accepted = 1,
    Rejected = 2
}
