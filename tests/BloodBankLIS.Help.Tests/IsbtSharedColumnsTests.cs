using BloodBankLIS.Application.Admin;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The ISBT code list says a shared status and version once, not in a column (end-user testing loop 3 tick 151).</summary>
public class IsbtSharedColumnsTests : BunitContext
{
    private static IsbtProductCodeDto Code(long id, string code, bool placeholder, string version) =>
        new(id, code, "RED BLOOD CELLS|example", "RBC", null, null, false, null, null, version, placeholder, false);

    // TEST-BB-1501: when every listed code is a placeholder on one version, the count line says "all Pending ICCBBA
    // (version ...)" and there is no Status or Version column; a licensed row among them brings both columns back.
    [Fact]
    public void SharedStatusAndVersion_SaidOnce()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/isbt-product-codes"] = new List<IsbtProductCodeDto> { Code(1, "E0336", true, "SUBSET"), Code(2, "E0332", true, "SUBSET") }
        });
        var page = Render<AdminIsbtProductCodes>();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-isbt-count]")));

        Assert.Equal("2 of 2 codes, all Pending ICCBBA (version SUBSET).", page.Find("[data-isbt-count]").TextContent.Trim());
        var heads = page.FindAll("table.bb thead th").Select(h => h.TextContent.Trim()).ToList();
        Assert.DoesNotContain("Status", heads);
        Assert.DoesNotContain("Version", heads);

        IReadOnlyList<IsbtProductCodeDto> mixed = [Code(1, "E0336", true, "SUBSET"), Code(3, "E0150", false, "ICCBBA-2026")];
        Assert.Null(AdminIsbtProductCodes.SharedValue(mixed, AdminIsbtProductCodes.StatusText));
        Assert.Null(AdminIsbtProductCodes.SharedValue(mixed, c => c.StandardVersion));
    }
}
