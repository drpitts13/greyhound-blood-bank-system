using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Domain.Tests;

public class GovernanceRulesTests
{
    private static readonly DateTime Now = new(2026, 5, 30, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Account_IsUnused_CountingFromCreationWhenNeverSignedIn()
    {
        Assert.True(AccessReviewRule.IsUnused(Now.AddDays(-91), Now.AddDays(-400), Now, 90));
        Assert.False(AccessReviewRule.IsUnused(Now.AddDays(-89), Now.AddDays(-400), Now, 90));
        Assert.False(AccessReviewRule.IsUnused(null, Now.AddDays(-5), Now, 90));
        Assert.True(AccessReviewRule.IsUnused(null, Now.AddDays(-91), Now, 90));
    }

    [Fact]
    public void AccessReview_IsNotDue_WhenTurnedOff()
    {
        Assert.Null(AccessReviewRule.DueOn(new DateOnly(2026, 1, 1), 0));
        Assert.Equal(new DateOnly(2026, 6, 30), AccessReviewRule.DueOn(new DateOnly(2026, 1, 1), 180));
    }

    [Fact]
    public void ChartUse_IsOneStretch_UntilFifteenMinutesPass()
    {
        Assert.True(ChartAccessRule.IsNew(null, Now));
        Assert.False(ChartAccessRule.IsNew(Now.AddMinutes(-14), Now));
        Assert.True(ChartAccessRule.IsNew(Now.AddMinutes(-15), Now));
    }

    [Theory]
    [InlineData(15, null, false)]
    [InlineData(14, null, true)]
    [InlineData(-1, 1, true)]
    [InlineData(-1, 30, false)]
    [InlineData(-20, 20, false)]
    public void AccessKey_WarnsBeforeItEnds_AndAfterOnlyIfItWasInUse(int endsInDays, int? usedDaysAgo, bool warns)
    {
        var today = FacilityTime.Day(Now);
        var key = new AccessKey { LastDay = today.AddDays(endsInDays), LastUsedUtc = usedDaysAgo is int d ? Now.AddDays(-d) : null };
        Assert.Equal(warns, AccessKeyRule.IsEnding(key, today));
        key.ReplacedById = 5;
        Assert.False(AccessKeyRule.IsEnding(key, today));
    }

    [Fact]
    public void SetupSteps_HaveTheirOwnKeys_AndSayWhyInWords()
    {
        Assert.Equal(SetupChecklist.Steps.Count, SetupChecklist.Steps.Select(s => s.Key).Distinct().Count());
        Assert.All(SetupChecklist.Steps, s => Assert.False(string.IsNullOrWhiteSpace(s.Why)));
    }
}
