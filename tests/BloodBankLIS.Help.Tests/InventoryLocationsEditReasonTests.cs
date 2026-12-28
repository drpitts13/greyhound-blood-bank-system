using BloodBankLIS.Application.Admin;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Inventory Locations: the edit reason sits beside Save, and satellite is said once (end-user testing loop 3 tick 88).</summary>
public class InventoryLocationsEditReasonTests : BunitContext
{
    private static InventoryLocationAdminDto Location(long id, string code, LocationType type, bool satellite) => new(
        id, code, code + " name", type, true, null, true, satellite, true, false, satellite,
        true, false, false, false, true, 1m, 6m, null, null, true);

    // TEST-BB-1443: a satellite refrigerator shows no extra Satellite badge, a refrigerator marked satellite does, and
    // Edit puts the reason for the change in the form beside Save.
    [Fact]
    public void EditForm_HasTheReason_AndSatelliteIsSaidOnce()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/inventory-locations"] = new List<InventoryLocationAdminDto>
            {
                Location(1, "OR-FRIDGE", LocationType.SatelliteRefrigerator, satellite: true),
                Location(2, "ER-FRIDGE", LocationType.Refrigerator, satellite: true)
            }
        });
        var page = Render<AdminInventoryLocations>();
        page.WaitForAssertion(() => Assert.Contains("OR-FRIDGE", page.Markup));

        var rows = page.FindAll("tbody tr");
        Assert.DoesNotContain("badge-amber\">Satellite", rows.Single(r => r.TextContent.Contains("OR-FRIDGE")).InnerHtml);
        Assert.Contains("badge-amber\">Satellite", rows.Single(r => r.TextContent.Contains("ER-FRIDGE")).InnerHtml);

        Assert.Empty(page.FindAll("[data-edit-reason]"));
        rows.Single(r => r.TextContent.Contains("OR-FRIDGE")).QuerySelectorAll("button").First(b => b.TextContent.Trim() == "Edit").Click();
        Assert.NotNull(page.Find("[data-edit-reason] input"));
    }
}
