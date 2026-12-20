using System.Text.RegularExpressions;

namespace BloodBankLIS.Help.Tests;

/// <summary>Builder pages link to the pages they are built from (end-user testing loop 2 tick 17).</summary>
public partial class BuilderLinkTests
{
    // TEST-BB-1399: Tests links to Subtests and Phases (a panel is built from them), Products to Modification Rules and
    // ISBT Product Codes, and Modification Rules back to Products and Expiration Codes.
    [Theory]
    [InlineData("AdminTests.razor", "subtests", "phases", "specimen-types")]
    [InlineData("AdminProducts.razor", "modification-rules", "isbt-product-codes")]
    [InlineData("AdminModificationRules.razor", "products", "expiration-codes")]
    public void BuilderPage_LinksItsBuildingBlocks(string page, params string[] targets)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BloodBankLIS.slnx")))
        {
            dir = dir.Parent;
        }

        var text = File.ReadAllText(Path.Combine(dir!.FullName, "src", "BloodBankLIS.Web", "Components", "Pages", "Admin", page));
        var links = HeaderLink().Matches(text).Select(m => m.Groups[1].Value).ToHashSet();
        Assert.All(targets, t => Assert.Contains(t, links));
    }

    // Loop 3 tick 148: a plain link counts too (Tests lists its related setup as one line of links).
    [GeneratedRegex("href=\"/admin/([a-z-]+)\"")]
    private static partial Regex HeaderLink();

    // TEST-BB-1497 (end-user testing loop 3 tick 148): the Tests header holds only New test; the seven related setup
    // screens are one line of plain links under the intro.
    [Fact]
    public void AdminTests_RelatedSetupIsOneLine_NotHeaderButtons()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BloodBankLIS.slnx")))
        {
            dir = dir.Parent;
        }

        var text = File.ReadAllText(Path.Combine(dir!.FullName, "src", "BloodBankLIS.Web", "Components", "Pages", "Admin", "AdminTests.razor"));
        Assert.DoesNotContain(">Open Subtests<", text);
        var line = text[text.IndexOf("data-test-related-setup", StringComparison.Ordinal)..];
        line = line[..line.IndexOf("</p>", StringComparison.Ordinal)];
        Assert.Equal(7, HeaderLink().Matches(line).Count);
    }

    // TEST-BB-1500 (end-user testing loop 3 tick 150): no admin page header holds three or more "Open ..." buttons; related
    // setup screens go in one "Related setup" line of links under the intro.
    [Fact]
    public void AdminHeaders_HoldNoRowOfOpenButtons()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BloodBankLIS.slnx")))
        {
            dir = dir.Parent;
        }

        var admin = Path.Combine(dir!.FullName, "src", "BloodBankLIS.Web", "Components", "Pages", "Admin");
        var crowded = Directory.GetFiles(admin, "*.razor")
            .Where(f =>
            {
                var text = File.ReadAllText(f);
                var h1 = text.IndexOf("<h1", StringComparison.Ordinal);
                if (h1 < 0)
                {
                    return false;
                }

                var end = text.IndexOf("\n</div>", h1, StringComparison.Ordinal);
                var header = end < 0 ? text[h1..] : text[h1..end];
                return OpenButton().Matches(header).Count >= 3;
            })
            .Select(Path.GetFileName)
            .ToList();
        Assert.Empty(crowded);
    }

    [GeneratedRegex("class=\"btn btn-ghost\" href=\"[^\"]+\">Open ")]
    private static partial Regex OpenButton();
}
