using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Admin;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Governance;

public sealed record AccessReviewItemDto(long Id, long UserId, string UserName, string DisplayName, string Roles, DateTime? LastLoginUtc, bool IsUnused, AccountDecision Decision, string? Note, string? DecidedBy, bool IsMe);

public sealed record AccessReviewSheetDto(long Id, string StartedBy, DateTime StartedUtc, string? FinishedBy, DateTime? FinishedUtc, string? CancelReason, IReadOnlyList<AccessReviewItemDto> Items);

public sealed record AccessReviewBoardDto(DateOnly? DueOn, DueState State, int UnusedDays, IReadOnlyList<AccessReviewSheetDto> Reviews);

public sealed record DecideAccessRequest(AccountDecision Decision, string? Note);

public sealed record FinishAccessReviewRequest(string? Password);

/// <summary>A signed look at every active account: who still needs access, and with which roles.</summary>
public sealed class AccessReviewService(
    IRepository<AccessReview> reviews, IRepository<AccessReviewItem> items, IRepository<User> users, UserAdminService accounts,
    ISignatureService signatures, FacilityPolicyService policy, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    public async Task<AccessReviewBoardDto> GetAsync(CancellationToken ct = default)
    {
        var unused = await policy.GetIntAsync(FacilityPolicyKeys.UnusedAccountDays, 90, ct);
        var created = (await users.ListAsync(ct)).ToDictionary(u => u.Id, u => u.CreatedUtc);
        var rows = (await items.ListAsync(ct)).ToLookup(i => i.AccessReviewId);
        var (due, state) = await DueAsync(ct);
        return new(due, state, unused, (await reviews.ListAsync(ct)).OrderByDescending(r => r.StartedUtc).Take(20).Select(r => new AccessReviewSheetDto(r.Id, r.StartedBy, r.StartedUtc, r.FinishedBy, r.FinishedUtc, r.CancelReason,
            rows[r.Id].OrderBy(i => i.DisplayName, StringComparer.CurrentCultureIgnoreCase).Select(i => new AccessReviewItemDto(i.Id, i.UserId, i.UserName, i.DisplayName, i.Roles, i.LastLoginUtc,
                AccessReviewRule.IsUnused(i.LastLoginUtc, created.GetValueOrDefault(i.UserId, r.StartedUtc), r.StartedUtc, unused), i.Decision, i.Note, i.DecidedBy, IsMe(i.UserName))).ToList())).ToList());
    }

    public async Task<(DateOnly? DueOn, DueState State)> DueAsync(CancellationToken ct = default)
    {
        var days = await policy.GetIntAsync(FacilityPolicyKeys.AccessReviewDays, 180, ct);
        var last = (await reviews.ListAsync(r => r.FinishedUtc != null, ct)).Select(r => r.FinishedUtc).Max();
        last ??= (await users.ListAsync(ct)).Select(u => (DateTime?)u.CreatedUtc).Min();
        var due = AccessReviewRule.DueOn(last is DateTime at ? FacilityTime.Day(at) : null, days);
        return (due, DueRule.State(due, FacilityTime.Day(clock.UtcNow), await policy.GetDueSoonDaysAsync(ct)));
    }

    public async Task<OperationResult<AccessReview>> StartAsync(CancellationToken ct = default)
    {
        if (await reviews.AnyAsync(r => r.FinishedUtc == null && r.CancelReason == null, ct)) return OperationResult<AccessReview>.Fail("A review is already open. Finish or cancel it first.");
        var review = new AccessReview { StartedBy = currentUser.UserName, StartedUtc = clock.UtcNow };
        foreach (var user in await accounts.ListUsersAsync(includeInactive: false, ct))
            review.Items.Add(new AccessReviewItem { UserId = user.Id, UserName = user.UserName, DisplayName = user.DisplayName, Roles = string.Join(", ", user.Roles.Order(StringComparer.Ordinal)), LastLoginUtc = user.LastLoginUtc });
        await reviews.AddAsync(review, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<AccessReview>.Ok(review);
    }

    public async Task<OperationResult<AccessReviewItem>> DecideAsync(long itemId, DecideAccessRequest request, CancellationToken ct = default)
    {
        var item = await items.GetByIdAsync(itemId, ct);
        var review = item is null ? null : await reviews.GetByIdAsync(item.AccessReviewId, ct);
        if (item is null || review is null) return OperationResult<AccessReviewItem>.Fail("Account not found in this review.");
        if (!Enum.IsDefined(request.Decision)) return OperationResult<AccessReviewItem>.Fail("Choose a decision.");
        if (AccessReviewRule.DecideProblem(review, item, request.Decision, request.Note, currentUser.UserName) is { } problem) return OperationResult<AccessReviewItem>.Fail(problem);
        (item.Decision, item.Note, item.DecidedBy, item.DecidedUtc) = (request.Decision, Optional.Text(request.Note), currentUser.UserName, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<AccessReviewItem>.Ok(item);
    }

    /// <summary>Signs the review and turns off the accounts marked for it. Role changes are left for a person to make.</summary>
    public async Task<OperationResult<AccessReview>> FinishAsync(long id, FinishAccessReviewRequest request, CancellationToken ct = default)
    {
        var review = await reviews.GetByIdAsync(id, ct);
        if (review is null) return OperationResult<AccessReview>.Fail("Review not found.");
        if (review.FinishedUtc is not null || review.CancelReason is not null) return OperationResult<AccessReview>.Fail("This review is closed.");
        var rows = await items.ListAsync(i => i.AccessReviewId == id, ct);
        if (AccessReviewRule.FinishProblem(rows) is { } problem) return OperationResult<AccessReview>.Fail(problem);
        if (rows.Any(r => r.Decision == AccountDecision.TurnOff && IsMe(r.UserName))) return OperationResult<AccessReview>.Fail("This review turns off your own account. Someone else must finish it.");
        var signed = await signatures.RecordAsync(AccessReviewRule.FinishAction, "Reviewed who has access", nameof(AccessReview), id, request.Password, ct);
        if (!signed.Succeeded) return OperationResult<AccessReview>.Fail(signed.Error!);
        foreach (var row in rows.Where(r => r.Decision == AccountDecision.TurnOff))
        {
            var off = await accounts.SetActiveAsync(row.UserId, false, $"Access review {id}: {row.Note}", ct);
            if (!off.Succeeded) return OperationResult<AccessReview>.Fail($"{row.DisplayName}: {off.Error}");
        }

        (review.FinishedBy, review.FinishedUtc, review.SignatureId) = (currentUser.UserName, clock.UtcNow, signed.Value);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<AccessReview>.Ok(review);
    }

    public async Task<OperationResult<AccessReview>> CancelAsync(long id, string? reason, CancellationToken ct = default)
    {
        var review = await reviews.GetByIdAsync(id, ct);
        if (review is null || review.FinishedUtc is not null || review.CancelReason is not null) return OperationResult<AccessReview>.Fail("Open review not found.");
        if (Optional.Text(reason) is not { } why) return OperationResult<AccessReview>.Fail("Enter a reason.");
        review.CancelReason = why;
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<AccessReview>.Ok(review);
    }

    private bool IsMe(string userName) => string.Equals(userName, currentUser.UserName, StringComparison.OrdinalIgnoreCase);
}

/// <summary>What administrators should act on, ready to become alerts.</summary>
public sealed class AdminWatchService(IRepository<HeldChange> held, IRepository<AccessKey> keys, IRepository<RestoreTest> restores, AccessReviewService reviews, IClock clock)
{
    public async Task<IReadOnlyDictionary<string, IReadOnlyList<AlertCandidate>>> ListAsync(CancellationToken ct = default)
    {
        var today = FacilityTime.Day(clock.UtcNow);
        var (due, state) = await reviews.DueAsync(ct);
        return new Dictionary<string, IReadOnlyList<AlertCandidate>>
        {
            [AlertRule.ChangeWaiting] = (await held.ListAsync(c => c.State == HeldChangeState.Waiting, ct))
                .Select(c => new AlertCandidate(AlertRule.ChangeWaiting, $"HELD:{c.Id}", AlertSeverity.Info, $"Setting waits for approval: {c.Title}", $"{c.RequestedBy} asked for it {c.RequestedUtc.FacilityStamp()}.", "/admin/approvals")).ToList(),
            [AlertRule.AccessReviewDue] = state != DueState.Overdue ? [] : [new AlertCandidate(AlertRule.AccessReviewDue, $"ACCESS:{due:yyyyMMdd}", AlertSeverity.Warning, "Access review overdue", $"It was due {due:yyyy-MM-dd}.", "/admin/access-review")],
            [AlertRule.RestoreTestFailed] = (await restores.PageAsync(q => q.OrderByDescending(t => t.StartedUtc), 0, 1, ct)).Where(t => !t.Passed)
                .Select(t => new AlertCandidate(AlertRule.RestoreTestFailed, $"RESTORE:{t.Id}", AlertSeverity.Critical, "A backup could not be restored", t.Detail, "/admin/backups")).ToList(),
            [AlertRule.AccessKeyEnding] = (await keys.ListAsync(k => k.RevokedUtc == null && k.LastDay != null, ct)).Where(k => AccessKeyRule.IsEnding(k, today))
                .Select(k => new AlertCandidate(AlertRule.AccessKeyEnding, $"KEY:{k.Id}:{k.LastDay:yyyyMMdd}", k.LastDay < today ? AlertSeverity.Critical : AlertSeverity.Warning, $"Access key {(k.LastDay < today ? "has ended" : "ends soon")}: {k.Name}",
                    $"Its last day is {k.LastDay:yyyy-MM-dd}. Replace it, or the system that uses it stops.", "/admin/access-keys")).ToList()
        };
    }
}
