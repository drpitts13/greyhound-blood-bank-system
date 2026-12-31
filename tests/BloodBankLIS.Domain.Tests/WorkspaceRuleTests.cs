using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Domain.Tests;

public class WorkspaceRuleTests
{
    [Theory]
    [InlineData("=W123426123456200", "W123426123456")]
    [InlineData("=w1234 26 123456 00", "W123426123456")]
    [InlineData("=W12342612345600\r\n", "W123426123456")]
    public void DonationNumber_ReadsTheDinInsideAScan(string scan, string din) =>
        Assert.Equal(din, ScanTextRule.DonationNumber(scan));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("W123426123456")] // typed, not scanned: searched as text
    [InlineData("=W1234")]
    [InlineData("=<E0382V00000000")] // a product code scan is not a DIN
    public void DonationNumber_IgnoresAnythingElse(string? text) =>
        Assert.Null(ScanTextRule.DonationNumber(text));

    [Fact]
    public void Words_SplitsOnCommasAndSpaces() =>
        Assert.Equal(["smith", "ann"], ScanTextRule.Words(" Smith,  ANN "));

    [Fact]
    public void Preference_AcceptsKnownKeysAndChoices()
    {
        Assert.Null(UserPreferenceRule.Validate(UserPreferenceRule.Theme, "dark"));
        Assert.Null(UserPreferenceRule.Validate(UserPreferenceRule.Theme, "")); // clears it
        Assert.Null(UserPreferenceRule.Validate(UserPreferenceRule.InventoryFilters, "{}"));
    }

    [Fact]
    public void Preference_RefusesUnknownKeysChoicesAndLongValues()
    {
        Assert.NotNull(UserPreferenceRule.Validate("Order.PbmEvaluate", "true"));
        Assert.NotNull(UserPreferenceRule.Validate(null, "x"));
        Assert.NotNull(UserPreferenceRule.Validate(UserPreferenceRule.Theme, "neon"));
        Assert.Null(UserPreferenceRule.Validate(UserPreferenceRule.Theme, "contrast"));
        Assert.Null(UserPreferenceRule.Validate(UserPreferenceRule.Density, "compact"));
        Assert.NotNull(UserPreferenceRule.Validate(UserPreferenceRule.Density, "tiny"));
        Assert.NotNull(UserPreferenceRule.Validate(
            UserPreferenceRule.InventoryFilters, new string('x', UserPreferenceRule.MaxValueLength + 1)));
    }
}
