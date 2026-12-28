using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Reporting;

/// <param name="ByHour">24 counts, one for each hour of the facility day.</param>
/// <param name="ByWeekday">7 counts, Sunday first.</param>
/// <param name="ByShift">One count for each shift.</param>
public sealed record WorkloadRowDto(string Work, int Total, IReadOnlyList<int> ByHour, IReadOnlyList<int> ByWeekday, IReadOnlyList<int> ByShift);

public sealed record WorkloadDto(int Days, IReadOnlyList<string> Shifts, IReadOnlyList<WorkloadRowDto> Work, IReadOnlyList<WorkloadRowDto> Tests);

/// <summary>How much work was done at each hour, for staffing. It names no person.</summary>
public sealed class WorkloadService(
    IRepository<TestResult> results, IRepository<Specimen> specimens, IRepository<Crossmatch> crossmatches, IRepository<Issue> issues, IRepository<UnitModification> modifications, IRepository<TestDefinition> tests, FacilityPolicyService policy)
{
    public async Task<WorkloadDto> GetAsync(DateOnly from, DateOnly through, CancellationToken ct = default)
    {
        var (start, end) = (FacilityTime.StartOfDayUtc(from), FacilityTime.StartOfDayUtc(through.AddDays(1)));
        var shifts = ShiftRule.Starts(await policy.GetTextAsync(FacilityPolicyKeys.ShiftStarts, ShiftRule.DefaultStarts, ct));
        WorkloadRowDto Row(string work, IEnumerable<DateTime> times)
        {
            var (hours, days, turns) = (new int[24], new int[7], new int[shifts.Count]);
            foreach (var at in times.Select(t => FacilityTime.ToLocal(t)))
            {
                hours[at.Hour]++;
                days[(int)at.DayOfWeek]++;
                turns[ShiftRule.Index(shifts, at.Hour)]++;
            }

            return new(work, hours.Sum(), hours, days, turns);
        }

        // Every version is work done, so a correction counts again.
        var entered = await results.ListAsync(r => r.EnteredUtc != null && r.EnteredUtc >= start && r.EnteredUtc < end, ct);
        var names = (await tests.ListAsync(ct)).GroupBy(t => t.Code, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.OrderByDescending(t => t.Version).First().Name, StringComparer.OrdinalIgnoreCase);
        var work = new List<WorkloadRowDto>
        {
            Row("Specimens received", (await specimens.ListAsync(s => s.ReceivedUtc != null && s.ReceivedUtc >= start && s.ReceivedUtc < end, ct)).Select(s => s.ReceivedUtc!.Value)),
            Row("Results entered", entered.Select(r => r.EnteredUtc!.Value)),
            Row("Results verified", (await results.ListAsync(r => r.VerifiedUtc != null && r.VerifiedUtc >= start && r.VerifiedUtc < end, ct)).Select(r => r.VerifiedUtc!.Value)),
            Row("Crossmatches", (await crossmatches.ListAsync(x => x.PerformedUtc >= start && x.PerformedUtc < end, ct)).Select(x => x.PerformedUtc)),
            Row("Units issued", (await issues.ListAsync(i => i.IssuedUtc >= start && i.IssuedUtc < end, ct)).Select(i => i.IssuedUtc)),
            Row("Products modified", (await modifications.ListAsync(m => m.PerformedUtc >= start && m.PerformedUtc < end, ct)).Select(m => m.PerformedUtc))
        };
        return new(through.DayNumber - from.DayNumber + 1, shifts.Select((_, i) => ShiftRule.Name(shifts, i)).ToList(), work,
            entered.GroupBy(r => r.TestCode, StringComparer.OrdinalIgnoreCase).Select(g => Row(names.GetValueOrDefault(g.Key, g.Key), g.Select(r => r.EnteredUtc!.Value))).OrderByDescending(r => r.Total).ThenBy(r => r.Work).ToList());
    }
}
