using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The P-tag designer is headed with the name the menu uses (end-user testing loop 3 tick 101).</summary>
public class PtagLayoutTitleTests : BunitContext
{
    // TEST-BB-1453: Admin › P-tag layout is headed "P-tag layout", the same as its menu entry and Admin home card.
    [Fact]
    public void PtagPage_IsHeadedLikeItsMenuEntry()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var page = Render<AdminPtag>();
        Assert.Equal("P-tag layout", page.Find("h1").TextContent.Trim());
    }
}
