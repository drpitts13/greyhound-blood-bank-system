using System.Text.RegularExpressions;

namespace BloodBankLIS.Help.Tests;

/// <summary>Every builder says what it is for (end-user testing loop 3 tick 178).</summary>
public class AdminIntroTests
{
    // TEST-BB-1516: each admin page with a Related setup line has an intro paragraph between its header and that line
    // (Order & Test Rules had none).
    [Fact]
    public void AdminPages_HaveIntroLine()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BloodBankLIS.slnx")))
        {
            dir = dir.Parent;
        }

        var admin = Path.Combine(dir!.FullName, "src", "BloodBankLIS.Web", "Components", "Pages", "Admin");
        var missing = Directory.GetFiles(admin, "*.razor")
            .Where(f =>
            {
                var page = File.ReadAllText(f);
                var related = page.IndexOf("data-related-setup", StringComparison.Ordinal);
                if (!page.Contains("@page", StringComparison.Ordinal) || related < 0)
                {
                    return false;
                }

                var headerEnd = page.LastIndexOf("</div>", related, StringComparison.Ordinal);
                return !Regex.IsMatch(page[headerEnd..related], @"<p(?![^>]*data-related-setup)[^>]*>");
            })
            .Select(Path.GetFileName)
            .ToList();
        Assert.Empty(missing);
    }
}
