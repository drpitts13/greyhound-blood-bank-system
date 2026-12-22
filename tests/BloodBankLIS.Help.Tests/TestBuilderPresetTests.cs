namespace BloodBankLIS.Help.Tests;

/// <summary>The test builder offers presets only where they fit (end-user testing loop 3 tick 171).</summary>
public class TestBuilderPresetTests
{
    // TEST-BB-1513: "Load ABORH defaults" and "Load ABORH retype defaults" sit inside a condition on the ABO/Rh result value
    // type only (tick 172: not the category, which also holds the Weak D panel), so a crossmatch, DAT or Weak D panel is not
    // offered ABO/Rh subtests.
    [Fact]
    public void AboRhSubtestPresets_OnlyForAboRhTests()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BloodBankLIS.slnx")))
        {
            dir = dir.Parent;
        }

        var page = File.ReadAllText(Path.Combine(dir!.FullName, "src", "BloodBankLIS.Web", "Components", "Pages", "Admin", "AdminTests.razor"));
        var button = page.IndexOf("@onclick=\"LoadDefaultAboRhSubtests\"", StringComparison.Ordinal);
        Assert.True(button > 0);
        var guard = page.LastIndexOf("@if (", button, StringComparison.Ordinal);
        var condition = page[guard..page.IndexOf('\n', guard)];
        Assert.Equal("@if (_editing.ResultValueType == ResultValueType.AboRh)", condition.Trim());
        Assert.True(button - guard < 400, "the presets must sit directly under the ABO/Rh condition");
    }
}
