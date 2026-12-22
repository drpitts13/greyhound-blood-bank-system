using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Blood orders to prepare opens with one line and keeps its ordering and next-step rules under How it works (end-user testing loop 3 tick 122).</summary>
public class BloodOrdersIntroTests : BunitContext
{
    // TEST-BB-1472: the intro is one short line; the sort order, the specimen rule and the reserve step sit in a collapsed How it works.
    [Fact]
    public void BloodOrders_ShortIntroAndHowItWorks()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var page = Render<BloodOrders>();
        Assert.DoesNotContain("crossmatched", page.Find("h1 + p.muted").TextContent);
        var help = page.Find("details[data-blood-orders-help]");
        Assert.Null(help.GetAttribute("open"));
        Assert.Contains("rush first", help.TextContent);
        Assert.Contains("crossmatched", help.TextContent);
        Assert.Contains("compatibility checks", help.TextContent);
    }
}
