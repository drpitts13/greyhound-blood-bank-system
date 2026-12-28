using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using Xunit;

namespace BloodBankLIS.Domain.Tests;

public sealed class DeskRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Hold_EndsAtItsOwnTime_OrAfterTheUsualHours()
    {
        var hold = new Allocation { AllocatedUtc = Now };
        Assert.Equal(Now.AddHours(72), HoldRule.EndsUtc(hold, 72));
        Assert.Null(HoldRule.EndsUtc(hold, 0));
        hold.ExpiresUtc = Now.AddHours(5);
        Assert.Equal(Now.AddHours(5), HoldRule.EndsUtc(hold, 0));
    }

    [Theory]
    [InlineData(null, HoldState.Current)]
    [InlineData(0, HoldState.Ended)]
    [InlineData(12, HoldState.EndsSoon)]
    [InlineData(13, HoldState.Current)]
    public void Hold_StateFollowsTheNoticeHours(int? endsInHours, HoldState expected) =>
        Assert.Equal(expected, HoldRule.State(endsInHours is { } h ? Now.AddHours(h) : null, Now, 12));

    [Fact]
    public void DowntimeForm_NeedsWhatEachKindOfWorkNeeds()
    {
        var outage = new DowntimeOutage { StartedUtc = Now.AddHours(-5), EndedUtc = Now.AddHours(-1) };
        DowntimeEntry Entry(DowntimeEntryKind kind) => new() { Kind = kind, FormNumber = "1", UnitNumber = "U1", PerformedBy = "RN", OccurredUtc = Now.AddHours(-2), Mrn = "M", DateOfBirth = "1980-01-01", ReturnReason = "Not used" };
        foreach (var kind in Enum.GetValues<DowntimeEntryKind>()) Assert.Null(DowntimeEntryRule.Problem(Entry(kind), outage, Now));

        var e = Entry(DowntimeEntryKind.Issue);
        e.Mrn = " ";
        Assert.NotNull(DowntimeEntryRule.Problem(e, outage, Now));
        e = Entry(DowntimeEntryKind.Return);
        (e.Mrn, e.ReturnReason) = (null, null);
        Assert.Contains("came back", DowntimeEntryRule.Problem(e, outage, Now));
        e = Entry(DowntimeEntryKind.Issue);
        e.OccurredUtc = Now.AddMinutes(-30);
        Assert.Contains("outside this outage", DowntimeEntryRule.Problem(e, outage, Now));
        e = Entry(DowntimeEntryKind.Transfusion);
        e.StopUtc = e.OccurredUtc.AddMinutes(-1);
        Assert.Contains("stop time", DowntimeEntryRule.Problem(e, outage, Now));
        e = Entry(DowntimeEntryKind.Transfusion);
        e.Disposition = TransfusionDisposition.Returned;
        Assert.NotNull(DowntimeEntryRule.Problem(e, outage, Now));
    }

    [Fact]
    public void Preparation_IsLateWhenItCannotBeReadyInTime()
    {
        var task = new PreparationTask { NeededByUtc = Now.AddMinutes(30) };
        Assert.False(PreparationRule.IsLate(task, Now));
        (task.StartedUtc, task.Minutes) = (Now, 30);
        Assert.False(PreparationRule.IsLate(task, Now));
        task.Minutes = 31;
        Assert.True(PreparationRule.IsLate(task, Now));
        Assert.True(PreparationRule.IsLate(new PreparationTask { NeededByUtc = Now }, Now.AddMinutes(1)));
    }

    [Fact]
    public void OverrideReview_IsNeverByTheOneWhoEnteredOrAuthorizedIt()
    {
        var row = new Override { AuthorizedBy = "Dr.A", CreatedBy = "tech" };
        Assert.NotNull(OverrideSignOffRule.Problem(row, OverrideSignOffOutcome.Accepted, null, "dr.a"));
        Assert.NotNull(OverrideSignOffRule.Problem(row, OverrideSignOffOutcome.Accepted, null, "TECH"));
        Assert.Null(OverrideSignOffRule.Problem(row, OverrideSignOffOutcome.Accepted, null, "lead"));
        Assert.NotNull(OverrideSignOffRule.Problem(row, OverrideSignOffOutcome.NeedsFollowUp, " ", "lead"));
    }
}
