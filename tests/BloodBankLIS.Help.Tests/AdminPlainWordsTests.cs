namespace BloodBankLIS.Help.Tests;

/// <summary>Admin screens use plain words, not rule-engine terms (end-user testing loop 3 tick 166).</summary>
public class AdminPlainWordsTests
{
    // TEST-BB-1510: no admin page's visible text uses the rule severity "HardStop(s)" as a verb (it read "Deactivation
    // HardStops Accept and complete"); screens say what the user cannot do instead.
    [Fact]
    public void AdminPages_DoNotSayHardStops()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BloodBankLIS.slnx")))
        {
            dir = dir.Parent;
        }

        var admin = Path.Combine(dir!.FullName, "src", "BloodBankLIS.Web", "Components", "Pages", "Admin");
        var offenders = Directory.GetFiles(admin, "*.razor")
            .Where(f => System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(f), @">[^<@]*\bHardStops\b"))
            .Select(Path.GetFileName)
            .ToList();
        Assert.Empty(offenders);
    }
}
