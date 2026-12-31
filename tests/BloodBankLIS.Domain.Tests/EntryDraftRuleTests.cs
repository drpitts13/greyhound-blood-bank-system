using BloodBankLIS.Domain.Rules;
using Xunit;

namespace BloodBankLIS.Domain.Tests;

public class EntryDraftRuleTests
{
    [Theory]
    [InlineData("/patients/12?tab=visits", true)]
    [InlineData("/deviations", true)]
    [InlineData("/patients/12?tab=tests", false)]
    [InlineData("/patients/12?tab=dat-elution", false)]
    [InlineData("/patients/12/antibody-id/4", false)]
    [InlineData("/patients/12/unit-antigen-typing/9", false)]
    [InlineData("/issuing?desk=transfuse", false)]
    [InlineData("/issuing/several", false)]
    [InlineData("/batch-results", false)]
    [InlineData("/inventory?board=retype", false)]
    [InlineData("/inventory/isbt-receive", false)]
    [InlineData("/account/security", false)]
    [InlineData("/admin/users", false)]
    public void ResultsScansAndPasswords_AreNeverKept(string address, bool kept) => Assert.Equal(kept, EntryDraftRule.Keeps(address));

    [Fact]
    public void Draft_NeedsAnAddressAndEntries_AndEndsAfterADay()
    {
        Assert.Null(EntryDraftRule.Validate("/deviations", "New deviation", "{}"));
        Assert.NotNull(EntryDraftRule.Validate("https://elsewhere", "x", "{}"));
        Assert.NotNull(EntryDraftRule.Validate("/deviations", "x", " "));
        Assert.NotNull(EntryDraftRule.Validate("/deviations", "x", new string('a', EntryDraftRule.MaxFields + 1)));
        var now = new DateTime(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);
        Assert.False(EntryDraftRule.IsExpired(now.AddHours(-23), now));
        Assert.True(EntryDraftRule.IsExpired(now.AddHours(-24), now));
    }
}
