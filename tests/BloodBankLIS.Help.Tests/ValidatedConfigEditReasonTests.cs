using BloodBankLIS.Application.Admin;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>MTP packs and transport containers ask for the edit reason beside Save (end-user testing loop 3 tick 89).</summary>
public class ValidatedConfigEditReasonTests : BunitContext
{
    // TEST-BB-1444: opening Edit on an MTP pack or a transport container puts the reason for the change in the form
    // beside Save; a new entry, which needs no reason, does not show it.
    [Fact]
    public void EditForms_HaveTheReason()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/mtp-packs"] = new List<MtpPackDefinitionDto> { new(1, "MTP-1", "Adult pack 1", 6, 4, 1, 0, 0, 10, true) },
            ["/api/admin/transport-containers"] = new List<TransportContainerDto>
            {
                new(1, "COOLER-1", "Large cooler", TransportContainerType.Cooler, null, 1m, 10m, 4, 10, true)
            }
        });

        var packs = Render<AdminMtpPacks>();
        packs.WaitForAssertion(() => Assert.Contains("MTP-1", packs.Markup));
        Assert.Empty(packs.FindAll("[data-edit-reason]"));
        packs.FindAll("button").First(b => b.TextContent.Trim() == "Edit").Click();
        Assert.NotNull(packs.Find("[data-edit-reason] input"));

        var containers = Render<AdminTransportContainers>();
        containers.WaitForAssertion(() => Assert.Contains("COOLER-1", containers.Markup));
        Assert.Empty(containers.FindAll("[data-edit-reason]"));
        containers.FindAll("button").First(b => b.TextContent.Trim() == "Edit").Click();
        Assert.NotNull(containers.Find("[data-edit-reason] input"));
    }
}
