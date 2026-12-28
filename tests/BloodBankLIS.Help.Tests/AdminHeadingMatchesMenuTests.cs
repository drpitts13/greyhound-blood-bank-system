using System.Text.RegularExpressions;

namespace BloodBankLIS.Help.Tests;

/// <summary>An admin page's heading is written the same way as its menu entry (end-user testing loop 3 tick 189).</summary>
public class AdminHeadingMatchesMenuTests
{
    // TEST-BB-1521: when a page heading and a sidebar menu label are the same words, they use the same capitalisation,
    // so "Specimen Rejection Reasons" in the menu does not open "Specimen rejection reasons".
    [Fact]
    public void AdminHeadings_MatchMenuCapitalisation()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BloodBankLIS.slnx"))) dir = dir.Parent;
        var web = Path.Combine(dir!.FullName, "src", "BloodBankLIS.Web", "Components");
        var nav = File.ReadAllText(Path.Combine(web, "Layout", "NavMenu.razor"));
        var labels = Regex.Matches(nav, @">\s*([A-Z][^<>@]*?)\s*</").Select(m => m.Groups[1].Value.Replace("&amp;", "&")).ToList();

        var mismatches = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(web, "Pages", "Admin"), "*.razor"))
        {
            foreach (Match h in Regex.Matches(File.ReadAllText(file), @"<h1>([^<@]+)</h1>"))
            {
                var heading = h.Groups[1].Value.Replace("&amp;", "&");
                var label = labels.FirstOrDefault(l => string.Equals(l, heading, StringComparison.OrdinalIgnoreCase));
                if (label is not null && label != heading) mismatches.Add($"{Path.GetFileName(file)}: \"{heading}\" vs menu \"{label}\"");
            }
        }

        Assert.Empty(mismatches);
    }
}
