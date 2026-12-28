using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages.Admin;
using BloodBankLIS.Web.Services;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Interface Setup names interface types as acronyms and says its transport notes once (end-user testing loop 3 tick 116).</summary>
public class InterfaceSetupWordingTests : BunitContext
{
    // TEST-BB-1468: ADT and BPAM interface types read as acronyms; the New interface form keeps the MLLP and polling notes
    // in How it works only, and its path field no longer mentions HTTP, which is not a transport.
    [Fact]
    public void InterfaceSetup_AcronymsAndOneSetOfNotes()
    {
        Assert.Equal("ADT", Ui.EnumText(InterfaceType.Adt));
        Assert.Equal("BPAM", Ui.EnumText(InterfaceType.Bpam));

        CannedApi.Register(this, new Dictionary<string, object>());
        var page = Render<AdminHl7Endpoints>();
        page.FindAll("button").First(b => b.TextContent.Trim() == "New interface").Click();
        Assert.NotNull(page.Find("[data-hl7-polling]"));
        Assert.DoesNotContain("listened on by the API process", page.Markup);
        Assert.DoesNotContain("file / HTTP", page.Markup);
    }
}
