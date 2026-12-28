using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using Xunit;

namespace BloodBankLIS.Domain.Tests;

public sealed class QualitySystemRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    private static ProcedureVersion Version(long id, int? startsIn, bool withdrawn = false) => new()
    {
        Id = id, EffectiveOn = startsIn is int d ? Today.AddDays(d) : null, ApprovedUtc = startsIn is null ? null : DateTime.UnixEpoch.AddDays(id), WithdrawnUtc = withdrawn ? DateTime.UnixEpoch : null
    };

    [Fact]
    public void Procedure_HasOneVersionInForce()
    {
        ProcedureVersion[] all = [Version(1, -90), Version(2, 0), Version(3, 5), Version(4, null)];
        Assert.Equal(
            [ProcedureVersionState.Replaced, ProcedureVersionState.InForce, ProcedureVersionState.Scheduled, ProcedureVersionState.Draft],
            all.Select(v => ProcedureRule.State(v, all, Today)));
        Assert.Equal(3, ProcedureRule.ToRead(all, Today)!.Id);
        Assert.Equal(3, ProcedureRule.InForce(all, Today.AddDays(5))!.Id);
    }

    [Fact]
    public void Procedure_WithdrawingTheVersionInForce_DoesNotBringAnOldOneBack()
    {
        ProcedureVersion[] all = [Version(1, -90), Version(2, -1, withdrawn: true)];
        Assert.Null(ProcedureRule.InForce(all, Today));
        Assert.Equal(ProcedureVersionState.Replaced, ProcedureRule.State(all[0], all, Today));
        ProcedureVersion[] planned = [Version(1, -90), Version(2, 3, withdrawn: true)];
        Assert.Equal(1, ProcedureRule.InForce(planned, Today)!.Id);
    }

    [Fact]
    public void Procedure_ReviewCountsFromTheLastReview()
    {
        var v = Version(1, -10);
        Assert.Equal(v.EffectiveOn!.Value.AddMonths(24), ProcedureRule.ReviewDue(v, 24));
        v.ReviewedOn = Today;
        Assert.Equal(Today.AddMonths(24), ProcedureRule.ReviewDue(v, 24));
        Assert.Null(ProcedureRule.ReviewDue(v, 0));
        Assert.Null(ProcedureRule.ReviewDue(null, 24));
    }

    [Fact]
    public void Proficiency_IsSubmittedOnlyWithEveryResult()
    {
        var survey = new ProficiencySurvey();
        Assert.NotNull(ProficiencyRule.SubmitProblem(survey, []));
        var result = new ProficiencyResult { Result = "O POS" };
        Assert.NotNull(ProficiencyRule.SubmitProblem(survey, [result]));
        result.TestedOn = Today;
        Assert.Null(ProficiencyRule.SubmitProblem(survey, [result]));
    }

    [Fact]
    public void Inspection_FinishesWhenAnswered_AndFindingsAreDescribed()
    {
        InspectionAnswer[] answers = [new() { Result = InspectionResult.Meets }, new()];
        Assert.Contains("1 question", InspectionRule.FinishProblem(answers));
        answers[1].Result = InspectionResult.Finding;
        Assert.NotNull(InspectionRule.FinishProblem(answers));
        answers[1].Note = "Log not signed";
        Assert.Null(InspectionRule.FinishProblem(answers));
        Assert.Equal(["A", "B"], InspectionRule.Questions(" A \r\n\r\nB\nA"));
    }

    [Theory]
    [InlineData("7, 15, 23", 7, 0)]
    [InlineData("7, 15, 23", 22, 1)]
    [InlineData("7, 15, 23", 23, 2)]
    [InlineData("7, 15, 23", 3, 2)]
    [InlineData("23,7,15", 3, 2)]
    [InlineData("seven", 3, 0)]
    public void Shift_TakesTheHoursBeforeTheFirstStartFromTheNightBefore(string text, int hour, int shift) => Assert.Equal(shift, ShiftRule.Index(ShiftRule.Starts(text), hour));

    [Fact]
    public void Shift_NamesShowBothEnds()
    {
        Assert.Equal("23:00 to 07:00", ShiftRule.Name(ShiftRule.Starts("7,15,23"), 2));
        Assert.Equal("All day", ShiftRule.Name(ShiftRule.Starts(""), 0));
    }
}
