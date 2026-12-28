using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Web.Components.Pages;
using BloodBankLIS.Web.Services;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The HL7 page says once why outbound messages wait when they all wait for the same reason (end-user testing loop 3 tick 133).</summary>
public class Hl7SharedWaitingReasonTests : BunitContext
{
    // TEST-BB-1484: three messages all waiting for no interface give the reason once with a single Set up an interface link,
    // and the rows drop the Why column; mixed reasons keep it per row.
    [Fact]
    public void WaitingMessages_SharedReasonShownOnce()
    {
        var now = DateTime.UtcNow;
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/hl7/outbound/waiting"] = Enumerable.Range(1, 3)
                .Select(i => new Hl7OutboundWaitingVm(i, "DFT^P03", $"DFT-{i}", now.AddDays(-i), 0, 5, OutboundMessageWaitRule.NoInterface, true))
                .ToList(),
            ["/api/hl7/messages"] = new List<Hl7MessageVm>()
        });
        var page = Render<Hl7>();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-waiting-shared-reason]")));

        Assert.Contains("All 3: " + OutboundMessageWaitRule.NoInterface, page.Find("[data-waiting-shared-reason]").TextContent);
        Assert.Single(page.FindAll("[data-waiting-setup]"));
        Assert.DoesNotContain(OutboundMessageWaitRule.NoInterface, page.Find("[data-waiting='1']").TextContent);
        Assert.DoesNotContain(page.Find("[data-outbound-waiting]").QuerySelectorAll("th"), th => th.TextContent == "Why");

        Assert.Null(Hl7.SharedWaitingReason(["a", "b"]));
        Assert.Null(Hl7.SharedWaitingReason(["a"]));
    }
}
