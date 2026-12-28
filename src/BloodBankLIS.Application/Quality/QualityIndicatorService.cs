using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Reporting;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Quality;

/// <param name="Value">Null when there was nothing to measure that month.</param>
public sealed record QualityPointDto(DateOnly Month, decimal? Value);

public sealed record QualityIndicatorDto(QualityIndicator Indicator, string Name, bool HigherIsBetter, decimal? Target, IReadOnlyList<QualityPointDto> Points);

public sealed record SaveQualityTargetRequest(decimal? Target);

/// <summary>Monthly quality figures counted from the records. Targets are the facility's own; none ship.</summary>
public sealed class QualityIndicatorService(
    IDiscardReader discards, IRepository<TransfusionEvent> transfusions, IRepository<Deviation> deviations, IRepository<ReactionInvestigation> reactions,
    UtilizationService utilization, TurnaroundService turnaround, IRepository<QualityTarget> targets, IUnitOfWork unitOfWork, IClock clock)
{
    public async Task<IReadOnlyList<QualityIndicatorDto>> GetAsync(int months, CancellationToken ct = default)
    {
        months = Math.Clamp(months, 1, 36);
        var today = FacilityTime.Day(clock.UtcNow);
        var firstDay = new DateOnly(today.Year, today.Month, 1).AddMonths(1 - months);
        var first = FacilityTime.StartOfDayUtc(firstDay);
        var end = FacilityTime.StartOfDayUtc(firstDay.AddMonths(months));
        var discarded = await discards.ListAsync(first, end, ct);
        // CreatedUtc is when the outcome was written down, which can be after the transfusion. Read a margin and filter below.
        var given = (await transfusions.ListAsync(t => t.CreatedUtc >= first.AddDays(-1), ct))
            .Select(t => (t.BloodProductId, When: t.StopUtc ?? t.StartUtc ?? t.CreatedUtc, t.FinalDisposition)).ToList();
        var reported = await deviations.ListAsync(d => d.ReportedUtc >= first && d.ReportedUtc < end, ct);
        var reacted = await reactions.ListAsync(r => r.ReportedUtc >= first && r.ReportedUtc < end, ct);
        var goals = (await targets.ListAsync(ct)).ToDictionary(t => t.Indicator, t => t.Target);

        var points = Enum.GetValues<QualityIndicator>().ToDictionary(i => i, _ => new List<QualityPointDto>());
        for (var month = firstDay; month < firstDay.AddMonths(months); month = month.AddMonths(1))
        {
            var start = FacilityTime.StartOfDayUtc(month);
            var stop = FacilityTime.StartOfDayUtc(month.AddMonths(1));
            var transfused = given.Where(t => t.When >= start && t.When < stop && UtilizationRule.CountsAsTransfused(t.FinalDisposition)).Select(t => t.BloodProductId).ToHashSet();
            var wasted = discarded.Where(d => d.DiscardedUtc >= start && d.DiscardedUtc < stop).Select(d => d.UnitId)
                .Concat(given.Where(t => t.When >= start && t.When < stop && t.FinalDisposition == TransfusionDisposition.Wasted).Select(t => t.BloodProductId))
                .Where(id => !transfused.Contains(id)).Distinct().Count();
            var use = await utilization.GetAsync(start, stop.AddTicks(-1), ct);
            var times = (await turnaround.ReportAsync(start, stop, ct)).Where(r => r.TargetMinutes > 0).ToList();
            void Add(QualityIndicator indicator, decimal? value) => points[indicator].Add(new(month, value));
            Add(QualityIndicator.WastedUnits, wasted);
            Add(QualityIndicator.WastagePercent, QualityIndicatorRule.Percent(wasted, wasted + transfused.Count));
            Add(QualityIndicator.CrossmatchToTransfusion, use.Total.CrossmatchToTransfusionRatio);
            Add(QualityIndicator.DeviationsReported, reported.Count(d => d.ReportedUtc >= start && d.ReportedUtc < stop));
            Add(QualityIndicator.TurnaroundOnTimePercent, QualityIndicatorRule.Percent(times.Sum(r => r.OnTime), times.Sum(r => r.Completed)));
            Add(QualityIndicator.ReactionsPerThousand, QualityIndicatorRule.PerThousand(reacted.Count(r => r.ReportedUtc >= start && r.ReportedUtc < stop), transfused.Count));
        }

        return points.Select(p => new QualityIndicatorDto(p.Key, QualityIndicatorRule.Name(p.Key), QualityIndicatorRule.HigherIsBetter(p.Key), goals.GetValueOrDefault(p.Key), p.Value)).ToList();
    }

    public Task<bool> HasTargetsAsync(CancellationToken ct = default) => targets.AnyAsync(t => t.Target != null, ct);

    /// <summary>Sets the target, or takes it away when the value is empty.</summary>
    public async Task<OperationResult<QualityIndicator>> SaveTargetAsync(QualityIndicator indicator, decimal? target, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(indicator)) return OperationResult<QualityIndicator>.Fail("Unknown indicator.");
        if (target is < 0 or > 1_000_000) return OperationResult<QualityIndicator>.Fail("Enter a target of 0 or more.");
        var row = await targets.FirstOrDefaultAsync(t => t.Indicator == indicator, ct);
        if (row is null) await targets.AddAsync(new QualityTarget { Indicator = indicator, Target = target }, ct);
        else row.Target = target;

        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<QualityIndicator>.Ok(indicator);
    }
}
