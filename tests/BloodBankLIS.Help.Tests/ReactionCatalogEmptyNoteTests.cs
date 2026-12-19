using BloodBankLIS.Application.Admin;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>An empty reaction or treatment list says so (end-user testing loop 3 tick 82).</summary>
public class ReactionCatalogEmptyNoteTests : BunitContext
{
    // TEST-BB-1438: with only No treatment active, the Treatments tab says none are set up; the Reactions tab, which has
    // entries, says nothing.
    [Fact]
    public void EmptyList_IsNamed_OnlyOnItsTab()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/reaction-catalog"] = new List<ReactionCatalogEntryDto>
            {
                new(1, ReactionCatalogKind.ReactionType, "NONE", "No reaction", 0, true, true),
                new(2, ReactionCatalogKind.ReactionType, "TACO", "Transfusion-associated circulatory overload", 70, true, false),
                new(3, ReactionCatalogKind.Treatment, "NONE", "No treatment", 0, true, true),
                new(4, ReactionCatalogKind.Treatment, "WASH", "Washed products", 10, false, false)
            }
        });
        var page = Render<AdminReactionCatalog>();
        page.WaitForAssertion(() => Assert.Contains("TACO", page.Markup));
        Assert.Empty(page.FindAll("[data-catalog-empty]"));

        page.FindAll("button").First(b => b.TextContent.Trim() == "Treatments").Click();
        var note = page.Find("[data-catalog-empty]").TextContent;
        Assert.Contains("No treatments are set up yet", note);
        Assert.Contains("only choose No treatment", note);
    }
}
