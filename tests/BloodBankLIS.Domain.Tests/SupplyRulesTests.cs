using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using Xunit;

namespace BloodBankLIS.Domain.Tests;

public sealed class SupplyRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("SHELF-12", 12L)]
    [InlineData(" shelf-7\r", 7L)]
    [InlineData("SHELF-", null)]
    [InlineData("SHELF--1", null)]
    [InlineData("W123425000010", null)]
    public void ShelfBarcode_ReadsOnlyShelfLabels(string text, long? expected) => Assert.Equal(expected, ShelfRule.ReadBarcode(text));

    [Fact]
    public void Shelf_IsClearedWhenAUnitMovesOrLeaves()
    {
        var unit = new BloodUnit { CurrentLocationId = 1, StorageShelfId = 5, Status = UnitStatus.Available };
        unit.CurrentLocationId = 1;
        Assert.Equal(5, unit.StorageShelfId);
        unit.CurrentLocationId = 2;
        Assert.Null(unit.StorageShelfId);
        unit.StorageShelfId = 6;
        unit.Status = UnitStatus.Assigned;
        Assert.Equal(6, unit.StorageShelfId);
        unit.Status = UnitStatus.Issued;
        Assert.Null(unit.StorageShelfId);
    }

    [Fact]
    public void Offer_IsOnlyForAFreeUnitInDate()
    {
        var unit = new BloodUnit { UnitNumber = "U1", Status = UnitStatus.Available, ExpiresUtc = Now.AddDays(1) };
        Assert.Null(UnitOfferRule.OfferProblem(unit, Now));
        Assert.NotNull(UnitOfferRule.OfferProblem(unit, Now.AddDays(1)));
        unit.ReservedPatientId = 3;
        Assert.NotNull(UnitOfferRule.OfferProblem(unit, Now));
        (unit.ReservedPatientId, unit.Status) = (null, UnitStatus.Assigned);
        Assert.NotNull(UnitOfferRule.OfferProblem(unit, Now));
    }

    [Fact]
    public void StandingOrder_IsDueOnceOnEachChosenDay()
    {
        var monday = new DateOnly(2026, 12, 28);
        var order = new StandingOrder { Weekdays = (1 << 1) | (1 << 4), IsActive = true };
        Assert.True(WeekdayRule.IsDue(order, monday));
        Assert.False(WeekdayRule.IsDue(order, monday.AddDays(1)));
        order.LastDraftedOn = monday;
        Assert.False(WeekdayRule.IsDue(order, monday));
        Assert.True(WeekdayRule.IsDue(order, monday.AddDays(3)));
        Assert.Equal("Mon, Thu", WeekdayRule.Text(order.Weekdays));
    }

    [Fact]
    public void Cost_TakesTheSupplierFirst_ThenTheLatestInForce()
    {
        var day = new DateOnly(2026, 6, 1);
        ProductCost[] costs =
        [
            new() { Id = 1, ProductTypeId = 1, UnitCost = 200, EffectiveFrom = day },
            new() { Id = 2, ProductTypeId = 1, UnitCost = 210, EffectiveFrom = day.AddDays(30) },
            new() { Id = 3, ProductTypeId = 1, BloodSupplierId = 9, UnitCost = 190, EffectiveFrom = day },
            new() { Id = 4, ProductTypeId = 1, UnitCost = 999, EffectiveFrom = day, VoidedUtc = Now }
        ];
        Assert.Null(ProductCostRule.For(costs, 1, null, day.AddDays(-1)));
        Assert.Equal(200, ProductCostRule.For(costs, 1, 8, day));
        Assert.Equal(210, ProductCostRule.For(costs, 1, null, day.AddDays(40)));
        Assert.Equal(190, ProductCostRule.For(costs, 1, 9, day.AddDays(40)));
        Assert.Null(ProductCostRule.For(costs, 2, 9, day));
    }

    [Fact]
    public void Supply_HeldOrExpiredLotsDoNotCount_AndCannotBeUsed()
    {
        var today = new DateOnly(2026, 12, 28);
        var lot = new SupplyLot { QuantityOnHand = 5, ExpiresOn = today };
        Assert.Null(SupplyRule.TakeProblem(lot, SupplyMoveKind.Used, 5, today));
        Assert.NotNull(SupplyRule.TakeProblem(lot, SupplyMoveKind.Used, 6, today));
        Assert.Contains("expired", SupplyRule.TakeProblem(lot, SupplyMoveKind.Used, 1, today.AddDays(1)));
        Assert.Null(SupplyRule.TakeProblem(lot, SupplyMoveKind.Discarded, 1, today.AddDays(1)));
        lot.HoldReason = "Recall";
        Assert.False(SupplyRule.IsUsable(lot, today));
        Assert.Contains("Recall", SupplyRule.TakeProblem(lot, SupplyMoveKind.Used, 1, today));
        Assert.True(SupplyRule.IsLow(new SupplyItem { ReorderPoint = 4 }, 4));
        Assert.False(SupplyRule.IsLow(new SupplyItem { ReorderPoint = 0 }, 0));
    }

    [Theory]
    [InlineData("03/04/2026 10:00", false, "2026-03-04T10:00")]
    [InlineData("03/04/2026 10:00", true, "2026-04-03T10:00")]
    [InlineData("2026-03-04 10:00:00", false, "2026-03-04T10:00")]
    [InlineData("2026-03-04T10:00:00-06:00", false, "2026-03-04T16:00")]
    [InlineData("2026-03-04T10:00:00Z", true, "2026-03-04T10:00")]
    [InlineData("soon", false, null)]
    public void MonitorTime_FollowsTheChosenDayOrderAndOffset(string text, bool dayFirst, string? expected) =>
        Assert.Equal(expected, MonitorFileRule.ReadTimeUtc(text, dayFirst, isUtc: true)?.ToString("yyyy-MM-ddTHH:mm"));

    [Fact]
    public void MonitorValue_ReadsTheNumberAndTurnsFahrenheitIntoCelsius()
    {
        Assert.Equal(4.1m, MonitorFileRule.ReadValue("4.1 °C"));
        Assert.Equal(-30m, MonitorFileRule.ReadValue("-30"));
        Assert.Null(MonitorFileRule.ReadValue("probe fault"));
        Assert.Equal(4m, MonitorFileRule.ToCelsius(39.2m, true));
        Assert.Equal(-40m, MonitorFileRule.ToCelsius(-40m, true));
    }

    [Fact]
    public void Run_NeedsALoadAnOperatorAndSensibleTimes()
    {
        var run = new ModificationRun { Type = ModificationType.Irradiate, LoadNumber = "L1", OperatorName = "Tech", StartedUtc = Now.AddMinutes(-10), EndedUtc = Now, Passed = true };
        Assert.Null(ModificationRunRule.Problem(run, 3, Now));
        Assert.NotNull(ModificationRunRule.Problem(run, 0, Now));
        run.Passed = false;
        Assert.Contains("wrong", ModificationRunRule.Problem(run, 3, Now));
        (run.Passed, run.EndedUtc) = (true, Now.AddHours(1));
        Assert.Contains("future", ModificationRunRule.Problem(run, 3, Now));
        (run.EndedUtc, run.Type) = (Now, ModificationType.Pool);
        Assert.NotNull(ModificationRunRule.Problem(run, 3, Now));
    }
}
