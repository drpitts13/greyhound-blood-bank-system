using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Rules;
using Xunit;

namespace BloodBankLIS.Domain.Tests;

public sealed class TeamworkRulesTests
{
    private static readonly DateOnly Today = new(2026, 7, 9);

    [Fact]
    public void Note_ShowsThroughItsLastDay_AndNotAfterItIsEnded()
    {
        Assert.True(RecordNoteRule.Shows(new RecordNote { LastDay = Today }, Today));
        Assert.True(RecordNoteRule.Shows(new RecordNote(), Today));
        Assert.False(RecordNoteRule.Shows(new RecordNote { LastDay = Today.AddDays(-1) }, Today));
        Assert.False(RecordNoteRule.Shows(new RecordNote { EndedUtc = DateTime.UtcNow }, Today));
    }

    [Theory]
    [InlineData("/patients/12", true)]
    [InlineData(null, true)]
    [InlineData("//elsewhere.example/x", false)]
    [InlineData("https://elsewhere.example", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("/\\elsewhere.example", false)]
    public void TaskLink_OpensOnlyThisSite(string? link, bool expected) => Assert.Equal(expected, StaffTaskRule.IsOwnPage(link));

    [Fact]
    public void File_MustBeAnAllowedType_AndItsContentsMustMatch()
    {
        var pdf = "%PDF-1.7 test"u8.ToArray();
        Assert.Null(RecordFileRule.Problem("report.pdf", pdf));
        Assert.Null(RecordFileRule.Problem("REPORT.PDF", pdf));
        Assert.NotNull(RecordFileRule.Problem("report.png", pdf));
        Assert.NotNull(RecordFileRule.Problem("tool.exe", pdf));
        Assert.NotNull(RecordFileRule.Problem("page.html", "<p>"u8.ToArray()));
        Assert.NotNull(RecordFileRule.Problem("../report.pdf", pdf));
        Assert.NotNull(RecordFileRule.Problem("empty.txt", []));
        Assert.NotNull(RecordFileRule.Problem("notes.txt", [65, 0, 66]));
        Assert.NotNull(RecordFileRule.Problem("big.txt", new byte[RecordFileRule.MaxBytes + 1]));
    }

    [Fact]
    public void AccessKey_StopsAfterItsLastDay_OrWhenRevoked()
    {
        Assert.True(AccessKeyRule.IsUsable(new AccessKey { LastDay = Today }, Today));
        Assert.False(AccessKeyRule.IsUsable(new AccessKey { LastDay = Today.AddDays(-1) }, Today));
        Assert.False(AccessKeyRule.IsUsable(new AccessKey { RevokedUtc = DateTime.UtcNow }, Today));
    }
}
