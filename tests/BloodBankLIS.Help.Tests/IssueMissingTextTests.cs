using BloodBankLIS.Web.Components.Pages;

namespace BloodBankLIS.Help.Tests;

/// <summary>A disabled Issue unit says what it waits for (end-user testing loop 3 tick 135).</summary>
public class IssueMissingTextTests
{
    // TEST-BB-1486: unit and patient are named when missing, then the P-tag scan when the facility requires it; nothing once ready.
    [Theory]
    [InlineData(false, false, false, "Choose a unit and a patient first.")]
    [InlineData(true, false, false, "Choose a patient first.")]
    [InlineData(false, true, true, "Choose a unit first.")]
    [InlineData(true, true, true, "Print the P-tag and scan its ID first.")]
    [InlineData(true, true, false, null)]
    public void IssueMissingText_NamesWhatIsMissing(bool unit, bool patient, bool ptag, string? expected) =>
        Assert.Equal(expected, Issuing.IssueMissingText(unit, patient, ptag));
}
