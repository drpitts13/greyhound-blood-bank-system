namespace BloodBankLIS.Domain.Enums;

public enum DowntimeEntryKind
{
    Issue = 0,
    Return = 1,
    Transfusion = 2
}

public enum DowntimeEntryStatus
{
    /// <summary>Entered, but the record it describes could not be filed yet.</summary>
    Waiting = 0,
    Filed = 1,
    SetAside = 2
}

public enum OverrideSignOffOutcome
{
    Accepted = 0,

    /// <summary>Opens a deviation.</summary>
    NeedsFollowUp = 1
}

public enum HoldState
{
    Current = 0,
    EndsSoon = 1,
    Ended = 2
}
