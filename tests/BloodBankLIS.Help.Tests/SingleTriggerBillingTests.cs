using BloodBankLIS.Application.Admin;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Billing maps with only one possible trigger do not show it (end-user testing loop 3 ticks 86 and 87).</summary>
public class SingleTriggerBillingTests : BunitContext
{
    private void Canned() => CannedApi.Register(this, new Dictionary<string, object>
    {
        ["/api/admin/action-billings"] = new List<ActionBillingDto>
        {
            new(1, 7, "IRRAD", "Irradiate", 3, "BB-IRRAD", "Irradiation of blood product", 85m, "Irradiate", BillingTriggerType.ActionCompleted, true)
        },
        ["/api/admin/test-service-billings"] = new List<TestServiceBillingDto>
        {
            new(1, 4, "BB-ABORH", "ABO/Rh typing", 35m, "ABO/Rh", BillingTriggerType.TestVerified, "ABORH", true)
        },
        ["/api/admin/product-billings"] = new List<ProductBillingDto>
        {
            new(1, 5, "BB-RBC-TX", "Red blood cell unit transfused", 75m, "RBC transfused", BillingTriggerType.UnitTransfused, "E0336", true)
        }
    });

    // TEST-BB-1441: Action Billing and Test/Service Billing list their rows with no Trigger column (each allows one
    // trigger, stated in the intro); Product Billing, which offers issued or transfused, keeps it.
    [Fact]
    public void SingleTriggerMaps_HaveNoTriggerColumn()
    {
        Canned();
        var action = Render<AdminActionBilling>();
        action.WaitForAssertion(() => Assert.Contains("BB-IRRAD", action.Markup));
        Assert.DoesNotContain("<th>Trigger</th>", action.Markup);
        Assert.Contains("When an order action is completed", action.Markup);

        var test = Render<AdminTestServiceBilling>();
        test.WaitForAssertion(() => Assert.Contains("BB-ABORH", test.Markup));
        Assert.DoesNotContain("<th>Trigger</th>", test.Markup);
        Assert.Contains("When a test is verified", test.Markup);
    }

    // TEST-BB-1442: Product Billing's intro names both triggers it offers, and its column reads in words.
    [Fact]
    public void ProductBilling_IntroNamesBothTriggers()
    {
        Canned();
        var page = Render<AdminProductBilling>();
        page.WaitForAssertion(() => Assert.Contains("BB-RBC-TX", page.Markup));
        Assert.Contains("issued or transfused", page.Find("[data-product-billing-intro]").TextContent);
        Assert.Contains("<th>ISBT product code</th>", page.Markup);
        Assert.Contains("<th>Trigger</th>", page.Markup);
    }
}
