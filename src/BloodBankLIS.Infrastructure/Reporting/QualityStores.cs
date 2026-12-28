using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Infrastructure.Reporting;

public sealed class DiscardReader(BloodBankDbContext context) : IDiscardReader
{
    public async Task<IReadOnlyList<(long UnitId, DateTime DiscardedUtc)>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        (await context.Set<InventoryStatusHistory>().AsNoTracking()
            .Where(h => h.ToStatus == UnitStatus.Discarded && h.FromStatus != UnitStatus.Discarded && h.ChangedUtc >= fromUtc && h.ChangedUtc < toUtc)
            .Select(h => new { h.BloodProductId, h.ChangedUtc }).ToListAsync(ct))
        .GroupBy(h => h.BloodProductId).Select(g => (g.Key, g.Max(h => h.ChangedUtc))).ToList();
}

public sealed class StoredReportStore(BloodBankDbContext context) : IStoredReportStore
{
    public async Task<IReadOnlyList<StoredReport>> ListAsync(StoredReportKind kind, int take, CancellationToken ct = default) =>
        await context.StoredReports.AsNoTracking().Where(r => r.Kind == kind).OrderByDescending(r => r.RunUtc).ThenByDescending(r => r.Id).Take(take)
            .Select(r => new StoredReport { Id = r.Id, Kind = r.Kind, ScheduleId = r.ScheduleId, Name = r.Name, FileName = r.FileName, ContentType = r.ContentType, SizeBytes = r.SizeBytes, RunUtc = r.RunUtc, RunBy = r.RunBy })
            .ToListAsync(ct);

    public Task<StoredReport?> GetAsync(long id, CancellationToken ct = default) => context.StoredReports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task AddAsync(StoredReport report, CancellationToken ct = default) => await context.StoredReports.AddAsync(report, ct);

    public async Task PruneAsync(StoredReportKind kind, long? scheduleId, int keep, CancellationToken ct = default)
    {
        var old = await context.StoredReports.Where(r => r.Kind == kind && r.ScheduleId == scheduleId).OrderByDescending(r => r.RunUtc).ThenByDescending(r => r.Id).Select(r => r.Id).Skip(keep).ToListAsync(ct);
        if (old.Count > 0) context.StoredReports.RemoveRange(await context.StoredReports.Where(r => old.Contains(r.Id)).ToListAsync(ct));
    }
}
