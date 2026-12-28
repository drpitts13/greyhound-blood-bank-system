using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Quality;

/// <summary>What the quality lists have that someone should act on, ready to become alerts.</summary>
public sealed class QualityWatchService(ProcedureService procedures, ProficiencyService proficiency, InspectionService inspections, QualityIndicatorService indicators, IClock clock)
{
    public async Task<IReadOnlyDictionary<string, IReadOnlyList<AlertCandidate>>> ListAsync(CancellationToken ct = default)
    {
        var active = (await procedures.ListAsync(manage: true, ct)).Where(p => p.IsActive).ToList();
        var found = new Dictionary<string, IReadOnlyList<AlertCandidate>>
        {
            [AlertRule.ProcedureReview] = active.Where(p => p.ReviewState == DueState.Overdue)
                .Select(p => new AlertCandidate(AlertRule.ProcedureReview, $"PROC:{p.Id}:{p.ReviewDueOn:yyyyMMdd}", AlertSeverity.Warning, $"Procedure review overdue: {p.Number}", $"{p.Title} was due for review {p.ReviewDueOn:yyyy-MM-dd}.", "/procedures?manage=true")).ToList(),
            // Counted only once a version is in force, so people have until its first day to read it.
            [AlertRule.ProcedureUnread] = active.Where(p => p.ToRead is { State: ProcedureVersionState.InForce }).Select(p => (Procedure: p, Left: p.Receipts!.Count(r => r.SignedUtc is null))).Where(x => x.Left > 0)
                .Select(x => new AlertCandidate(AlertRule.ProcedureUnread, $"PROCREAD:{x.Procedure.ToRead!.Id}", AlertSeverity.Info, $"Procedure not signed by everyone: {x.Procedure.Number}", $"{x.Left} {(x.Left == 1 ? "person has" : "people have")} not signed {x.Procedure.Title}, version {x.Procedure.ToRead.Label}.", "/procedures?manage=true")).ToList(),
            [AlertRule.ProficiencyDue] = (await proficiency.ListAsync(ct)).Where(s => s.State is DueState.DueSoon or DueState.Overdue)
                .Select(s => new AlertCandidate(AlertRule.ProficiencyDue, $"SURVEY:{s.Id}:{s.State}", s.State == DueState.Overdue ? AlertSeverity.Critical : AlertSeverity.Warning, $"Proficiency results {(s.State == DueState.Overdue ? "overdue" : "due soon")}: {s.Name}", $"{s.Provider}, due {s.DueOn:yyyy-MM-dd}.", "/proficiency")).ToList(),
            [AlertRule.InspectionDue] = (await inspections.ListFormsAsync(ct)).Where(f => f.State == DueState.Overdue)
                .Select(f => new AlertCandidate(AlertRule.InspectionDue, $"INSPECT:{f.Id}:{f.NextDueOn:yyyyMMdd}", AlertSeverity.Warning, $"Inspection overdue: {f.Name}", $"It was due {f.NextDueOn:yyyy-MM-dd}.", "/inspections")).ToList(),
            [AlertRule.QualityTargetMissed] = await MissedTargetsAsync(ct)
        };
        return found;
    }

    /// <summary>Looks at the last finished month. The current month can still change.</summary>
    private async Task<IReadOnlyList<AlertCandidate>> MissedTargetsAsync(CancellationToken ct)
    {
        if (!await indicators.HasTargetsAsync(ct)) return [];
        var today = FacilityTime.Day(clock.UtcNow);
        var month = new DateOnly(today.Year, today.Month, 1).AddMonths(-1);
        return (await indicators.GetAsync(2, ct)).Select(i => (Indicator: i, i.Points.FirstOrDefault(p => p.Month == month)?.Value))
            .Where(x => QualityIndicatorRule.MeetsTarget(x.Indicator.Indicator, x.Value, x.Indicator.Target) == false)
            .Select(x => new AlertCandidate(AlertRule.QualityTargetMissed, $"QUALITY:{x.Indicator.Indicator}:{month:yyyyMM}", AlertSeverity.Warning, $"Quality target missed: {x.Indicator.Name}",
                $"{month:MMMM yyyy} was {QualityIndicatorRule.Text(x.Value)}. The target is {(x.Indicator.HigherIsBetter ? "at least" : "at most")} {QualityIndicatorRule.Text(x.Indicator.Target)}.", "/quality")).ToList();
    }
}
