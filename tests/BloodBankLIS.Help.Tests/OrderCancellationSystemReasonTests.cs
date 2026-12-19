using BloodBankLIS.Application.Admin;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The reason the system uses for expired-specimen cancellations says so (end-user testing loop 3 tick 77).</summary>
public class OrderCancellationSystemReasonTests : BunitContext
{
    // TEST-BB-1434: only the row whose code the expired-specimen sweep uses is marked as used by the system.
    [Fact]
    public void SystemReason_IsMarked_OnlyOnItsRow()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/order-cancellation-reasons"] = new List<OrderCancellationReasonDto>
            {
                new(1, "DUP", "Duplicate order", 10, true),
                new(2, ExpiredSpecimenOrderDisposition.CancellationReasonCode, "Specimen expired.", 50, true)
            }
        });
        var page = Render<AdminOrderCancellationReasons>();
        page.WaitForAssertion(() => Assert.Contains("Duplicate order", page.Markup));

        var note = Assert.Single(page.FindAll("[data-system-reason]"));
        Assert.Contains("expired specimen", note.TextContent);
        Assert.Contains("Specimen expired.", note.ParentElement!.TextContent);
    }
}
