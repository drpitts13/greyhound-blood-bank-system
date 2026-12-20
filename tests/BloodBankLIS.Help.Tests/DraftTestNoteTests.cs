using BloodBankLIS.Application.Admin;
using BloodBankLIS.Application.Reference;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Shared;

namespace BloodBankLIS.Help.Tests;

/// <summary>Builder pickers name the draft tests they leave out (end-user testing loop 3 tick 161).</summary>
public class DraftTestNoteTests
{
    private static TestDefinitionDto Admin(string code, bool isDraft, bool isActive) => new(
        0, code, code, TestCategory.Other, ResultValueType.Coded, null, [], [], null, null, null, 0, false, null, false,
        false, false, false, [], null, false, 1, isActive, isDraft, null, null, null);

    // TEST-BB-1508: a draft not offered is named, in code order; an offered test and a retired (not draft) one are not.
    [Fact]
    public void LeftOut_IsDraftsNotOffered()
    {
        var offered = new List<TestDefinitionListItemDto> { new("DAT", "Direct Antiglobulin Test", TestCategory.DirectAntiglobulinTest) };
        var admin = new[] { Admin("DAT", false, true), Admin("ELUTION", true, false), Admin("ABTITER", true, false), Admin("OLD", false, false) };

        Assert.Equal(["ABTITER", "ELUTION"], DraftTestNote.LeftOut(offered, admin));
        Assert.Equal("2 draft tests are not listed (ABTITER, ELUTION). Activate them on", DraftTestNote.Text(DraftTestNote.LeftOut(offered, admin)));
    }
}
