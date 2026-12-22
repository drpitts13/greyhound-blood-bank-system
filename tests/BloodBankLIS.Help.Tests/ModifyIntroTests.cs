using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Modify Products opens with one short line; the list of types sits under How it works (end-user testing loop 3 tick 152).</summary>
public class ModifyIntroTests : BunitContext
{
    // TEST-BB-1502: the intro is one line, the 13 modification types and what happens to the source are under a
    // collapsed How it works, which says where to add a missing modification rule.
    [Fact]
    public void Intro_IsOneLine_TypesUnderHowItWorks()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var page = Render<Modifications>();

        var intro = page.Find("h1 + p.muted").TextContent.Trim();
        Assert.Equal("Scan a unit, then pick one of the modifications set up for its product.", intro);
        var help = page.Find("details[data-modify-help]");
        Assert.False(help.HasAttribute("open"));
        Assert.Contains("pathogen-reduce", help.TextContent);
        Assert.Contains("Modification rules", help.TextContent);
        Assert.Contains("An aliquot leaves the parent available", help.TextContent);
    }
}
