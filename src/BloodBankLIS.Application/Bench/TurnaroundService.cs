using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Application.Bench;

public sealed record TurnaroundRowDto(string TestCode, string TestName, bool Stat, int Completed, int OnTime, int MedianMinutes, int LongestMinutes, int TargetMinutes)
{
    public int PercentOnTime => Completed == 0 ? 0 : (int)Math.Round(100.0 * OnTime / Completed);
}

/// <summary>How often verified results met the facility's turnaround targets.</summary>
public sealed class TurnaroundService
{
    private readonly IRepository<TestResult> _results;
    private readonly IRepository<Order> _orders;
    private readonly IRepository<Specimen> _specimens;
    private readonly IRepository<TestDefinition> _tests;
    private readonly FacilityPolicyService _policy;

    public TurnaroundService(
        IRepository<TestResult> results, IRepository<Order> orders, IRepository<Specimen> specimens,
        IRepository<TestDefinition> tests, FacilityPolicyService policy)
    {
        _results = results;
        _orders = orders;
        _specimens = specimens;
        _tests = tests;
        _policy = policy;
    }

    /// <summary>
    /// Counts the first verified version of each result, by the day it was verified. A later
    /// correction does not make an on-time result late. Results without a receipt time are left out.
    /// </summary>
    public async Task<IReadOnlyList<TurnaroundRowDto>> ReportAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        var verified = await _results.ListAsync(r => r.OrderId != null && r.VerifiedUtc != null && r.VerifiedUtc >= fromUtc && r.VerifiedUtc < toUtc, ct);
        var orderIds = verified.Select(r => r.OrderId!.Value).Distinct().ToList();
        var earlier = await _results.ListAsync(r => r.OrderId != null && orderIds.Contains(r.OrderId.Value) && r.VerifiedUtc != null && r.VerifiedUtc < fromUtc, ct);
        static (long, long, string) Key(TestResult r) => (r.OrderId!.Value, r.SpecimenId, r.TestCode.ToUpperInvariant());
        var already = earlier.Select(Key).ToHashSet();
        var first = verified.GroupBy(Key).Where(g => !already.Contains(g.Key)).Select(g => g.OrderBy(r => r.VerifiedUtc).First()).ToList();

        var orders = (await _orders.ListAsync(o => orderIds.Contains(o.Id), ct)).ToDictionary(o => o.Id);
        var specimenIds = first.Select(r => r.SpecimenId).Distinct().ToList();
        var specimens = (await _specimens.ListAsync(s => specimenIds.Contains(s.Id), ct)).ToDictionary(s => s.Id);
        var names = (await _tests.ListAsync(ct)).GroupBy(t => t.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(t => t.Version).First().Name, StringComparer.OrdinalIgnoreCase);
        var stat = await _policy.GetStatTurnaroundMinutesAsync(ct);
        var routine = await _policy.GetRoutineTurnaroundMinutesAsync(ct);

        return first
            .Where(r => orders.ContainsKey(r.OrderId!.Value) && specimens.ContainsKey(r.SpecimenId))
            .Select(r => (Result: r, Order: orders[r.OrderId!.Value], Start: TurnaroundRule.ClockStart(specimens[r.SpecimenId].ReceivedUtc, orders[r.OrderId!.Value].OrderedUtc)))
            .Where(x => x.Start is not null)
            .Select(x => (Code: x.Result.TestCode.ToUpperInvariant(), Rush: TurnaroundRule.IsRush(x.Order.Priority),
                Minutes: Math.Max(0, (int)(x.Result.VerifiedUtc!.Value - x.Start!.Value).TotalMinutes)))
            .GroupBy(x => (x.Code, x.Rush))
            .Select(g =>
            {
                var target = g.Key.Rush ? stat : routine;
                var minutes = g.Select(x => x.Minutes).OrderBy(m => m).ToList();
                return new TurnaroundRowDto(g.Key.Code, names.GetValueOrDefault(g.Key.Code) ?? g.Key.Code, g.Key.Rush, minutes.Count,
                    target <= 0 ? minutes.Count : minutes.Count(m => m <= target),
                    (minutes[(minutes.Count - 1) / 2] + minutes[minutes.Count / 2]) / 2, minutes[^1], target);
            })
            .OrderByDescending(r => r.Stat).ThenBy(r => r.TestCode, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
