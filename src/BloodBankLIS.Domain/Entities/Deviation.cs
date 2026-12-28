using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Entities;

/// <summary>
/// Quality-system deviation / nonconformance (AABB Standard 7). Linked to the
/// clinical or interface record that triggered it; CAPA status is tracked here.
/// </summary>
public class Deviation : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DeviationSeverity Severity { get; set; } = DeviationSeverity.Minor;

    public DeviationStatus Status { get; set; } = DeviationStatus.Open;

    public string? ContextType { get; set; }

    public long? ContextId { get; set; }

    public string? CorrectiveAction { get; set; }

    public string ReportedBy { get; set; } = "system";

    public DateTime ReportedUtc { get; set; }

    public string? ClosedBy { get; set; }

    public DateTime? ClosedUtc { get; set; }

    /// <summary>User name of the person who sees the corrective action through.</summary>
    public string? Owner { get; set; }

    public string? RootCause { get; set; }

    public DateOnly? DueOn { get; set; }

    /// <summary>When to look again and decide whether the action worked.</summary>
    public DateOnly? EffectivenessDueOn { get; set; }

    public EffectivenessResult Effectiveness { get; set; } = EffectivenessResult.NotChecked;

    public string? EffectivenessNotes { get; set; }

    public string? EffectivenessCheckedBy { get; set; }

    public DateTime? EffectivenessCheckedUtc { get; set; }
}
