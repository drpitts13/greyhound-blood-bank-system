using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

/// <summary>When a unit held for a patient should be looked at again.</summary>
public static class HoldRule
{
    /// <summary>The time set on this hold, or the facility's usual length. Null when holds do not end.</summary>
    public static DateTime? EndsUtc(Allocation hold, int usualHours) =>
        hold.ExpiresUtc ?? (usualHours > 0 ? hold.AllocatedUtc.AddHours(usualHours) : null);

    public static HoldState State(DateTime? endsUtc, DateTime nowUtc, int noticeHours) =>
        endsUtc is not { } ends ? HoldState.Current
        : ends <= nowUtc ? HoldState.Ended
        : ends <= nowUtc.AddHours(noticeHours) ? HoldState.EndsSoon
        : HoldState.Current;

    public static string? ExtendProblem(DateTime untilUtc, DateTime nowUtc, DateTime unitExpiresUtc) =>
        untilUtc <= nowUtc ? "Choose a time in the future."
        : untilUtc > unitExpiresUtc ? "The unit expires before that time." : null;
}

/// <summary>What a paper form must say before it can be entered.</summary>
public static class DowntimeEntryRule
{
    public static string? Problem(DowntimeEntry e, DowntimeOutage outage, DateTime nowUtc)
    {
        if (outage.ClosedUtc is not null) return "This outage is closed.";
        if (string.IsNullOrWhiteSpace(e.FormNumber)) return "Enter the number of the paper form.";
        if (string.IsNullOrWhiteSpace(e.UnitNumber)) return "Enter the unit number.";
        if (string.IsNullOrWhiteSpace(e.PerformedBy)) return "Enter who did it on paper.";
        if (e.OccurredUtc > nowUtc) return "The time on the form is in the future.";
        if (e.OccurredUtc < outage.StartedUtc || e.OccurredUtc > (outage.EndedUtc ?? nowUtc)) return "The time on the form is outside this outage.";
        if (e.Kind != DowntimeEntryKind.Return && (string.IsNullOrWhiteSpace(e.Mrn) || string.IsNullOrWhiteSpace(e.DateOfBirth))) return "Enter the medical record number and date of birth from the form.";
        if (e.Kind == DowntimeEntryKind.Return && string.IsNullOrWhiteSpace(e.ReturnReason)) return "Enter why the unit came back.";
        if (e.Kind == DowntimeEntryKind.Transfusion && e.Disposition == TransfusionDisposition.Returned) return "Enter an unused unit as a return.";
        if (e.Kind == DowntimeEntryKind.Transfusion && e.StopUtc is { } stop && (stop < e.OccurredUtc || stop > nowUtc)) return "The stop time must be after the start and not in the future.";
        return null;
    }

    /// <summary>What still stands between an outage and closing it. Empty when it can close.</summary>
    public static IReadOnlyList<string> OpenPoints(DowntimeOutage outage, IReadOnlyCollection<DowntimeEntry> entries)
    {
        var points = new List<string>();
        if (outage.EndedUtc is null) points.Add("Enter when the outage ended.");
        if (outage.FormsUsed is null) points.Add("Enter how many paper forms were used.");
        if (entries.Count(e => e.Status == DowntimeEntryStatus.Waiting) is > 0 and var waiting) points.Add($"{waiting} {(waiting == 1 ? "entry is" : "entries are")} not filed.");
        if (entries.Count(e => e.Status == DowntimeEntryStatus.Filed && e.CheckedUtc is null) is > 0 and var unchecked_) points.Add($"{unchecked_} {(unchecked_ == 1 ? "entry has" : "entries have")} not been checked against the paper.");
        if (outage.FormsUsed is { } used && FormsEntered(entries) is var entered && entered != used) points.Add($"{used} forms were used and {entered} {(entered == 1 ? "is" : "are")} entered.");
        return points;
    }

    public static int FormsEntered(IEnumerable<DowntimeEntry> entries) => entries.Select(e => e.FormNumber.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count();
}

/// <summary>Who may sign off an override.</summary>
public static class OverrideSignOffRule
{
    public static string? Problem(Override row, OverrideSignOffOutcome outcome, string? comment, string reviewer) =>
        string.Equals(row.AuthorizedBy, reviewer, StringComparison.OrdinalIgnoreCase) || string.Equals(row.CreatedBy, reviewer, StringComparison.OrdinalIgnoreCase)
            ? "Someone who did not enter or authorize the override must review it."
            : outcome == OverrideSignOffOutcome.NeedsFollowUp && string.IsNullOrWhiteSpace(comment) ? "Say what needs follow-up." : null;
}

/// <summary>Where a unit being prepared stands.</summary>
public static class PreparationRule
{
    public static DateTime? ReadyUtc(PreparationTask task) => task.StartedUtc is { } start && task.Minutes is { } minutes ? start.AddMinutes(minutes) : null;

    /// <summary>Late when it is past the time needed, or cannot be ready by then.</summary>
    public static bool IsLate(PreparationTask task, DateTime nowUtc) => nowUtc > task.NeededByUtc || ReadyUtc(task) > task.NeededByUtc;
}
