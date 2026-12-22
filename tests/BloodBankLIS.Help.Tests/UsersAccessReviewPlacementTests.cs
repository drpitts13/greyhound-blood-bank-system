using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The periodic access review sits folded below the user list (end-user testing loop 3 tick 96).</summary>
public class UsersAccessReviewPlacementTests : BunitContext
{
    // TEST-BB-1449: the access review is a folded section after the user filter, and its heading says none is recorded yet.
    [Fact]
    public void AccessReview_IsFoldedBelowTheUserList()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var page = Render<AdminUsers>();
        var review = page.Find("[data-access-review]");
        Assert.Equal("DETAILS", review.TagName);
        Assert.Contains("none recorded yet", review.QuerySelector("summary")!.TextContent);
        Assert.True(page.Markup.IndexOf("Filter by username", StringComparison.Ordinal)
            < page.Markup.IndexOf("data-access-review", StringComparison.Ordinal));
    }
}
