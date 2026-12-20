namespace BloodBankLIS.Help.Tests;

/// <summary>Admin screens use plain words, not rule-engine terms (end-user testing loop 3 tick 166).</summary>
public class AdminPlainWordsTests
{
    // TEST-BB-1510: no screen's visible text uses the rule severity "HardStop(s)" as a verb (it read "Deactivation
    // HardStops Accept and complete"); screens say what the user cannot do instead.
    [Fact]
    public void Screens_DoNotSayHardStops()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BloodBankLIS.slnx")))
        {
            dir = dir.Parent;
        }

        // Loop 3 tick 167: every screen, not only admin (the Antibody ID pages read "Complete and Accept HardStop").
        var components = Path.Combine(dir!.FullName, "src", "BloodBankLIS.Web", "Components");
        var offenders = Directory.GetFiles(components, "*.razor", SearchOption.AllDirectories)
            // A severity picker's <option>Hard stop</option> is the setting's own name and is allowed.
            .Where(f => File.ReadLines(f).Any(line => !line.Contains("<option", StringComparison.Ordinal)
                && System.Text.RegularExpressions.Regex.IsMatch(line, @">[^<@(]*\bHard ?[Ss]tops?\b")))
            .Select(Path.GetFileName)
            .ToList();
        Assert.Empty(offenders);
    }
}
