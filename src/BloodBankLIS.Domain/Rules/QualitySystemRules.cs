using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

public static class ProcedureRule
{
    public const string ApproveAction = "procedure.approve";
    public const string ReadAction = "procedure.read";

    /// <summary>
    /// The approved version with the latest start day that has come. When that one was withdrawn nothing
    /// is in force, since an older version was already replaced.
    /// </summary>
    public static ProcedureVersion? InForce(IEnumerable<ProcedureVersion> versions, DateOnly today) =>
        versions.Where(v => v.ApprovedUtc is not null && v.EffectiveOn <= today).OrderByDescending(v => v.EffectiveOn).ThenByDescending(v => v.ApprovedUtc).ThenByDescending(v => v.Id).FirstOrDefault() is { WithdrawnUtc: null } v ? v : null;

    /// <summary>The version people should sign: one that is about to start, or else the one in force.</summary>
    public static ProcedureVersion? ToRead(IReadOnlyCollection<ProcedureVersion> versions, DateOnly today) =>
        versions.Where(v => State(v, versions, today) == ProcedureVersionState.Scheduled).OrderBy(v => v.EffectiveOn).ThenByDescending(v => v.Id).FirstOrDefault() ?? InForce(versions, today);

    public static ProcedureVersionState State(ProcedureVersion version, IEnumerable<ProcedureVersion> versions, DateOnly today) =>
        version.WithdrawnUtc is not null ? ProcedureVersionState.Withdrawn
        : version.ApprovedUtc is null ? ProcedureVersionState.Draft
        : version.EffectiveOn > today ? ProcedureVersionState.Scheduled
        : InForce(versions, today)?.Id == version.Id ? ProcedureVersionState.InForce
        : ProcedureVersionState.Replaced;

    public static DateOnly? ReviewDue(ProcedureVersion? inForce, int reviewMonths) =>
        inForce is null || reviewMonths <= 0 ? null : (inForce.ReviewedOn ?? inForce.EffectiveOn)?.AddMonths(reviewMonths);
}

public static class ProficiencyRule
{
    public static string? SubmitProblem(ProficiencySurvey survey, IReadOnlyCollection<ProficiencyResult> results) =>
        survey.SubmittedOn is not null ? "The results were already submitted."
        : results.Count == 0 ? "Add at least one sample first."
        : results.Any(r => string.IsNullOrWhiteSpace(r.Result) || r.TestedOn is null) ? "Every sample needs a result and the day it was tested."
        : null;
}

public static class InspectionRule
{
    public static string? FinishProblem(IReadOnlyCollection<InspectionAnswer> answers) =>
        answers.Count(a => a.Result is null) is > 0 and var left ? $"{left} question{(left == 1 ? " has" : "s have")} no answer."
        : answers.Any(a => a.Result == InspectionResult.Finding && string.IsNullOrWhiteSpace(a.Note)) ? "Say what was found for each finding."
        : null;

    /// <summary>One question on each line. Repeated lines count once.</summary>
    public static IReadOnlyList<string> Questions(string? text) =>
        (text ?? string.Empty).Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal).ToList();
}

/// <summary>Splits a day into shifts from their starting hours, such as "7, 15, 23".</summary>
public static class ShiftRule
{
    public const string DefaultStarts = "7, 15, 23";

    public static IReadOnlyList<int> Starts(string? text)
    {
        var hours = (text ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => int.TryParse(p, out var h) && h is >= 0 and <= 23 ? h : -1).ToList();
        return hours.Count == 0 || hours.Contains(-1) ? [0] : hours.Distinct().Order().ToList();
    }

    /// <summary>The position in the list. An hour before the first start belongs to the last shift of the day before.</summary>
    public static int Index(IReadOnlyList<int> starts, int hour)
    {
        for (var i = starts.Count - 1; i >= 0; i--)
            if (hour >= starts[i]) return i;
        return starts.Count - 1;
    }

    public static string Name(IReadOnlyList<int> starts, int index) =>
        starts.Count == 1 ? "All day" : $"{starts[index]:00}:00 to {starts[(index + 1) % starts.Count]:00}:00";
}
