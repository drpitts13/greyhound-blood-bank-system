using BloodBankLIS.Application.Admin;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The Blood Suppliers intro reads plainly (end-user testing loop 3 tick 78).</summary>
public class BloodSuppliersIntroTests : BunitContext
{
    // TEST-BB-1435: the intro states what is required, that the code is fixed once saved and how to retire a supplier,
    // without the internal wording about blank names and supplier ids.
    [Fact]
    public void Intro_ReadsPlainly()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/blood-suppliers"] = new List<BloodSupplierDto>()
        });
        var intro = Render<AdminBloodSuppliers>().Find("[data-suppliers-intro]").TextContent;

        Assert.Contains("cannot be changed after saving", intro);
        Assert.Contains("deactivate a supplier", intro);
        Assert.DoesNotContain("supplier id", intro);
        Assert.DoesNotContain("blank name", intro);
    }
}
