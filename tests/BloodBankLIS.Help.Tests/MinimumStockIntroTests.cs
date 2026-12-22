using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Minimum stock opens with one line and keeps its counting rules under How it works (end-user testing loop 3 tick 119).</summary>
public class MinimumStockIntroTests : BunitContext
{
    // TEST-BB-1470: the intro is one short line; On hand, the ABO/Rh minimum, Open orders and the Supplier orders link sit
    // in a collapsed How it works.
    [Fact]
    public void MinimumStock_ShortIntroAndHowItWorks()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var page = Render<MinimumStock>();
        var intro = page.Find("h1 + p.muted");
        Assert.DoesNotContain("Open orders", intro.TextContent);
        var help = page.Find("details[data-min-stock-help]");
        Assert.Null(help.GetAttribute("open"));
        Assert.Contains("Open orders", help.TextContent);
        Assert.Contains("O negative", help.TextContent);
        Assert.NotNull(help.QuerySelector("a[href='/inventory/orders']"));
    }
}
