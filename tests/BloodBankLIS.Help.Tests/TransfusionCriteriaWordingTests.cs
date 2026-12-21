using BloodBankLIS.Application.Admin;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Transfusion Criteria reads in words and links to the policy that switches it on (end-user testing loop 3 tick 197).</summary>
public class TransfusionCriteriaWordingTests : BunitContext
{
    // TEST-BB-1525: the comparison choices read "< (less than)" and so on, never a code name such as LessThan, and the
    // note about the Facility Policies switch links to that page.
    [Fact]
    public void Comparison_ReadsInWords_AndPolicyIsLinked()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/transfusion-criteria"] = new List<TransfusionIndicationCriterionDto>()
        });
        var page = Render<AdminTransfusionCriteria>();
        page.WaitForAssertion(() => Assert.Contains("No criteria", page.Markup));
        Assert.NotNull(page.Find("a[href='/admin/facility-policies']"));

        page.FindAll("button").First(b => b.TextContent.Trim() == "New criterion").Click();
        var options = page.FindAll("option").Select(o => o.TextContent.Trim()).Where(t => t.Length > 0 && "<>≤≥".Contains(t[0])).ToList();
        Assert.Equal(4, options.Count);
        Assert.Contains("< (less than)", options);
        Assert.DoesNotContain(options, o => o.Contains("LessThan") || o.Contains("GreaterOrEqual"));
    }
}
