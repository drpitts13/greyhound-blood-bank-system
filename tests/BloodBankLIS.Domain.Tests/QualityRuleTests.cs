using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using Xunit;

namespace BloodBankLIS.Domain.Tests;

public class QualityRuleTests
{
    private static readonly DateOnly Today = new(2026, 6, 15);

    [Theory]
    [InlineData(-1, DueState.Overdue)]
    [InlineData(0, DueState.DueSoon)]
    [InlineData(30, DueState.DueSoon)]
    [InlineData(31, DueState.Current)]
    public void Due_CountsTheDueDayAsStillOnTime(int days, DueState expected)
    {
        Assert.Equal(expected, DueRule.State(Today.AddDays(days), Today, 30));
        Assert.Equal(DueState.Current, DueRule.State(null, Today, 30));
    }

    [Fact]
    public void Deviation_CannotCloseWithOpenTasks_AndLateOnesShow()
    {
        var open = new DeviationTask { DueOn = Today.AddDays(-1) };
        var done = new DeviationTask { DueOn = Today.AddDays(-9), CompletedUtc = DateTime.UtcNow };
        var cancelled = new DeviationTask { DueOn = Today.AddDays(-9), CancelledUtc = DateTime.UtcNow };
        Assert.NotNull(DeviationCapaRule.CloseProblem([open, done]));
        Assert.Null(DeviationCapaRule.CloseProblem([done, cancelled]));

        var deviation = new Deviation { Status = DeviationStatus.CorrectiveAction };
        Assert.Contains("2026-06-14", DeviationCapaRule.Overdue(deviation, [open], Today));
        Assert.Null(DeviationCapaRule.Overdue(deviation, [done, cancelled], Today));

        deviation.Status = DeviationStatus.Closed;
        Assert.Null(DeviationCapaRule.Overdue(deviation, [open], Today));
        deviation.EffectivenessDueOn = Today.AddDays(-2);
        Assert.NotNull(DeviationCapaRule.Overdue(deviation, [], Today));
        deviation.Effectiveness = EffectivenessResult.Effective;
        Assert.Null(DeviationCapaRule.Overdue(deviation, [], Today));
    }

    [Fact]
    public void Competency_NewestAssessmentDecides()
    {
        var pass = new CompetencyRecord { Id = 1, AssessedOn = Today.AddMonths(-3), ExpiresOn = Today.AddMonths(9), Passed = true };
        var fail = new CompetencyRecord { Id = 2, AssessedOn = Today.AddDays(-1), Passed = false };
        Assert.Equal(DueState.Current, CompetencyRule.Evaluate([pass], Today, 30).State);
        Assert.Equal(DueState.Missing, CompetencyRule.Evaluate([pass, fail], Today, 30).State);
        fail.VoidedUtc = DateTime.UtcNow;
        Assert.Equal(DueState.Current, CompetencyRule.Evaluate([pass, fail], Today, 30).State);
        Assert.Equal(DueState.Missing, CompetencyRule.Evaluate([], Today, 30).State);
        Assert.Null(CompetencyRule.Expires(Today, 0));
        Assert.Equal(new DateOnly(2027, 2, 28), CompetencyRule.Expires(new DateOnly(2026, 8, 31), 6));
    }

    [Theory]
    [InlineData("0", 0.0)]
    [InlineData("Neg", 0.0)]
    [InlineData("w+", 0.5)]
    [InlineData("3+", 3.0)]
    [InlineData(" 4 + ", 4.0)]
    [InlineData("5+", null)]
    [InlineData("As expected", null)]
    [InlineData("", null)]
    public void QcGrade_ReadsUsualReactionsOnly(string text, double? expected) => Assert.Equal((decimal?)expected, QcGradeRule.Parse(text));

    [Fact]
    public void Schedule_NextRun()
    {
        var now = new DateTime(2026, 6, 15, 6, 0, 0, DateTimeKind.Utc); // A Monday.
        Assert.Equal(new DateTime(2026, 6, 15, 7, 0, 0), ReportScheduleRule.Next(ReportFrequency.Daily, 0, 7, now));
        Assert.Equal(new DateTime(2026, 6, 16, 6, 0, 0), ReportScheduleRule.Next(ReportFrequency.Daily, 0, 6, now));
        Assert.Equal(new DateTime(2026, 6, 22, 5, 0, 0), ReportScheduleRule.Next(ReportFrequency.Weekly, 1, 5, now));
        Assert.Equal(new DateTime(2026, 7, 1, 5, 0, 0), ReportScheduleRule.Next(ReportFrequency.Monthly, 1, 5, now));
        Assert.NotNull(ReportScheduleRule.Problem(ReportFrequency.Monthly, 31, 5, 10, 30));
        Assert.Null(ReportScheduleRule.Problem(ReportFrequency.Daily, 0, 5, 10, 30));
    }

    [Theory]
    [InlineData(1, null, 30)]
    [InlineData(2, null, 60)]
    [InlineData(3, 10, 40)]
    [InlineData(50, 10, 3600)]
    public void InterfaceRetry_DoublesUpToAnHour(int tries, int? first, int seconds) =>
        Assert.Equal(TimeSpan.FromSeconds(seconds), InterfaceRetryRule.Delay(tries, first));

    [Fact]
    public void Indicator_TargetsReadInTheRightDirection()
    {
        Assert.True(QualityIndicatorRule.MeetsTarget(QualityIndicator.WastagePercent, 2, 3));
        Assert.False(QualityIndicatorRule.MeetsTarget(QualityIndicator.TurnaroundOnTimePercent, 85, 90));
        Assert.Null(QualityIndicatorRule.MeetsTarget(QualityIndicator.WastagePercent, null, 3));
        Assert.Null(QualityIndicatorRule.Percent(0, 0));
    }

    [Fact]
    public void AuditLoss_NoticesRowsMissingFromTheEnd()
    {
        var last = new AuditChainCheck { RowsChecked = 10, TipHash = "x", Passed = true };
        Assert.Null(AuditTrailLossRule.Problem(null, 0, false));
        Assert.Null(AuditTrailLossRule.Problem(last, 12, lastTipStillThere: true));
        Assert.NotNull(AuditTrailLossRule.Problem(last, 12, lastTipStillThere: false));
        Assert.NotNull(AuditTrailLossRule.Problem(last, 9, lastTipStillThere: true));
    }
}
