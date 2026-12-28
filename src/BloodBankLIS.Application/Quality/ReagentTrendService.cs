using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Quality;

public sealed record ReagentRunDto(DateTime QcDateUtc, long LotId, string LotNumber, string Expected, string Observed, decimal? ObservedGrade, bool Passed);

public sealed record ReagentLotSummaryDto(long LotId, string LotNumber, DateTime ExpiresUtc, int Runs, int Passed, DateTime? LastRunUtc);

public sealed record ReagentLotComparisonDto(long Id, long CurrentLotId, string CurrentLot, long NewLotId, string NewLot, string Sample, string CurrentResult, string NewResult, bool Acceptable, string? Comment, string TestedBy, DateTime TestedUtc);

public sealed record ReagentTrendDto(IReadOnlyList<ReagentLotSummaryDto> Lots, IReadOnlyList<ReagentRunDto> Runs, IReadOnlyList<ReagentLotComparisonDto> Comparisons);

public sealed record RecordLotComparisonRequest(long CurrentLotId, long NewLotId, string Sample, string CurrentResult, string NewResult, bool Acceptable, string? Comment);

/// <summary>QC runs of one reagent across its lots, and side-by-side testing of a new lot against the one in use.</summary>
public sealed class ReagentTrendService(
    IRepository<ReagentLot> lots, IRepository<ReagentDailyQc> qc, IRepository<ReagentLotComparison> comparisons, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    public async Task<ReagentTrendDto> GetAsync(long reagentId, int days, CancellationToken ct = default)
    {
        var from = FacilityTime.StartOfDayUtc(FacilityTime.Day(clock.UtcNow).AddDays(-Math.Clamp(days, 1, 1100)));
        var ours = (await lots.ListAsync(l => l.ReagentId == reagentId, ct)).ToDictionary(l => l.Id);
        var ids = ours.Keys.ToList();
        var runs = (await qc.ListAsync(q => ids.Contains(q.ReagentLotId) && q.QcDateUtc >= from, ct)).OrderBy(q => q.PerformedUtc).ToList();
        var tested = (await comparisons.ListAsync(c => ids.Contains(c.NewLotId), ct)).OrderByDescending(c => c.TestedUtc);
        return new(
            ours.Values.OrderByDescending(l => l.ReceivedUtc).Select(l =>
            {
                var mine = runs.Where(q => q.ReagentLotId == l.Id).ToList();
                return new ReagentLotSummaryDto(l.Id, l.LotNumber, l.ExpiresUtc, mine.Count, mine.Count(q => q.Passed), mine.LastOrDefault()?.PerformedUtc);
            }).ToList(),
            runs.Select(q => new ReagentRunDto(q.PerformedUtc, q.ReagentLotId, ours[q.ReagentLotId].LotNumber, q.ExpectedResult, q.ObservedResult, QcGradeRule.Parse(q.ObservedResult), q.Passed)).ToList(),
            tested.Select(c => new ReagentLotComparisonDto(c.Id, c.CurrentLotId, ours.GetValueOrDefault(c.CurrentLotId)?.LotNumber ?? "—", c.NewLotId, ours[c.NewLotId].LotNumber, c.Sample, c.CurrentResult, c.NewResult, c.Acceptable, c.Comment, c.TestedBy, c.TestedUtc)).ToList());
    }

    public async Task<OperationResult<ReagentLotComparison>> CompareAsync(RecordLotComparisonRequest request, CancellationToken ct = default)
    {
        var current = await lots.GetByIdAsync(request.CurrentLotId, ct);
        var next = await lots.GetByIdAsync(request.NewLotId, ct);
        if (current is null || next is null || current.Id == next.Id || current.ReagentId != next.ReagentId) return OperationResult<ReagentLotComparison>.Fail("Choose two different lots of the same reagent.");
        if (new[] { request.Sample, request.CurrentResult, request.NewResult }.Any(string.IsNullOrWhiteSpace)) return OperationResult<ReagentLotComparison>.Fail("Enter the sample and both results.");
        if (!request.Acceptable && Optional.Text(request.Comment) is null) return OperationResult<ReagentLotComparison>.Fail("Enter a comment when the results are not acceptable.");
        var row = new ReagentLotComparison
        {
            CurrentLotId = current.Id, NewLotId = next.Id, Sample = request.Sample.Trim(), CurrentResult = request.CurrentResult.Trim(), NewResult = request.NewResult.Trim(),
            Acceptable = request.Acceptable, Comment = Optional.Text(request.Comment), TestedBy = currentUser.UserName, TestedUtc = clock.UtcNow
        };
        await comparisons.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ReagentLotComparison>.Ok(row);
    }
}
