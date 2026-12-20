using BloodBankLIS.Application.Admin;
using BloodBankLIS.Application.Reference;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.ValueObjects;
using BloodBankLIS.Web.Components;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>
/// Result entry, rendered: every required reaction started at the first grade ("0"), so a form saved untouched recorded
/// negative reactions nobody read (Cycle 590). A required reading now starts blank and the save names what is missing.
/// </summary>
public class TestResultEntryPanelTests : BunitContext
{
    private static readonly IReadOnlyList<SubtestChoiceDto> Grades = SubtestChoiceDefinitions.DefaultGradedReaction()
        .Select(c => new SubtestChoiceDto(c.Code, c.Label, c.Polarity))
        .ToList();

    private static TestWorkItemDto WorkItem() => new(
        1, 1, 1, "Demo, Newborn", "MRN0002", "ABORH", "ABO/Rh type", "ORD-1", OrderPriority.Routine, DateTime.UtcNow,
        "ACC-1", 1, SpecimenStatus.Accepted, DateTime.UtcNow.AddDays(2), false, null, false, null,
        null, null, null, null, null, true, null);

    private IRenderedComponent<TestResultEntryPanel> RenderAboRh()
    {
        var definition = new TestDefinitionForEntryDto(
            "ABORH", "ABO/Rh type", ResultValueType.AboRh, null,
            [
                new ResolvedPanelSubtestDto("ANTI-A", "Anti-A", SubtestResultType.GradedReaction, Grades, true, 1),
                new ResolvedPanelSubtestDto("ANTI-B", "Anti-B", SubtestResultType.GradedReaction, Grades, true, 2),
                new ResolvedPanelSubtestDto("ANTI-D", "Anti-D", SubtestResultType.GradedReaction, Grades, true, 3),
                new ResolvedPanelSubtestDto("CTL", "Control", SubtestResultType.GradedReaction, Grades, false, 4)
            ],
            [], [], null, false);
        CannedApi.Register(this, new Dictionary<string, object> { ["/api/reference/test-definitions/ABORH"] = definition });
        var panel = Render<TestResultEntryPanel>(p => p.Add(x => x.WorkItem, WorkItem()));
        panel.WaitForAssertion(() => Assert.Contains("Anti-D", panel.Markup));
        return panel;
    }

    // TEST-BB-684: required reactions start blank with a "—" choice; an optional one starts Not tested.
    [Fact]
    public void RequiredReactions_StartBlank()
    {
        var panel = RenderAboRh();
        var selects = panel.FindAll("tbody select");

        Assert.Equal(4, selects.Count);
        foreach (var required in selects.Take(3))
        {
            Assert.Equal(string.Empty, required.GetAttribute("value"));
            Assert.Equal("—", required.QuerySelector("option")!.TextContent);
        }

        Assert.Equal("NT", selects[3].GetAttribute("value"));
    }

    // TEST-BB-685: saving with readings missing is refused, naming them; nothing is sent.
    [Fact]
    public void Save_WithReadingsMissing_IsRefusedNamingThem()
    {
        var panel = RenderAboRh();
        panel.FindAll("tbody select")[0].Change("4+");

        panel.FindAll("button").First(b => b.TextContent.Trim() == "Save result").Click();
        panel.FindAll("button").First(b => b.TextContent.Trim() == "Save for verification").Click();

        panel.WaitForAssertion(() => Assert.Contains("Enter a reading for Anti-B, Anti-D before saving.", panel.Markup));
    }

    // TEST-BB-689: the crossmatch result starts unchosen ("— Select —"), never Compatible.
    [Fact]
    public void CrossmatchResult_StartsUnchosen()
    {
        var definition = new TestDefinitionForEntryDto(
            "XM", "Crossmatch", ResultValueType.Crossmatch, null,
            [new ResolvedPanelSubtestDto("IS", "Immediate spin", SubtestResultType.GradedReaction, Grades, true, 1)],
            [], [], null, false);
        CannedApi.Register(this, new Dictionary<string, object> { ["/api/reference/test-definitions/XM"] = definition });
        var panel = Render<TestResultEntryPanel>(p => p.Add(x => x.WorkItem, WorkItem() with { TestCode = "XM", TestName = "Crossmatch" }));
        panel.WaitForAssertion(() => Assert.Contains("Crossmatch result", panel.Markup));

        var result = panel.FindAll("label").First(l => l.TextContent == "Crossmatch result").ParentElement!.QuerySelector("select")!;
        Assert.True(string.IsNullOrEmpty(result.GetAttribute("value")));
        Assert.Equal("— Select —", result.QuerySelector("option")!.TextContent);
    }

