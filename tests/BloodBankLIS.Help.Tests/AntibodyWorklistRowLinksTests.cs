using BloodBankLIS.Application.Immunohematology;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Each open antibody workup row keeps one action button (end-user testing loop 3 tick 136).</summary>
public class AntibodyWorklistRowLinksTests : BunitContext
{
    // TEST-BB-1487: the patient name opens the chart, the accession its Specimens tab and the next step the workup; the row has
    // Open workup only, not the Open Chart and Open Specimens buttons that pushed it off screen.
    [Fact]
    public void WorkupRow_LinksInPlace_OneButton()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/antibody-id"] = new List<AntibodyIdWorkupListItemDto>
            {
                new(5, 4, 9, "ACC-1", 2, "GHP-1", "Teaching panel", AntibodyWorkupStatus.InProgress, DateTime.UtcNow.AddDays(-2), "tech",
                    "MRN0004", "Kellerman, Diane")
            }
        });
        var page = Render<AntibodyIdWorklist>();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-workup-next]")));

        Assert.Equal("/patients/4?tab=specimens", page.Find("[data-workup-specimen-link]").GetAttribute("href"));
        Assert.Equal("/patients/4/antibody-id/5", page.Find("[data-workup-next]").GetAttribute("href"));
        var buttons = page.Find("[data-workup-next]").Closest("tr")!.QuerySelectorAll("a.btn").Select(a => a.TextContent.Trim()).ToList();
        Assert.Equal(["Open workup"], buttons);
    }

    // TEST-BB-1511 (loop 3 tick 168): the count links above the list sit in a spaced, wrapping row, so two of them do not
    // read as one run-on line ("1 needs interpretation.1 has an expired specimen.").
    [Fact]
    public void CountLinks_AreSpaced()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/antibody-id"] = new List<AntibodyIdWorkupListItemDto>
            {
                new(5, 4, 9, "ACC-1", 2, "GHP-1", "Teaching panel", AntibodyWorkupStatus.InProgress, DateTime.UtcNow.AddDays(-2), "tech",
                    "MRN0004", "Kellerman, Diane")
            }
        });
        var page = Render<AntibodyIdWorklist>();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-abid-counts]")));

        var row = page.Find("[data-abid-counts]");
        Assert.Contains("flex", row.ClassList);
        Assert.Contains("gap", row.ClassList);
        Assert.Contains("flex-wrap:wrap", row.GetAttribute("style"));
    }
}
