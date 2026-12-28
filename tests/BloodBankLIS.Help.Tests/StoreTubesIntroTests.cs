using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Store tubes opens with a one-line intro, details under How it works (end-user testing loop 3 tick 140).</summary>
public class StoreTubesIntroTests : BunitContext
{
    // TEST-BB-1490: the intro is one short line; what is kept, the retention policy and the Store/Discard buttons are explained
    // in a collapsed How it works.
    [Fact]
    public void StoreTubes_ShortIntro_DetailsCollapsed()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var page = Render<StoreTubes>();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-store-tubes-help]")));

        var intro = page.Find("h1 + p.muted").TextContent.Trim();
        Assert.True(intro.Length < 120, intro);
        var help = page.Find("[data-store-tubes-help]");
        Assert.False(help.HasAttribute("open"));
        Assert.Contains("OCD-070", help.TextContent);
        Assert.Contains("open reaction investigation", help.TextContent);
    }
}
