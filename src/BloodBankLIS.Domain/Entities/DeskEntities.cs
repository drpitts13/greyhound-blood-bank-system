using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Entities;

/// <summary>One stretch of time worked on paper, open until every form is entered and checked.</summary>
public class DowntimeOutage : BaseEntity
{
    public string Description { get; set; } = string.Empty;
    public DateTime StartedUtc { get; set; }
    public DateTime? EndedUtc { get; set; }

    /// <summary>How many paper forms were handed out and used. Compared with the forms entered.</summary>
    public int? FormsUsed { get; set; }
    public string OpenedBy { get; set; } = string.Empty;
    public DateTime? ClosedUtc { get; set; }
    public string? ClosedBy { get; set; }
    public string? CloseComment { get; set; }
}

/// <summary>What one line of a paper form says, kept as written even when it cannot be filed yet.</summary>
public class DowntimeEntry : BaseEntity
{
    public long OutageId { get; set; }
    public DowntimeOutage? Outage { get; set; }
    public string FormNumber { get; set; } = string.Empty;
    public DowntimeEntryKind Kind { get; set; }
    public DowntimeEntryStatus Status { get; set; }
    public DateTime OccurredUtc { get; set; }
    public string UnitNumber { get; set; } = string.Empty;
    public string? ScanJson { get; set; }
    public string? Mrn { get; set; }
    public string? DateOfBirth { get; set; }
    public string PerformedBy { get; set; } = string.Empty;
    public string? SecondVerifier { get; set; }
    public string? Location { get; set; }
    public string? Comment { get; set; }

    // Issue
    public IssueType IssueType { get; set; }
    public string? OverrideReason { get; set; }
    public string? AuthorizedBy { get; set; }

    // Return
    public string? ReturnReason { get; set; }
    public bool TemperatureAcceptable { get; set; }
    public bool SealAcceptable { get; set; }
    public bool AppearanceAcceptable { get; set; }

    // Transfusion
    public TransfusionDisposition Disposition { get; set; }
    public DateTime? StopUtc { get; set; }
    public decimal? VolumeTransfused { get; set; }
    public bool ReactionSuspected { get; set; }

    public string EnteredBy { get; set; } = string.Empty;
    public DateTime EnteredUtc { get; set; }

    /// <summary>Why the last attempt to file it was refused.</summary>
    public string? Problem { get; set; }
    public DateTime? FiledUtc { get; set; }
    public long? IssueId { get; set; }
    public string? CheckedBy { get; set; }
    public DateTime? CheckedUtc { get; set; }
    public string? SetAsideReason { get; set; }
}

/// <summary>A request to thaw, wash, irradiate, or divide a unit. The work itself is recorded as a modification.</summary>
public class PreparationTask : BaseEntity
{
    public long BloodUnitId { get; set; }
    public ModificationType Type { get; set; }
    public DateTime NeededByUtc { get; set; }
    public string? Comment { get; set; }
    public string RequestedBy { get; set; } = string.Empty;
    public DateTime RequestedUtc { get; set; }
    public DateTime? StartedUtc { get; set; }
    public string? StartedBy { get; set; }
    public int? Minutes { get; set; }
    public DateTime? CancelledUtc { get; set; }
    public string? CancelledBy { get; set; }
    public string? CancelReason { get; set; }
}

/// <summary>A supervisor's sign-off on one override or emergency release.</summary>
public class OverrideReview : BaseEntity
{
    public long OverrideId { get; set; }
    public OverrideSignOffOutcome Outcome { get; set; }
    public string? Comment { get; set; }
    public long? DeviationId { get; set; }
    public string ReviewedBy { get; set; } = string.Empty;
    public DateTime ReviewedUtc { get; set; }
}
