namespace BloodBankLIS.Domain.Enums;

public enum CriticalRuleKind
{
    /// <summary>A verified result of one test equals the listed text.</summary>
    ResultEquals = 0,

    /// <summary>An ABO/Rh result disagrees with the patient's recorded type.</summary>
    AboRhDiscrepancy = 1,

    /// <summary>A crossmatch was recorded as incompatible.</summary>
    IncompatibleCrossmatch = 2
}

public enum CriticalNoticeOutcome
{
    Notified = 0,

    /// <summary>Nobody could be reached. The result stays on the list.</summary>
    AttemptFailed = 1,

    /// <summary>A notification is not needed. A reason is required.</summary>
    NotRequired = 2
}

public enum SendOutStatus
{
    Sent = 0,
    Resulted = 1,
    Cancelled = 2
}

public enum SurgicalCaseStatus
{
    Scheduled = 0,
    Completed = 1,
    Cancelled = 2
}
