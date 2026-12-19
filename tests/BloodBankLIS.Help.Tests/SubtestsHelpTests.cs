using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The Subtests page says where phases are assigned (end-user testing loop 3 tick 109).</summary>
public class SubtestsHelpTests : BunitContext
{
    // TEST-BB-1463: Admin › Subtests How it works says phases are given to each subtest in a test's panel on Tests,
    // not on the subtest, and links Tests.
    [Fact]
    public void SubtestsHowItWorks_PointsToTestsForPhases()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var page = Render<AdminSubtests>();
        var help = page.Find("details.bb-help");
        Assert.DoesNotContain("are assigned here", help.TextContent);
        Assert.Contains("Phases (IS, 37°C, AHG) are not set here", help.TextContent);
        Assert.NotNull(help.QuerySelector("a[href='/admin/tests']"));
    }
}
