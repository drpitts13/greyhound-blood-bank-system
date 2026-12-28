using BloodBankLIS.Domain.Entities;

namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// Recorded outages (Cycle 662). An outage is a record of fact, not a clinical rule: it starts in the past, ends after it
/// starts and not in the future, and does not overlap another. A paper form must
/// fall inside its recorded outage (OCD-128, which replaced OCD-081).
/// </summary>
public static class DowntimeEpisodeRule
{
    public const string DescriptionCode = "DT-EPISODE-DESCRIPTION";
    public const string TimeCode = "DT-EPISODE-TIME";
    public const string OverlapCode = "DT-EPISODE-OVERLAP";
    public const int DescriptionMaxLength = 200;

    public static IReadOnlyList<RuleResult> Validate(
        DateTime startedUtc, DateTime? endedUtc, string? description, DateTime nowUtc,
        IEnumerable<DowntimeEpisode> others)
    {
        var results = new List<RuleResult>();
        var text = description?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            results.Add(RuleResult.HardStop(DescriptionCode, "Say what was down, e.g. \"LIS upgrade\" or \"Network outage\"."));
        }
        else if (text.Length > DescriptionMaxLength)
        {
            results.Add(RuleResult.HardStop(DescriptionCode, $"Keep the description to {DescriptionMaxLength} characters."));
        }

        if (startedUtc > nowUtc + IssueTimeRule.ClockAllowance)
        {
            results.Add(RuleResult.HardStop(TimeCode, "The outage cannot start in the future."));
        }

        if (endedUtc is { } end)
        {
            if (end <= startedUtc)
            {
                results.Add(RuleResult.HardStop(TimeCode, "The outage must end after it starts."));
            }
            else if (end > nowUtc + IssueTimeRule.ClockAllowance)
            {
                results.Add(RuleResult.HardStop(TimeCode, "The outage cannot end in the future. Leave the end blank while it is still going on."));
            }
        }

        var thisEnd = endedUtc ?? DateTime.MaxValue;
        var clash = others.FirstOrDefault(o => o.StartedUtc < thisEnd && startedUtc < (o.EndedUtc ?? DateTime.MaxValue));
        if (clash is not null)
        {
            results.Add(RuleResult.HardStop(OverlapCode,
                clash.EndedUtc is null
                    ? $"Outage #{clash.Id} ({clash.Description}) is still open and overlaps this one. End it, or record this as part of it."
                    : $"This overlaps outage #{clash.Id} ({clash.Description}). Outages cannot overlap."));
        }

        return results;
    }

    /// <summary>The recorded outage a time falls in, if any; an open outage runs to now.</summary>
    public static DowntimeEpisode? Covering(IEnumerable<DowntimeEpisode> episodes, DateTime timeUtc) =>
        episodes.Where(e => e.StartedUtc <= timeUtc && (e.EndedUtc is null || timeUtc <= e.EndedUtc))
            .OrderByDescending(e => e.StartedUtc)
            .FirstOrDefault();

    /// <summary>The late-entry reason a back-entry carries when its paper time falls in a recorded outage.</summary>
    public static string BackEntryReason(DowntimeEpisode episode) =>
        $"Issued on paper during downtime #{episode.Id}: {episode.Description}";

    /// <summary>The outage to offer for back-entry: the open one, else the most recently ended.</summary>
    public static DowntimeEpisode? Current(IEnumerable<DowntimeEpisode> episodes) =>
        episodes.OrderBy(e => e.EndedUtc is null ? 0 : 1).ThenByDescending(e => e.StartedUtc).FirstOrDefault();
}
