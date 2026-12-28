namespace BloodBankLIS.Domain.Enums;

public enum HeldChangeState
{
    Waiting = 0,
    Applied = 1,
    Rejected = 2,
    Withdrawn = 3
}

public enum SetupAnswer
{
    Done = 0,
    NotNeeded = 1
}

/// <summary>What the reviewer decided about one account.</summary>
public enum AccountDecision
{
    Undecided = 0,
    Keep = 1,
    ChangeRoles = 2,
    TurnOff = 3
}
