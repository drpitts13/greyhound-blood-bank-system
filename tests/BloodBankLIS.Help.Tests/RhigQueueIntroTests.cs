using BloodBankLIS.Application.Immunohematology;
using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The RhIG queue opens with a one-line intro, details under How it works (end-user testing loop 3 tick 137).</summary>
public class RhigQueueIntroTests : BunitContext
{
    // TEST-BB-1488: the intro is one short line; Ready, To give and Suggested are explained in a collapsed How it works.
    [Fact]
    public void RhigQueue_ShortIntro_DetailsCollapsed()
    {
        CannedApi.Register(this, new Dictionary<string, object> { ["/api/rhig/open"] = new List<RhigQueueItemDto>() });
        var page = Render<RhigQueue>();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-rhig-help]")));

        var intro = page.Find("h1 + p.muted").TextContent.Trim();
        Assert.True(intro.Length < 140, intro);
        var help = page.Find("[data-rhig-help]");
        Assert.False(help.HasAttribute("open"));
        Assert.Contains("Ready", help.TextContent);
        Assert.Contains("OCD-069", help.TextContent);
    }
}
