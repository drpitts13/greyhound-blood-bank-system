using BloodBankLIS.Application.Admin;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The product form can add a new attribute to the catalog (end-user testing loop 3 tick 185).</summary>
public class AdminProductsNewAttributeTests : BunitContext
{
    // TEST-BB-1518: "+ New attribute" opens a code and name box beside the attribute toggles; Add stays disabled until
    // both are typed, and Cancel closes the box without adding anything.
    [Fact]
    public void NewAttribute_OpensBox_AddNeedsCodeAndName()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/products"] = new List<ProductDefinitionDto>(),
            ["/api/admin/products/attributes"] = new List<ProductAttributeDto> { new(1, "IRRAD", "Irradiated", null, true) }
        });
        var page = Render<AdminProducts>();
        page.WaitForAssertion(() => Assert.NotNull(page.FindAll("button").FirstOrDefault(b => b.TextContent.Trim() == "New product")));
        page.FindAll("button").First(b => b.TextContent.Trim() == "New product").Click();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-product-attr-add]")));

        page.Find("[data-product-attr-add]").Click();
        var box = page.Find("[data-product-attr-new]");
        Assert.True(Button(page, "Add").HasAttribute("disabled"));

        page.Find("[aria-label='New attribute code']").Input("HBSNEG");
        Assert.True(Button(page, "Add").HasAttribute("disabled"));
        page.Find("[aria-label='New attribute name']").Input("HbS Negative");
        Assert.False(Button(page, "Add").HasAttribute("disabled"));

        page.Find("[data-product-attr-new] .btn-ghost").Click();
        Assert.Empty(page.FindAll("[data-product-attr-new]"));
        Assert.NotNull(page.Find("[data-product-attr-add]"));
        Assert.NotNull(box);
    }

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<AdminProducts> page, string text) =>
        page.FindAll("[data-product-attr-new] button").First(b => b.TextContent.Trim() == text);
}
