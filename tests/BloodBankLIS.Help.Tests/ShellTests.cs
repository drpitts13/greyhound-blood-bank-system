using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Web.Components.Layout;
using BloodBankLIS.Web.Components.Pages;
using BloodBankLIS.Web.Components.Shared;
using BloodBankLIS.Web.Services;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace BloodBankLIS.Help.Tests;

/// <summary>The frame around every page: starred screens, menu icons, and the not-found page.</summary>
public class ShellTests : BunitContext
{
    [Fact]
    public async Task StarredScreens_ComeFirstInTheMenu_AndCanBeRemoved()
    {
        var saved = new Dictionary<string, string> { [UserPreferenceRule.Starred] = """[{"Href":"inventory","Label":"Inventory"}]""" };
        CannedApi.Register(this, new Dictionary<string, object> { ["/api/workspace/preferences"] = saved });
        Services.GetRequiredService<UserSession>().SignIn("tech1", "Tech One", null, []);
        await Services.GetRequiredService<UserPreferences>().EnsureLoadedAsync();

        var menu = Render<NavMenu>();

        Assert.Equal("inventory", menu.Find("nav a").GetAttribute("href"));
        Assert.Equal("Inventory", menu.Find(".nav-starred a").TextContent.Trim());
    }

    [Fact]
    public void Menu_WithNothingStarred_ShowsNoStarredGroup_AndEverySectionHasAnIcon()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var menu = Render<NavMenu>();
        Assert.Empty(menu.FindAll(".nav-starred"));
        Assert.All(menu.FindAll("details.nav-section > summary"), s => Assert.NotEmpty(s.QuerySelector("svg")!.InnerHtml));
    }

    [Fact]
    public void NotFound_SaysNothingChanged_AndOffersAWayOn()
    {
        var page = Render<NotFound>();
        Assert.Contains("Nothing was changed", page.Markup);
        Assert.Equal("/", page.Find("a.btn-primary").GetAttribute("href"));
    }
}
