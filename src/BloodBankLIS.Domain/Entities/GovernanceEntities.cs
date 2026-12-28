using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Entities;

/// <summary>
/// A change to a clinical setting that waits for a second person. The change is kept as it was sent
/// and is carried out only when it is approved.
/// </summary>
public class HeldChange : BaseEntity
{
    public string Area { get; set; } = string.Empty;

    /// <summary>What was changed, such as the name and code of a test.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>What is done to it, such as "Change" or "Make active".</summary>
    public string ActionName { get; set; } = string.Empty;

    public string Method { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public string? BodyJson { get; set; }

    /// <summary>The record as it was when the change was asked for. Null for a new record.</summary>
    public string? BeforeJson { get; set; }

    /// <summary>The record as the change would leave it, from a trial that was undone.</summary>
    public string? AfterJson { get; set; }

    public string? Reason { get; set; }

    public string RequestedBy { get; set; } = string.Empty;

    public DateTime RequestedUtc { get; set; }

    public HeldChangeState State { get; set; }

    public string? DecidedBy { get; set; }

    public DateTime? DecidedUtc { get; set; }

    public string? DecisionReason { get; set; }

    public long? SignatureId { get; set; }
}

/// <summary>What someone recorded about one line of the go-live checklist.</summary>
public class SetupSignOff : BaseEntity
{
    public string ItemKey { get; set; } = string.Empty;

    public SetupAnswer Answer { get; set; }

    public string? Note { get; set; }

    public string AnsweredBy { get; set; } = string.Empty;

    public DateTime AnsweredUtc { get; set; }
}

/// <summary>One try at reading a backup back into a separate copy of the database.</summary>
public class RestoreTest : BaseEntity
{
    public long DatabaseBackupId { get; set; }

    public DatabaseBackup? Backup { get; set; }

    public string Trigger { get; set; } = string.Empty;

    public string RequestedBy { get; set; } = string.Empty;

    public DateTime StartedUtc { get; set; }

    public DateTime? CompletedUtc { get; set; }

    public bool Passed { get; set; }

    /// <summary>What was compared, or what went wrong.</summary>
    public string Detail { get; set; } = string.Empty;
}

/// <summary>One person opened one patient's chart. Written once for each stretch of use, not for each click. The row is itself the record, so saving it writes no audit event.</summary>
public class ChartAccess : BaseEntity
{
    public long PatientId { get; set; }

    public Patient? Patient { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string? Workstation { get; set; }

    public DateTime OpenedUtc { get; set; }
}

/// <summary>A periodic review of who has access and which roles they hold.</summary>
public class AccessReview : BaseEntity
{
    public string StartedBy { get; set; } = string.Empty;

    public DateTime StartedUtc { get; set; }

    public string? FinishedBy { get; set; }

    public DateTime? FinishedUtc { get; set; }

    public string? CancelReason { get; set; }

    public long? SignatureId { get; set; }

    public ICollection<AccessReviewItem> Items { get; set; } = new List<AccessReviewItem>();
}

/// <summary>One account in a review, as it stood when the review started.</summary>
public class AccessReviewItem : BaseEntity
{
    public long AccessReviewId { get; set; }

    public AccessReview? Review { get; set; }

    public long UserId { get; set; }

    public User? User { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Roles { get; set; } = string.Empty;

    public DateTime? LastLoginUtc { get; set; }

    public AccountDecision Decision { get; set; }

    public string? Note { get; set; }

    public string? DecidedBy { get; set; }

    public DateTime? DecidedUtc { get; set; }
}
