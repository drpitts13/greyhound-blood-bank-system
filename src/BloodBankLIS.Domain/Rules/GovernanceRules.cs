using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

/// <summary>Periodic review of accounts and roles.</summary>
public static class AccessReviewRule
{
    public const string FinishAction = "access.review";

    /// <summary>True when nobody has signed in for that many days, counting from creation for an account never used.</summary>
    public static bool IsUnused(DateTime? lastLoginUtc, DateTime createdUtc, DateTime nowUtc, int days) => (lastLoginUtc ?? createdUtc) < nowUtc.AddDays(-days);

    public static string? DecideProblem(AccessReview review, AccessReviewItem item, AccountDecision decision, string? note, string userName) =>
        review.FinishedUtc is not null || review.CancelReason is not null ? "This review is closed."
        : string.Equals(item.UserName, userName, StringComparison.OrdinalIgnoreCase) ? "Someone else must decide about your own account."
        : decision is AccountDecision.ChangeRoles or AccountDecision.TurnOff && string.IsNullOrWhiteSpace(note) ? "Say what should change and why."
        : null;

    public static string? FinishProblem(IReadOnlyCollection<AccessReviewItem> items) =>
        items.Count(i => i.Decision == AccountDecision.Undecided) is > 0 and var left ? $"{left} {(left == 1 ? "account has" : "accounts have")} no decision yet." : null;

    /// <summary>The last signed review, or the first account when there has been none, plus the days between reviews.</summary>
    public static DateOnly? DueOn(DateOnly? from, int days) => days <= 0 ? null : from?.AddDays(days);
}

/// <summary>Groups chart use into stretches, so the log says who opened a chart and not every click.</summary>
public static class ChartAccessRule
{
    public static TimeSpan Stretch { get; } = TimeSpan.FromMinutes(15);

    public static bool IsNew(DateTime? lastSeenUtc, DateTime nowUtc) => lastSeenUtc is null || nowUtc - lastSeenUtc >= Stretch;
}
