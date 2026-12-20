using BloodBankLIS.Web.Components.Pages;

namespace BloodBankLIS.Help.Tests;

/// <summary>Lookback says what Recall all components still needs while it is disabled (end-user testing loop 3 tick 124).</summary>
public class LookbackRecallNeedsTests
{
    // TEST-BB-1477: the hint names the DIN, the reason, or both; with both entered there is no hint.
    [Theory]
    [InlineData(null, null, "Enter the DIN and a recall reason to recall.")]
    [InlineData(null, "Donor seroconversion", "Enter the DIN to recall.")]
    [InlineData("W123426000001", " ", "Enter a recall reason to recall.")]
    [InlineData("W123426000001", "Donor seroconversion", null)]
    public void RecallNeeds_NamesWhatIsMissing(string? din, string? reason, string? expected) =>
        Assert.Equal(expected, Lookback.RecallNeeds(din, reason));
}
