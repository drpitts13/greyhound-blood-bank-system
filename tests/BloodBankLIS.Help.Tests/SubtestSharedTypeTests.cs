using BloodBankLIS.Application.Admin;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The subtest list says a shared result type once, not in a column (end-user testing loop 3 tick 159).</summary>
public class SubtestSharedTypeTests : BunitContext
{
    private static SubtestDefinitionDto Subtest(long id, string code, SubtestResultType type) => new(
        id, code, code, type, [new SubtestChoiceDto("0", "0", ReactionPolarity.Negative)], 1, true, false, null, null, null);

    // TEST-BB-1506: when every listed subtest is a graded reaction, a line says "All 2 are graded reactions." and there is
    // no Result type column; a pick list among them brings the column back.
    [Fact]
    public void SharedResultType_SaidOnce()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/subtests"] = new List<SubtestDefinitionDto>
            {
                Subtest(1, "IS", SubtestResultType.GradedReaction), Subtest(2, "AHG", SubtestResultType.GradedReaction)
            }
        });
        var page = Render<AdminSubtests>();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-subtest-shared-type]")));

        Assert.Equal("All 2 are graded reactions.", page.Find("[data-subtest-shared-type]").TextContent.Trim());
        Assert.DoesNotContain("Result type", page.FindAll("table.bb thead th").Select(h => h.TextContent.Trim()));

        Assert.Null(AdminSubtests.SharedResultType([Subtest(1, "IS", SubtestResultType.GradedReaction), Subtest(3, "P", SubtestResultType.PickList)]));
        Assert.Equal("free-text subtests", AdminSubtests.SharedTypeWords(SubtestResultType.FreeText));
    }
}
