using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Billing maps with only one possible trigger do not show it (end-user testing loop 3 tick 86).</summary>
public class SingleTriggerBillingTests : BunitContext
{
    // TEST-BB-1441: Action Billing and Test/Service Billing have no Trigger column (each allows one trigger, stated in
    // the intro); Product Billing, which offers issued or transfused, keeps it.
    [Fact]
    public void SingleTriggerMaps_HaveNoTriggerColumn()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        Assert.DoesNotContain("<th>Trigger</th>", Render<AdminActionBilling>().Markup);
        Assert.DoesNotContain("<th>Trigger</th>", Render<AdminTestServiceBilling>().Markup);
        Assert.Contains("When an order action is completed", Render<AdminActionBilling>().Markup);
        Assert.Contains("When a test is verified", Render<AdminTestServiceBilling>().Markup);
    }
}
