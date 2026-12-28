using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;
using Xunit;

namespace BloodBankLIS.Domain.Tests;

public class BenchRuleTests
{
    private static readonly DateTime Noon = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Turnaround_StartsWhenBothTheSpecimenAndTheOrderAreHere()
    {
        Assert.Null(TurnaroundRule.ClockStart(null, Noon));
        Assert.Equal(Noon, TurnaroundRule.ClockStart(Noon.AddDays(-1), Noon));
        Assert.Equal(Noon, TurnaroundRule.ClockStart(Noon, Noon.AddHours(-3)));
    }

    [Theory]
    [InlineData(OrderPriority.Stat, 60)]
    [InlineData(OrderPriority.Urgent, 60)]
    [InlineData(OrderPriority.EmergencyRelease, 60)]
    [InlineData(OrderPriority.MassiveTransfusionProtocol, 60)]
    [InlineData(OrderPriority.Routine, 240)]
    [InlineData(OrderPriority.PreOp, 240)]
    public void Turnaround_UsesTheTargetForThePriority(OrderPriority priority, int minutes) =>
        Assert.Equal(Noon.AddMinutes(minutes), TurnaroundRule.Due(Noon, priority, TurnaroundRule.DefaultStatMinutes, TurnaroundRule.DefaultRoutineMinutes));

    [Fact]
    public void Turnaround_ZeroTurnsTheTargetOff() => Assert.Null(TurnaroundRule.Due(Noon, OrderPriority.Stat, 0, 240));

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(64, true)]
    [InlineData(65536, true)]
    [InlineData(3, false)]
    [InlineData(-2, false)]
    [InlineData(131072, false)]
    public void Titer_IsADoublingDilution(int titer, bool valid) => Assert.Equal(valid, AntibodyTiterRule.IsValid(titer));

    [Theory]
    [InlineData(null, 8, "First titer")]
    [InlineData(8, 8, "Same as 1:8")]
    [InlineData(8, 32, "Up 2 dilutions from 1:8")]
    [InlineData(32, 16, "Down 1 dilution from 1:32")]
    [InlineData(0, 1, "Up 1 dilution from No reaction")]
    public void Titer_ReportsTheChangeInDilutions(int? before, int now, string text) => Assert.Equal(text, AntibodyTiterRule.Change(before, now));

    [Theory]
    [InlineData("Positive", "SCI=2+", "Positive", true)]
    [InlineData("positive", "Positive", null, true)]
    [InlineData("Positive", "Weak Positive", null, false)]
    [InlineData("Incompatible", "IS=1+", "Unit: W1; Incompatible", true)]
    [InlineData("", "Positive", null, false)]
    public void Critical_MatchesTheWholeResultText(string listed, string value, string? interpretation, bool matches) =>
        Assert.Equal(matches, CriticalResultRule.TextMatches(listed, value, interpretation));

    [Fact]
    public void Critical_ACallNeedsAPersonAndAReadBack()
    {
        Assert.NotNull(CriticalResultRule.NoticeProblem(CriticalNoticeOutcome.Notified, " ", true, null));
        Assert.NotNull(CriticalResultRule.NoticeProblem(CriticalNoticeOutcome.Notified, "Dr. Lee", false, null));
        Assert.Null(CriticalResultRule.NoticeProblem(CriticalNoticeOutcome.Notified, "Dr. Lee", true, null));
        Assert.NotNull(CriticalResultRule.NoticeProblem(CriticalNoticeOutcome.NotRequired, null, false, ""));
        Assert.False(CriticalResultRule.Closes(CriticalNoticeOutcome.AttemptFailed));
    }

    private static SurgicalReadinessRule.SpecimenFacts Specimen(double expiresInHours, bool screen, SpecimenStatus status = SpecimenStatus.Accepted) =>
        new(1, "S1", status, Noon.AddHours(expiresInHours), screen);

    [Fact]
    public void Surgery_IsReadyOnlyWithSpecimenScreenAndUnits()
    {
        Assert.True(SurgicalReadinessRule.Evaluate(Noon, [Specimen(1, true)], 2, 2).IsReady);
        Assert.False(SurgicalReadinessRule.Evaluate(Noon, [Specimen(-1, true)], 2, 2).IsReady);
        Assert.False(SurgicalReadinessRule.Evaluate(Noon, [Specimen(1, true, SpecimenStatus.Rejected)], 2, 2).IsReady);
        Assert.Equal("Antibody screen not verified on S1", Assert.Single(SurgicalReadinessRule.Evaluate(Noon, [Specimen(1, false)], 2, 2).Missing));
        Assert.Equal("1 of 2 units allocated", Assert.Single(SurgicalReadinessRule.Evaluate(Noon, [Specimen(1, true)], 1, 2).Missing));
    }

    [Fact]
    public void Retention_CountsFromTheLaterOfExpiryAndLastIssue()
    {
        Assert.Equal(Noon.AddDays(10), SpecimenRetentionRule.DiscardFrom(Noon, Noon.AddDays(3), null, 7));
        Assert.Equal(Noon.AddDays(12), SpecimenRetentionRule.DiscardFrom(Noon, Noon.AddDays(3), Noon.AddDays(5), 7));
        Assert.Equal(Noon.AddDays(7), SpecimenRetentionRule.DiscardFrom(Noon, null, Noon.AddDays(-5), 7));
    }

    [Theory]
    [InlineData(ResultValueType.Coded, true)]
    [InlineData(ResultValueType.Subtest, true)]
    [InlineData(ResultValueType.AboRh, false)]
    [InlineData(ResultValueType.Crossmatch, false)]
    [InlineData(ResultValueType.BloodAttribute, false)]
    public void Batch_TakesOnlySimpleTests(ResultValueType type, bool allowed) =>
        Assert.Equal(allowed, BatchResultRule.NotInBatchReason(type, false, null) is null);

    [Fact]
    public void Critical_AResultRuleNeedsATestAndText()
    {
        Assert.NotNull(CriticalResultRule.DefinitionProblem(new CriticalResultDefinition { Name = "X", TestCode = "DAT" }));
        Assert.Null(CriticalResultRule.DefinitionProblem(new CriticalResultDefinition { Name = "X", Kind = CriticalRuleKind.IncompatibleCrossmatch }));
    }

    [Fact]
    public void PanelValue_ReadsAsReactionsAndNotAsStoredText()
    {
        var stored = PanelResultValue.Format(new Dictionary<string, string> { ["Cell1|IS"] = "0", ["Cell1|AHG"] = "2+", ["Cell2|IS"] = "0" });
        Assert.Equal("Cell1: IS 0, AHG 2+ · Cell2: IS 0", PanelResultValue.ForReading("ABSC", stored));
        Assert.Equal("Negative", PanelResultValue.ForReading("DAT", "Negative"));
        Assert.Equal("—", PanelResultValue.ForReading("DAT", null));
    }
}
