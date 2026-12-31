using BloodBankLIS.Domain.Common;

namespace BloodBankLIS.Domain.Entities;

/// <summary>Entries one person typed on one page and has not saved. Deleted once saved, discarded, or 24 hours old. Never a record.</summary>
public class EntryDraft : BaseEntity, IUserInterfaceState
{
    public string UserName { get; set; } = string.Empty;

    /// <summary>The page, such as /patients/12?tab=visits.</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>The form's heading.</summary>
    public string Title { get; set; } = string.Empty;

    public string Fields { get; set; } = string.Empty;

    public DateTime TypedUtc { get; set; }
}
