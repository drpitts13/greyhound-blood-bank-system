using BloodBankLIS.Domain.Common;

namespace BloodBankLIS.Domain.Entities.Configuration;

/// <summary>
/// Admin catalog of why an order may be cancelled. Chart cancellation stores the code
/// and copies <see cref="Text"/> onto the order.
/// </summary>
public class OrderCancellationReason : BaseEntity
{
    public string Code { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    /// <summary>Loop 3 tick 192: a catch-all code such as Other can require a typed comment when an order is cancelled.</summary>
    public bool RequiresComment { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
