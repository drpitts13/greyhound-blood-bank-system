using BloodBankLIS.Application.Admin;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Web.Components.Pages.Admin;
using BloodBankLIS.Web.Services;
using Bunit;

namespace BloodBankLIS.Help.Tests;

public class PolicyTextTests : BunitContext
{
    // Nothing a policy says may be lost in plain wording, and what an expert must confirm stays marked.
    [Fact]
    public void EveryPolicy_KeepsItsWords_AndItsExpertMark()
    {
        static string Bare(string s) => new(s.Where(char.IsLetterOrDigit).ToArray());
        foreach (var policy in FacilityPolicyCatalog.All)
        {
            var (first, rest, check) = PolicyText.Split(policy.Description);
            Assert.NotEqual("", first);
            var expected = policy.Description.Replace("When true, ", "If yes, ").Replace("When false, ", "If no, ");
            Assert.Equal(expected.Contains("SME VERIFICATION"), check is not null);
            var shown = first + rest + check;
            Assert.Equal(Bare(expected).Length, Bare(shown).Length);
            Assert.DoesNotContain("SoftBank", policy.Description + policy.Citation);
            Assert.DoesNotContain("SafeTrace", policy.Description + policy.Citation);
        }
    }

    // One section and one setting are open at a time; a search looks in every section.
    [Fact]
    public void Page_OpensOneSectionAndOneSetting()
    {
        static FacilityPolicyDto Of(long id, FacilityPolicyDefinition d) => new(id, d.Key, d.DefaultValue, d.Category, d.DisplayName, d.Description, d.Citation, d.Kind.ToString(), d.DefaultValue, d.MinInclusive, d.MaxInclusive, false);
        var some = FacilityPolicyCatalog.All.Where(p => p.Category is "Patient" or "Specimen").ToList();
        CannedApi.Register(this, new Dictionary<string, object> { ["/api/admin/facility-policies"] = some.Select((d, i) => Of(i + 1, d)).ToList() });
        var page = Render<AdminFacilityPolicies>();
        page.WaitForAssertion(() => Assert.Single(page.FindAll(".bb-settings section")));
        page.FindAll(".bb-setting > button")[0].Click();
        page.FindAll(".bb-setting > button")[1].Click();
        Assert.Single(page.FindAll(".bb-setting[data-open]"));
        page.Find("input[placeholder^='Find a setting']").Input("a");
        Assert.Equal(2, page.FindAll(".bb-settings section").Count);
    }
}
