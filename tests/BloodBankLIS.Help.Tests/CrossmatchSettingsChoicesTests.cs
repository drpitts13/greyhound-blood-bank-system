using BloodBankLIS.Application.Admin;
using BloodBankLIS.Application.PatientWorkspace;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Crossmatch Settings keeps the electronic and serologic choices apart (end-user testing loop 3 tick 99).</summary>
public class CrossmatchSettingsChoicesTests : BunitContext
{
    // TEST-BB-1452: the serologic default lists leave out the electronic crossmatch test, and the electronic list leaves
    // out the serologic defaults.
    [Fact]
    public void SerologicAndElectronicLists_LeaveEachOtherOut()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/crossmatch-settings"] = new CrossmatchSettingsDto(1, "XM", "CXM", "EXM", 2, 2, 2, 1, false,
                new List<CrossmatchTestOptionDto>
                {
                    new("EXM", "Electronic Crossmatch", ResultValueType.Crossmatch),
                    new("XM", "Crossmatch", ResultValueType.Crossmatch),
                    new("CXM", "Complex Crossmatch", ResultValueType.ComplexCrossmatch)
                })
        });
        var page = Render<AdminCrossmatchSettings>();
        page.WaitForAssertion(() => Assert.Equal(3, page.FindAll("select").Count(s => s.QuerySelectorAll("option").Length > 0)));

        var selects = page.FindAll("select").Where(s => s.QuerySelector("option[value='XM'], option[value='EXM']") is not null).ToList();
        string[] Codes(int i) => selects[i].QuerySelectorAll("option").Select(o => o.GetAttribute("value")!).ToArray();
        Assert.Equal(new[] { "XM", "CXM" }, Codes(0));
        Assert.Equal(new[] { "XM", "CXM" }, Codes(1));
        Assert.Equal(new[] { "EXM" }, Codes(2));
    }
}
