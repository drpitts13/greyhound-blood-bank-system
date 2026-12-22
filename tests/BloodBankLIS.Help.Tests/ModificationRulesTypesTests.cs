using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Modification rules offer pathogen reduction and name their columns plainly (end-user testing loop 3 tick 111).</summary>
public class ModificationRulesTypesTests : BunitContext
{
    // TEST-BB-1465: the New rule form offers Pathogen reduction among the modification types.
    [Fact]
    public void NewRule_OffersPathogenReduction()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var page = Render<AdminModificationRules>();
        page.FindAll("button").First(b => b.TextContent.Trim() == "New rule").Click();

        var types = page.FindAll("select").First(s => s.InnerHtml.Contains("Irradiate"));
        Assert.Contains(types.QuerySelectorAll("option"), o => o.TextContent.Trim() == "Pathogen reduction");
    }
}
