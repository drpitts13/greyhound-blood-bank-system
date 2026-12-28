using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Charge Rules says it is the fallback and links every billing screen (end-user testing loop 3 tick 85).</summary>
public class ChargeRulesPageTests : BunitContext
{
    // TEST-BB-1440: the page links to all three billing maps (Action Billing included) and How it works says a charge
    // rule applies only when none of them has an entry, without the internal wording about blank product names.
    [Fact]
    public void Page_LinksEveryBillingMap_AndExplainsTheFallback()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var page = Render<AdminChargeRules>();

        foreach (var href in new[] { "/admin/charge-codes", "/admin/product-billing", "/admin/action-billing", "/admin/test-service-billing" })
        {
            Assert.NotNull(page.Find($"a[href='{href}']"));
        }

        Assert.Contains("used only when", page.Find("[data-charge-rule-fallback]").TextContent);
        Assert.DoesNotContain("Product {id}", page.Markup);
    }
}
