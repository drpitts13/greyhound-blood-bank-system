using BloodBankLIS.Web.Services;

namespace BloodBankLIS.Help.Tests;

/// <summary>A product's shelf life, entered in hours, is shown in days beside the field (end-user testing loop 3 tick 112).</summary>
public class ShelfLifeDaysTests
{
    // TEST-BB-1466: hours read as days and hours: 1008 is 42 days, 30 is 1 day 6 hours, 6 is 6 hours, 24 is 1 day; no
    // value or zero shows nothing.
    [Theory]
    [InlineData(1008, "42 days")]
    [InlineData(30, "1 day 6 hours")]
    [InlineData(6, "6 hours")]
    [InlineData(24, "1 day")]
    [InlineData(1, "1 hour")]
    [InlineData(0, null)]
    [InlineData(null, null)]
    public void HoursAsDays_ReadsInDaysAndHours(int? hours, string? expected) =>
        Assert.Equal(expected, Ui.HoursAsDays(hours));
}
