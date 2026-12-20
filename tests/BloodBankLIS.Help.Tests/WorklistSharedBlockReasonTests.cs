using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The Test Worklist says once why lines are blocked when they share a reason (end-user testing loop 3 tick 141).</summary>
public class WorklistSharedBlockReasonTests : BunitContext
{
    private const string NoSpecimen = "No specimen is linked to this order. Accession a specimen and link it before entering results.";

    private static TestWorkItemDto Blocked(long id, string reason) =>
        new(id, id, 1, "Demo, Patricia", "MRN0001", "XM", "Crossmatch", $"ORD{id}", OrderPriority.Stat, DateTime.UtcNow.AddDays(-2),
            null, null, null, null, false, "O+", false, null, null, null, null, null, null, false, reason);

    // TEST-BB-1491: two lines blocked for no specimen give the reason once above the table and none under the rows; a line
    // blocked for another reason keeps its own (TEST-BB-1306 still holds for a single blocked line).
    [Fact]
    public void SharedBlockReason_ShownOnce()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/test-worklist/pending"] = new List<TestWorkItemDto> { Blocked(1, NoSpecimen), Blocked(2, NoSpecimen) }
        });
        var page = Render<TestWorklist>();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-block-shared-reason]")));

        Assert.Equal("2 tests blocked: " + NoSpecimen, page.Find("[data-block-shared-reason]").TextContent.Trim());
        Assert.Empty(page.FindAll("[data-block-reason]"));

        Assert.Null(TestWorklist.SharedBlockReason([Blocked(1, NoSpecimen), Blocked(2, "Other reason.")]));
    }
}
