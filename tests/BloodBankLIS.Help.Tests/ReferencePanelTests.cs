using BloodBankLIS.Application.Admin;
using BloodBankLIS.Web.Components.Shared;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>In-page reference panels are named apart from page help, and the instrument one scrolls into view (end-user testing loop 3 tick 93).</summary>
public class ReferencePanelTests : BunitContext
{
    // TEST-BB-1446: the instrument panel is titled Mapping reference and scrolls into view when opened (it opens below
    // the editor); the rule panel is titled Rule reference.
    [Fact]
    public void ReferencePanels_AreNamedApartFromHelp_AndTheInstrumentOneScrollsIntoView()
    {
        CannedApi.Register(this, new Dictionary<string, object>());

        var instrument = Render<InstrumentHelpPanel>(p => p.Add(x => x.Catalog, new List<InstrumentDataItemDto>()));
        Assert.Equal("Mapping reference", instrument.Find("h3").TextContent);
        Assert.True(instrument.Find("#instrument-help").HasAttribute("data-scroll-on-show"));

        var rules = Render<RuleHelpPanel>();
        Assert.Equal("Rule reference", rules.Find("h3").TextContent);
    }
}
