using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The Reagent card's field notes are collapsed (end-user testing loop 3 tick 138).</summary>
public class ReagentFieldsHelpTests : BunitContext
{
    // TEST-BB-1489: Used for tests and QC controls are explained in a collapsed About these fields, not a paragraph above the form.
    [Fact]
    public void ReagentCard_FieldNotesCollapsed()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/reagents"] = new List<ReagentDto> { new(1, "ANTI-A", "Anti-A", true, "ABORH") }
        });
        var page = Render<Reagents>();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-reagent-fields-help]")));

        var help = page.Find("[data-reagent-fields-help]");
        Assert.False(help.HasAttribute("open"));
        Assert.Contains("Used for tests", help.TextContent);
        Assert.Contains("QC controls", help.TextContent);
    }
}
