using BloodBankLIS.Application.Admin;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Products shows the retype tests beneath only when one is missing (end-user testing loop 3 tick 149).</summary>
public class AdminProductsRetypeTestsTests : BunitContext
{
    private static ProductDefinitionDto Product(long id, string code, ComponentClass cls, bool retype, string? isbt) => new(
        id, code, code + " name", cls, null, null, retype, retype, retype, retype, isbt, null, null, null, null, null, 1, true, [],
        RhPositiveRetypeTestCode: retype ? "RT-POS" : null, RhNegativeRetypeTestCode: null);

    // TEST-BB-1498 (end-user testing loop 3 tick 149): a product with both retype tests set reads just "Yes", the tests on
    // hover; one with a test not set still shows them beneath (TEST-BB-1387).
    [Fact]
    public void RetypeTests_ShownBeneathOnlyWhenOneIsNotSet()
    {
        var both = Product(1, "RBC-LR", ComponentClass.RedBloodCells, true, "E0336") with { RhNegativeRetypeTestCode = "RT-NEG" };
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/products"] = new List<ProductDefinitionDto> { both }
        });
        var page = Render<AdminProducts>();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-product-retype='RBC-LR']")));

        var cell = page.Find("[data-product-retype='RBC-LR']");
        Assert.Equal("Yes", cell.TextContent.Trim());
        Assert.Contains("RT-POS · RT-NEG", cell.QuerySelector("span")!.GetAttribute("title"));
        Assert.Contains("Related setup", page.Find("[data-product-related-setup]").TextContent);
    }
}
