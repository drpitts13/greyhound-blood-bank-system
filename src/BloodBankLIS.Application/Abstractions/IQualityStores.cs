using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Application.Abstractions;

public interface IDiscardReader
{
    /// <summary>Each unit discarded in a period with the time it was discarded. A unit counts once.</summary>
    Task<IReadOnlyList<(long UnitId, DateTime DiscardedUtc)>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
}

/// <summary>Finished files kept in the database. Lists never load the file itself.</summary>
public interface IStoredReportStore
{
    /// <summary>Newest first. <see cref="StoredReport.Content"/> is empty on every row.</summary>
    Task<IReadOnlyList<StoredReport>> ListAsync(StoredReportKind kind, int take, CancellationToken ct = default);

    Task<StoredReport?> GetAsync(long id, CancellationToken ct = default);

    Task AddAsync(StoredReport report, CancellationToken ct = default);

    /// <summary>Marks all but the newest files of one series for removal at the next save.</summary>
    Task PruneAsync(StoredReportKind kind, long? scheduleId, int keep, CancellationToken ct = default);
}
