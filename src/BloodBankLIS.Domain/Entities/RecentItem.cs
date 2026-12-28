using BloodBankLIS.Domain.Common;

namespace BloodBankLIS.Domain.Entities;

/// <summary>A patient or unit a user opened, one row per user and record. The audit trail remains the access record.</summary>
public class RecentItem : BaseEntity, IUserInterfaceState
{
    public string UserName { get; set; } = string.Empty;

    /// <summary>"Patient" or "Unit".</summary>
    public string Kind { get; set; } = string.Empty;

    public long RecordId { get; set; }

    public DateTime OpenedUtc { get; set; }
}
