using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The supervisor queue says once that the user performed the QC rows waiting on someone else (loop 3 tick 146).</summary>
public class SupervisorOwnQcNoteTests : BunitContext
{
    private static SupervisorQueueItemDto Own(string lot) =>
        new(SupervisorQueueRule.KindReagentQc, $"Reagent QC unreviewed — lot {lot}", "QC of 2026-11-12 not reviewed: expected 4+, read 4+ (passed)." + SupervisorQueue.OwnQcNote,
            "/reagents", "Open");

    // TEST-BB-1496: two of the user's own QC rows give the note once above the table and drop it from each row's detail.
    [Fact]
    public void OwnQcNote_SaidOnce()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/supervisor-queue"] = new List<SupervisorQueueItemDto> { Own("A1-1"), Own("AB-2") }
        });
        var page = Render<SupervisorQueue>();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-own-qc-shared]")));

        Assert.Equal("You performed 2 of these QC readings: another person reviews them.", page.Find("[data-own-qc-shared]").TextContent.Trim());
        Assert.DoesNotContain("You performed it", page.Find("table.bb").TextContent);
    }
}
