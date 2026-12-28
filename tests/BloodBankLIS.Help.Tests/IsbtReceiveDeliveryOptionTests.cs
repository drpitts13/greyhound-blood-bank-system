using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Web.Components.Pages;

namespace BloodBankLIS.Help.Tests;

/// <summary>ISBT Receive names an open delivery as a receiver knows it (end-user testing loop 3 tick 121).</summary>
public class IsbtReceiveDeliveryOptionTests
{
    // TEST-BB-1471: the option shows supplier, packing list, arrival date and units received, not the database id; with no
    // expected count it shows only the units received.
    [Fact]
    public void DeliveryOptionText_NamesTheDeliveryWithoutItsId()
    {
        var arrived = new DateTime(2026, 11, 12, 15, 0, 0, DateTimeKind.Utc);
        var delivery = new OpenDeliveryDto(3, 1, "ARC", "American Red Cross", "PL-UAT-2", arrived, arrived, 5, 2);
        var text = IsbtReceive.DeliveryOptionText(delivery);
        Assert.StartsWith("American Red Cross · packing list PL-UAT-2 · arrived ", text);
        Assert.EndsWith(" · 2 of 5 received", text);
        Assert.DoesNotContain("3 —", text);

        var unplanned = delivery with { PackingListNumber = null, ExpectedQuantity = 0 };
        Assert.DoesNotContain("packing list", IsbtReceive.DeliveryOptionText(unplanned));
        Assert.EndsWith(" · 2 received", IsbtReceive.DeliveryOptionText(unplanned));
    }
}
