using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using Xunit;

namespace BloodBankLIS.Domain.Tests;

public class OperationsRuleTests
{
    [Theory]
    [InlineData(36.8, 80, 120, 70, 16, 98, true)]
    [InlineData(39.9, 180, 60, 30, 40, 70, true)] // Very abnormal, and still a real reading to keep.
    [InlineData(98.6, null, null, null, null, null, false)] // Typed in Fahrenheit.
    [InlineData(null, null, 120, null, null, null, false)]
    [InlineData(null, null, 70, 120, null, null, false)]
    [InlineData(null, null, null, null, null, 101, false)]
    [InlineData(null, null, null, null, null, null, false)]
    public void Vitals_RefuseOnlyTypingMistakes(double? temp, int? pulse, int? sys, int? dia, int? resp, int? oxygen, bool ok) =>
        Assert.Equal(ok, VitalSignsRule.Problem((decimal?)temp, pulse, sys, dia, resp, oxygen) is null);

    [Fact]
    public void Cooler_CannotLeaveWhenOutRetiredOrPastValidation()
    {
        var today = new DateOnly(2026, 6, 1);
        var cooler = new TransportCooler { Code = "C1", HoldHours = 1.5m, ValidatedThrough = today };
        Assert.Null(CoolerRule.SendProblem(cooler, isOut: false, today));
        Assert.NotNull(CoolerRule.SendProblem(cooler, isOut: true, today));
        Assert.Contains("2026-06-01", CoolerRule.SendProblem(cooler, isOut: false, today.AddDays(1)));
        cooler.IsActive = false;
        Assert.NotNull(CoolerRule.SendProblem(cooler, isOut: false, today));
        Assert.Equal(new DateTime(2026, 6, 1, 9, 30, 0), CoolerRule.Due(new DateTime(2026, 6, 1, 8, 0, 0), 1.5m));
    }

    [Theory]
    [InlineData(UnitStatus.Available, 1L, CountOutcome.Found)]
    [InlineData(UnitStatus.Quarantine, 1L, CountOutcome.Found)]
    [InlineData(UnitStatus.Available, 2L, CountOutcome.WrongLocation)]
    [InlineData(UnitStatus.Issued, 1L, CountOutcome.NotInStock)]
    [InlineData(UnitStatus.Transfused, 1L, CountOutcome.NotInStock)]
    [InlineData(UnitStatus.Missing, 1L, CountOutcome.NotInStock)]
    public void Count_ComparesTheScanWithTheRecord(UnitStatus status, long location, CountOutcome expected) =>
        Assert.Equal(expected, InventoryCountRule.ForScan(new(5, status, location), 1));

    [Fact]
    public void Count_FlagsAScanWithNoUnit() => Assert.Equal(CountOutcome.NotRecognized, InventoryCountRule.ForScan(null, 1));

    [Theory]
    [InlineData(28, 28, 3, 3)]
    [InlineData(29, 28, 3, 4)]
    [InlineData(1, 28, 3, 1)]
    [InlineData(0, 28, 3, 0)]
    public void ParForecast_RoundsUp(int used, int days, int cover, int expected) => Assert.Equal(expected, ParForecastRule.Suggest(used, days, cover));

    [Fact]
    public void DonationList_ReadsTheFirstColumnAndReportsTheRest()
    {
        var (numbers, unreadable) = DonationListRule.Parse("Donation number,Product\r\nW0000 26 123456,Red cells\n=W00002612345700\n\"W000026123456\",again\nW00\n\n");
        Assert.Equal(["W000026123456", "W000026123457"], numbers);
        Assert.Equal(["Donation number", "W00"], unreadable);
    }

    [Fact]
    public void Derivative_BlocksExpiredHeldAndShortLots()
    {
        var today = new DateOnly(2026, 6, 1);
        var lot = new DerivativeLot { LotNumber = "L1", ExpiresOn = today, QuantityOnHand = 3 };
        Assert.Null(DerivativeRule.TakeProblem(lot, 3, today));
        Assert.Contains("only 3", DerivativeRule.TakeProblem(lot, 4, today));
        Assert.NotNull(DerivativeRule.TakeProblem(lot, 0, today));
        Assert.Contains("expired", DerivativeRule.TakeProblem(lot, 1, today.AddDays(1)));
        lot.HoldReason = "Recall notice";
        Assert.Contains("Recall notice", DerivativeRule.TakeProblem(lot, 1, today));
    }

    [Fact]
    public void Suggestions_PutCautionsLastThenOwnTypeThenEarliestExpiry()
    {
        var day = new DateTime(2026, 6, 1);
        var order = UnitSuggestionRule.Order(
        [
            new(1, SameType: true, Warnings: 1, Untyped: 0, day),
            new(2, SameType: false, Warnings: 0, Untyped: 0, day),
            new(3, SameType: true, Warnings: 0, Untyped: 0, day.AddDays(9)),
            new(4, SameType: true, Warnings: 0, Untyped: 0, day.AddDays(3)),
            new(5, SameType: true, Warnings: 0, Untyped: 1, day)
        ]).Select(u => u.UnitId);
        Assert.Equal([4L, 3L, 2L, 5L, 1L], order);
    }
}
