using System.Globalization;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

public static class DueRule
{
    /// <summary>Days ahead of a due date that work starts to show as due soon.</summary>
    public const int DefaultSoonDays = 30;

    public static DueState State(DateOnly? due, DateOnly today, int soonDays) =>
        due is null ? DueState.Current
        : due < today ? DueState.Overdue
        : due.Value.DayNumber - today.DayNumber <= soonDays ? DueState.DueSoon
        : DueState.Current;
}

public static class DeviationCapaRule
{
    public static bool IsOpen(DeviationTask task) => task.CompletedUtc is null && task.CancelledUtc is null;

    /// <summary>Why the deviation cannot be closed, or null.</summary>
    public static string? CloseProblem(IEnumerable<DeviationTask> tasks)
    {
        var open = tasks.Count(IsOpen);
        return open == 0 ? null : open == 1 ? "One task is still open. Finish or cancel it before you close this." : $"{open} tasks are still open. Finish or cancel them before you close this.";
    }

    /// <summary>What is late on this deviation, or null. A closed one is late only when its effectiveness check is.</summary>
    public static string? Overdue(Deviation deviation, IEnumerable<DeviationTask> tasks, DateOnly today)
    {
        if (deviation.Effectiveness == EffectivenessResult.NotChecked && deviation.EffectivenessDueOn < today) return $"The effectiveness check was due {deviation.EffectivenessDueOn:yyyy-MM-dd}.";
        if (deviation.Status == DeviationStatus.Closed) return null;
        var late = tasks.Where(t => IsOpen(t) && t.DueOn < today).ToList();
        if (late.Count > 0) return late.Count == 1 ? $"A task was due {late[0].DueOn:yyyy-MM-dd}." : $"{late.Count} tasks are past due.";
        return deviation.DueOn < today ? $"It was due {deviation.DueOn:yyyy-MM-dd}." : null;
    }
}

public static class EquipmentRule
{
    /// <summary>The next due date counts from the day the work was done, not from the day it was due.</summary>
    public static DateOnly NextDue(DateOnly performedOn, int intervalDays) => performedOn.AddDays(intervalDays);

    public static string? RecordProblem(EquipmentItem item, DateOnly performedOn, DateOnly today) =>
        item.Status == EquipmentStatus.Retired ? "This item is retired."
        : performedOn > today ? "The work date cannot be in the future."
        : null;
}

public static class CompetencyRule
{
    public static DateOnly? Expires(DateOnly assessedOn, int validMonths) => validMonths <= 0 ? null : assessedOn.AddMonths(validMonths);

    /// <summary>
    /// The newest assessment decides. A failed one leaves the person without a current assessment, even
    /// when an older pass has not expired.
    /// </summary>
    public static (DueState State, CompetencyRecord? Latest) Evaluate(IEnumerable<CompetencyRecord> records, DateOnly today, int soonDays)
    {
        var latest = records.Where(r => r.VoidedUtc is null).OrderByDescending(r => r.AssessedOn).ThenByDescending(r => r.Id).FirstOrDefault();
        return latest is not { Passed: true } ? (DueState.Missing, latest) : (DueRule.State(latest.ExpiresOn, today, soonDays), latest);
    }
}

/// <summary>Turns a reaction grade written by hand into a number so runs can be drawn on one scale.</summary>
public static class QcGradeRule
{
    /// <summary>0 for negative, 0.5 for weak, 1 to 4 for graded reactions. Null when the text is something else.</summary>
    public static decimal? Parse(string? text)
    {
        var value = text?.Trim().ToLowerInvariant().Replace(" ", string.Empty) ?? string.Empty;
        if (value is "0" or "neg" or "negative" or "nr" or "nonreactive") return 0;
        if (value is "w" or "w+" or "+w" or "wk" or "weak" or "+/-") return 0.5m;
        return value.Length == 2 && value[1] == '+' && value[0] is >= '1' and <= '4' ? value[0] - '0' : null;
    }
}

