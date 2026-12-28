using BloodBankLIS.Application.Admin;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>A history panel opened from a list row names the row and scrolls into view (end-user testing loop 3 tick 105).</summary>
public class ConfigHistoryPanelTitleTests : BunitContext
{
    // TEST-BB-1460: History on a specimen type opens a panel headed "History: <code>" that scrolls into view.
    [Fact]
    public void SpecimenTypeHistory_NamesTheType_AndScrollsIntoView()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/specimen-types"] = new List<SpecimenTypeDefinitionDto>
            {
                new(7, "SERUM", "Serum", "3D", SpecimenExpirationMode.ExactTime, [], 2, 1, true, false, null, null, null)
            },
            ["/api/admin/history"] = new List<ConfigHistoryDto>()
        });
        var page = Render<AdminSpecimenTypes>();
        page.WaitForAssertion(() => Assert.NotNull(page.FindAll("button").FirstOrDefault(b => b.TextContent.Trim() == "History")));
        page.FindAll("button").First(b => b.TextContent.Trim() == "History").Click();

        var panel = page.Find("[data-config-history]");
        Assert.Equal("History: SERUM", panel.QuerySelector("h3")!.TextContent.Trim());
        Assert.True(panel.HasAttribute("data-scroll-on-show"));
    }
}
