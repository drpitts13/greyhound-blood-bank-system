using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Workspace;

/// <summary>The counts every signed-in person shares, kept briefly so many open screens cost one read.</summary>
public sealed class MenuCountCache
{
    private static readonly TimeSpan Life = TimeSpan.FromSeconds(15);
    private (DateTime At, IReadOnlyDictionary<string, int> Counts)? _kept;

    public IReadOnlyDictionary<string, int>? Get(DateTime now) =>
        _kept is { } kept && now >= kept.At && now - kept.At < Life ? kept.Counts : null;

    public void Set(DateTime now, IReadOnlyDictionary<string, int> counts) => _kept = (now, counts);
}

/// <summary>How much waits behind each menu link, keyed by the link. Counts only; no record is named.</summary>
public sealed class MenuCountService(
    IRepository<StaffTask> tasks, IRepository<Announcement> announcements, IRepository<AnnouncementReceipt> receipts,
    IRepository<BloodPickupRequest> pickups, IRepository<ReactionInvestigation> reactions, IRepository<TestResult> results,
    AlertService alerts, CriticalResultService critical, MenuCountCache cache, IClock clock, ICurrentUser currentUser)
{
    public async Task<IReadOnlyDictionary<string, int>> GetAsync(CancellationToken ct = default)
    {
        var me = currentUser.UserName;
        var counts = new Dictionary<string, int>(await SharedAsync(ct))
        {
            ["tasks"] = await tasks.CountAsync(q => q.Where(t => t.AssignedTo == me && t.DoneUtc == null && !t.Cancelled), ct),
            ["announcements"] = await UnreadAsync(me, ct)
        };
        return counts.Where(c => c.Value > 0).ToDictionary(c => c.Key, c => c.Value);
    }

    private async Task<IReadOnlyDictionary<string, int>> SharedAsync(CancellationToken ct)
    {
        if (cache.Get(clock.UtcNow) is { } kept) return kept;
        var counts = new Dictionary<string, int>
        {
            ["alerts"] = await alerts.CountOpenAsync(ct),
            ["test-worklist"] = await results.CountAsync(q => q.Where(r =>
                (r.Status == ResultStatus.Entered || r.Status == ResultStatus.PendingVerification) && r.SupersededByResultId == null), ct),
            ["critical-results"] = (await critical.ListOutstandingAsync(ct)).Count,
            ["pickups"] = await pickups.CountAsync(q => q.Where(p => p.Status == PickupStatus.Waiting || p.Status == PickupStatus.Ready), ct),
            ["reactions"] = await reactions.CountAsync(q => q.Where(r => r.Status != ReactionInvestigationStatus.Closed), ct)
        };
        cache.Set(clock.UtcNow, counts);
        return counts;
    }

    private async Task<int> UnreadAsync(string me, CancellationToken ct)
    {
        var today = FacilityTime.Day(clock.UtcNow);
        var showing = (await announcements.ListAsync(a => a.WithdrawnUtc == null, ct)).Where(a => AnnouncementRule.Shows(a, today)).Select(a => a.Id).ToList();
        if (showing.Count == 0) return 0;
        var read = (await receipts.ListAsync(r => r.UserName == me && showing.Contains(r.AnnouncementId), ct)).Select(r => r.AnnouncementId).ToHashSet();
        return showing.Count(id => !read.Contains(id));
    }
}