public static class ReportScheduleRule
{
    public static string? Problem(ReportFrequency frequency, int day, int hour, int keepCount, int daysBack) =>
        hour is < 0 or > 23 ? "Choose an hour from 0 to 23."
        : frequency == ReportFrequency.Weekly && day is < 0 or > 6 ? "Choose a day of the week."
        : frequency == ReportFrequency.Monthly && day is < 1 or > 28 ? "Choose a day of the month from 1 to 28."
        : keepCount is < 1 or > 366 ? "Keep between 1 and 366 files."
        : daysBack is < 1 or > 366 ? "Cover between 1 and 366 days."
        : null;

    /// <summary>The first run after a moment. Runs missed while the system was off are not made up one by one.</summary>
    public static DateTime Next(ReportFrequency frequency, int day, int hour, DateTime afterUtc)
    {
        // Counted on the facility clock, so a 6:00 report stays at 6:00 when the clocks change.
        var next = FacilityTime.ToLocal(afterUtc).Date.AddHours(hour);
        while (FacilityTime.ToUtc(next) <= DateTime.SpecifyKind(afterUtc, DateTimeKind.Utc)
            || (frequency == ReportFrequency.Weekly && (int)next.DayOfWeek != day)
            || (frequency == ReportFrequency.Monthly && next.Day != day)) next = next.AddDays(1);
        return FacilityTime.ToUtc(next);
    }
}

public static class InterfaceRetryRule
{
    public const int DefaultDelaySeconds = 30;
    public static readonly TimeSpan Longest = TimeSpan.FromHours(1);

    /// <summary>The wait doubles after each failed try and never passes an hour.</summary>
    public static TimeSpan Delay(int failedTries, int? firstDelaySeconds)
    {
        var first = firstDelaySeconds is > 0 ? firstDelaySeconds.Value : DefaultDelaySeconds;
        var seconds = first * Math.Pow(2, Math.Clamp(failedTries - 1, 0, 20));
        return seconds >= Longest.TotalSeconds ? Longest : TimeSpan.FromSeconds(seconds);
    }
}

public static class QualityIndicatorRule
{
    public static string Name(QualityIndicator indicator) => indicator switch
    {
        QualityIndicator.WastedUnits => "Units discarded",
        QualityIndicator.WastagePercent => "Discarded, % of units discarded or transfused",
        QualityIndicator.CrossmatchToTransfusion => "Crossmatched per unit transfused",
        QualityIndicator.DeviationsReported => "Deviations reported",
        QualityIndicator.TurnaroundOnTimePercent => "Results on time, %",
        QualityIndicator.ReactionsPerThousand => "Reactions reported per 1,000 units transfused",
        _ => indicator.ToString()
    };

    /// <summary>Only on-time results are better when the number is higher.</summary>
    public static bool HigherIsBetter(QualityIndicator indicator) => indicator == QualityIndicator.TurnaroundOnTimePercent;

    public static bool? MeetsTarget(QualityIndicator indicator, decimal? value, decimal? target) =>
        value is null || target is null ? null : HigherIsBetter(indicator) ? value >= target : value <= target;

    public static decimal? Percent(int part, int whole) => whole == 0 ? null : Math.Round(100m * part / whole, 1);

    public static decimal? PerThousand(int part, int whole) => whole == 0 ? null : Math.Round(1000m * part / whole, 2);

    public static string Text(decimal? value) => value?.ToString("0.##", CultureInfo.InvariantCulture) ?? "—";
}

/// <summary>Notices rows removed from the end of the trail, which the chain alone cannot show.</summary>
public static class AuditTrailLossRule
{
    public static string? Problem(AuditChainCheck? lastGood, int rowsNow, bool lastTipStillThere) =>
        lastGood is null ? null
        : lastGood.TipHash is not null && !lastTipStillThere ? $"The newest audit row at the check on {lastGood.CheckedUtc.FacilityStamp()} is gone."
        : rowsNow < lastGood.RowsChecked ? $"There are {rowsNow} audit rows, fewer than the {lastGood.RowsChecked} at the check on {lastGood.CheckedUtc.FacilityStamp()}."
        : null;
}
