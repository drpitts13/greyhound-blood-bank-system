using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace BloodBankLIS.Help.Tests;

/// <summary>Builder pages explain the builder, not list-label internals (end-user testing loop 3 tick 107).</summary>
public class BlankNameNotesRemovedTests : BunitContext
{
    // TEST-BB-1462: the Tests, Subtests, Test Groupers, Reflex Rules, Products, Modification Rules and Blood Attributes
    // pages no longer carry the note about how a blank name is labelled, and Test Groupers explains what a grouper does.
    [Theory]
    [InlineData(typeof(AdminTests))]
    [InlineData(typeof(AdminSubtests))]
    [InlineData(typeof(AdminTestGroupers))]
    [InlineData(typeof(AdminReflexRules))]
    [InlineData(typeof(AdminProducts))]
    [InlineData(typeof(AdminModificationRules))]
    [InlineData(typeof(AdminBloodAttributes))]
    public void BuilderPage_HasNoBlankNameNote(Type page)
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var cut = Render(b => { b.OpenComponent(0, page); b.CloseComponent(); });
        Assert.DoesNotContain("{id}", cut.Markup);
        Assert.DoesNotContain("is not written onto", cut.Markup);
        if (page == typeof(AdminTestGroupers))
        {
            Assert.Contains("adds a line for each member test", cut.Find("[data-groupers-help]").TextContent);
        }
    }
}