    // TEST-BB-692: the interpreted ABO and Rh(D) start unchosen (before: O / Positive); with every reading entered and
    // no type chosen, the save is refused.
    [Fact]
    public void AboRhInterpretation_StartsUnchosen_AndIsRequired()
    {
        var panel = RenderAboRh();
        foreach (var label in new[] { "Interpreted ABO", "Interpreted Rh(D)" })
        {
            var select = panel.FindAll("label").First(l => l.TextContent == label).ParentElement!.QuerySelector("select")!;
            Assert.True(string.IsNullOrEmpty(select.GetAttribute("value")));
            Assert.Equal("— Select —", select.QuerySelector("option")!.TextContent);
        }

        var readings = panel.FindAll("tbody select");
        readings[0].Change("+/-");
        panel.FindAll("tbody select")[1].Change("+/-");
        panel.FindAll("tbody select")[2].Change("+/-");
        panel.FindAll("button").First(b => b.TextContent.Trim() == "Save result").Click();
        panel.FindAll("button").First(b => b.TextContent.Trim() == "Save for verification").Click();

        panel.WaitForAssertion(() => Assert.Contains("Choose the interpreted ABO and Rh(D).", panel.Markup));
    }

    // TEST-BB-1100 (OCD-091): an entry blocked only because the specimen expired opens for a result tested before it
    // expired, asking for the time tested and the reason; blocked for another reason, it stays closed.
    [Fact]
    public void ExpiredSpecimenOnly_OffersBackEntry_WithTimeAndReason()
    {
        var definition = new TestDefinitionForEntryDto(
            "ABORH", "ABO/Rh type", ResultValueType.AboRh, null,
            [new ResolvedPanelSubtestDto("ANTI-D", "Anti-D", SubtestResultType.GradedReaction, Grades, true, 1)],
            [], [], null, false);
        CannedApi.Register(this, new Dictionary<string, object> { ["/api/reference/test-definitions/ABORH"] = definition });
        var expired = WorkItem() with { CanEnterResults = false, BlockReason = "Specimen ACC-1 has expired.", SpecimenExpiredOnly = true };
        var panel = Render<TestResultEntryPanel>(p => p.Add(x => x.WorkItem, expired));
        panel.WaitForAssertion(() => Assert.Contains("Anti-D", panel.Markup));

        Assert.Contains("Only a result tested before the specimen expired can be entered now", panel.Find("[data-expired-backentry-note]").TextContent);
        Assert.NotNull(panel.Find("[data-result-tested-at]").GetAttribute("open"));
        Assert.Contains("Time tested (required)", panel.Markup);
        Assert.NotNull(panel.Find("[data-expired-specimen-reason]"));

        var held = Render<TestResultEntryPanel>(p => p.Add(x => x.WorkItem, expired with { SpecimenExpiredOnly = false }));
        Assert.Empty(held.FindAll("[data-expired-specimen-reason]"));
        Assert.Contains("Specimen ACC-1 has expired.", held.Markup);
    }

    // TEST-BB-1476 (OCD-095): a specimen type the test does not accept shows the mismatch with a reason and an Authorized by
    // field on the entry form; an accepted type shows neither.
    [Fact]
    public void SpecimenTypeMismatch_AsksForReasonAndAuthorizer()
    {
        var definition = new TestDefinitionForEntryDto(
            "ABORH", "ABO/Rh type", ResultValueType.AboRh, null,
            [new ResolvedPanelSubtestDto("ANTI-D", "Anti-D", SubtestResultType.GradedReaction, Grades, true, 1)],
            [], [], null, false);
        CannedApi.Register(this, new Dictionary<string, object> { ["/api/reference/test-definitions/ABORH"] = definition });
        var mismatch = WorkItem() with { SpecimenTypeMismatch = "Test ABORH requires specimen type EDTA but specimen is 'SERUM'." };
        var panel = Render<TestResultEntryPanel>(p => p.Add(x => x.WorkItem, mismatch));
        panel.WaitForAssertion(() => Assert.Contains("Anti-D", panel.Markup));

        Assert.Contains("requires specimen type EDTA", panel.Find("[data-specimen-type-override]").TextContent);
        Assert.NotNull(panel.Find("[data-specimen-type-reason]"));
        Assert.Contains("Authorized by", panel.Find("[data-specimen-type-authorized-by]").TextContent);

        var accepted = Render<TestResultEntryPanel>(p => p.Add(x => x.WorkItem, WorkItem()));
        Assert.Empty(accepted.FindAll("[data-specimen-type-override]"));
    }
}
