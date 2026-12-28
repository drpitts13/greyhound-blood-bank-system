using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The Phases page explains how to set a phase up (end-user testing loop 3 tick 106).</summary>
public class PhasesHelpTests : BunitContext
{
    // TEST-BB-1461: Admin › Phases "How it works" explains adding phases, the interpretation and check-cell settings,
    // and retiring a phase, instead of the earlier note about blank-name list labels.
    [Fact]
    public void PhasesHowItWorks_ExplainsTheSettings()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var page = Render<AdminPhases>();
        var help = page.Find("details.bb-help").TextContent;
        Assert.Contains("Include in interpretation", help);
        Assert.Contains("Validates phase", help);
        Assert.Contains("deactivate it and add a new one", help);
        Assert.DoesNotContain("Phase {id}", help);
    }
}
