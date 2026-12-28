using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.Modifications;
using BloodBankLIS.Application.Supply;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Persistence;
using BloodBankLIS.Printing.Rendering;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BloodBankLIS.Integration.Tests;

/// <summary>Shelves, short-dated offers, purchasing, supplies, monitoring files, and the run log.</summary>
public sealed class SupplyTests : IDisposable
{
    private readonly SqliteContextFactory _factory = new();
    private readonly BloodBankDbContext _db;
    private readonly ProductType _rbc = new() { ProductCode = "RBC", Name = "Red cells", ComponentClass = ComponentClass.RedBloodCells };
    private readonly ProductType _irradiated = new() { ProductCode = "RBC-I", Name = "Red cells, irradiated", ComponentClass = ComponentClass.RedBloodCells };
    private readonly BloodSupplier _supplier = new() { Code = "SUP", Name = "Regional supplier", Registration = "R1" };
    private readonly InventoryLocation _fridge = new() { Code = "REF1", Name = "Refrigerator 1", LocationType = LocationType.Refrigerator, StorageTempMinC = 1, StorageTempMaxC = 6, AllowsRbc = true };
    private readonly InventoryLocation _other = new() { Code = "REF2", Name = "Refrigerator 2", LocationType = LocationType.Refrigerator, StorageTempMinC = 1, StorageTempMaxC = 6, AllowsRbc = true };
    private readonly InventoryLocation _outside = new() { Code = "EXT", Name = "County hospital", LocationType = LocationType.External, StorageTempMinC = 1, StorageTempMaxC = 6, AllowsRbc = true };

    public SupplyTests()
    {
        _db = _factory.Create();
        _db.AddRange(_rbc, _irradiated, _supplier, _fridge, _other, _outside);
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
        _factory.Dispose();
    }

    private DateTime Now => _factory.Clock.UtcNow;

    private EfRepository<T> Repo<T>() where T : Domain.Common.BaseEntity => new(_db);

    private AuditWriter Audit => new(_db, _factory.Clock, _factory.CurrentUser);

    private FacilityPolicyService Policy => new(Repo<SystemSetting>());

    private InventoryService Inventory => new(new InventoryRepository(_db), Repo<UnitBloodAttribute>(), Repo<BloodAttributeDefinition>(), new Application.Isbt128.IsbtLookupCatalog(Repo<IsbtAboRhdCode>(), Repo<IsbtProductCode>()), _db, _factory.Clock, _factory.CurrentUser, Audit,
        Repo<Domain.Entities.Identity.User>(), Policy, Repo<Patient>(), locations: Repo<InventoryLocation>(), productTypes: Repo<ProductType>());

    private ShelfService Shelves => new(Repo<StorageShelf>(), Repo<InventoryLocation>(), Repo<BloodUnit>(), Inventory, new ShelfLabelRenderer(), _db);

    private UnitOfferService Offers => new(Repo<UnitOffer>(), Repo<BloodUnit>(), Repo<ProductType>(), Repo<InventoryLocation>(), Inventory, _db, _factory.Clock, _factory.CurrentUser);

    private DeliveryDiscrepancyService Discrepancies => new(Repo<DeliveryDiscrepancy>(), Repo<BloodDelivery>(), Repo<BloodDeliveryLine>(), Repo<BloodSupplier>(), Repo<BloodUnit>(), _db, _factory.Clock, _factory.CurrentUser);

    private StandingOrderService Standing => new(Repo<StandingOrder>(), Repo<StandingOrderLine>(), Repo<BloodSupplier>(), Repo<ProductType>(), Repo<SupplierOrder>(),
        new SupplierOrderService(Repo<SupplierOrder>(), Repo<SupplierOrderLine>(), Repo<BloodSupplier>(), Repo<BloodDelivery>(), Repo<ProductType>(), new StockParService(Repo<StockParLevel>(), Repo<ProductType>(), new InventoryRepository(_db), _db), _db, _factory.Clock, _factory.CurrentUser, Audit),
        _db, _factory.Clock);

    private ProductCostService Costs => new(Repo<ProductCost>(), Repo<ProductType>(), Repo<BloodSupplier>(), Repo<BloodUnit>(), Repo<BloodDelivery>(), new InventoryRepository(_db), _db, _factory.Clock, _factory.CurrentUser);

    private SupplyService Supplies => new(Repo<SupplyItem>(), Repo<SupplyLot>(), Repo<SupplyMove>(), _db, _factory.Clock, _factory.CurrentUser);

    private TemperatureImportService Files => new(Repo<TemperatureImport>(), Repo<MonitorDevice>(), Repo<InventoryLocation>(),
        new StorageTemperatureService(Repo<StorageTemperatureReading>(), Repo<InventoryLocation>(), Repo<BloodUnit>(), Repo<Deviation>(), _db, _factory.Clock, _factory.CurrentUser, Audit, new AlertService(Repo<Alert>(), _db, _factory.Clock, _factory.CurrentUser, Audit)), _db, _factory.Clock, _factory.CurrentUser);

    private BloodProductModificationService Modify => new(new InventoryRepository(_db), Repo<ModificationRule>(), Repo<ProductType>(), Repo<ExpirationModificationCode>(), Repo<UnitModification>(), Repo<UnitModificationUnit>(), _db, _factory.Clock, _factory.CurrentUser, Audit,
        locations: Repo<InventoryLocation>());

    private ModificationRunService Runs => new(Repo<ModificationRun>(), Repo<ModificationRunUnit>(), Repo<EquipmentItem>(), Repo<BloodUnit>(), Modify, _db, _factory.Clock, _factory.CurrentUser);

    private async Task<BloodUnit> UnitAsync(string number, int days = 20, UnitStatus status = UnitStatus.Available, Action<BloodUnit>? more = null)
    {
        var unit = new BloodUnit { UnitNumber = number, ProductTypeId = _rbc.Id, Abo = AboGroup.O, RhD = RhType.Positive, ExpiresUtc = Now.AddDays(days), Status = status, CurrentLocationId = _fridge.Id };
        more?.Invoke(unit);
        _db.Add(unit);
        await _db.SaveChangesAsync();
        return unit;
    }

    private async Task<BloodUnit> FreshAsync(long id) => await _db.BloodUnits.AsNoTracking().SingleAsync(u => u.Id == id);

    [Fact]
    public async Task PutAway_SetsTheShelf_MovesFromAnotherLocation_AndRefusesUnitsThatShouldNotBeThere()
    {
        var shelf = (await Shelves.SaveAsync(null, new(_other.Id, "Shelf 2", true))).Value!;
        Assert.False((await Shelves.SaveAsync(null, new(_other.Id, "Shelf 2", true))).Succeeded);
        Assert.False((await Shelves.SaveAsync(shelf.Id, new(_fridge.Id, "Shelf 2", true))).Succeeded);
        var unit = await UnitAsync("U-SHELF");
        var put = await Shelves.PutAwayAsync(shelf.Id, "u-shelf\r");
        Assert.True(put.Succeeded, put.Error);
        Assert.Contains("moved here", put.Value!.Message);
        Assert.Equal((_other.Id, shelf.Id), ((await FreshAsync(unit.Id)).CurrentLocationId, (await FreshAsync(unit.Id)).StorageShelfId!.Value));
        Assert.Equal(1, Assert.Single(await Shelves.ListAsync()).Units);

        Assert.True((await Inventory.TransferAsync(unit.Id, _fridge.Id, null)).Succeeded);
        Assert.Null((await FreshAsync(unit.Id)).StorageShelfId);

        await UnitAsync("U-GIVEN", status: UnitStatus.Transfused);
        Assert.Contains("Transfused", (await Shelves.PutAwayAsync(shelf.Id, "U-GIVEN")).Error);
        Assert.False((await Shelves.PutAwayAsync(shelf.Id, "NOPE")).Succeeded);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString((await Shelves.LabelsAsync([shelf.Id]))!, 0, 4));
    }

    [Fact]
    public async Task Offer_KeepsTheUnitInStockUntilItLeaves()
    {
        var unit = await UnitAsync("U-SHORT", 3);
        await UnitAsync("U-LONG", 20);
        await UnitAsync("U-HELD", 3, UnitStatus.Assigned);
        Assert.Equal("U-SHORT", Assert.Single(await Offers.ListAsync(7)).UnitNumber);
        Assert.False((await Offers.OfferAsync(new([unit.Id], UnitOfferKind.Transfer, " ", null, null))).Succeeded);
        Assert.True((await Offers.OfferAsync(new([unit.Id], UnitOfferKind.Transfer, "County hospital", "Ext 4", null))).Succeeded);
        Assert.Contains("already offered", (await Offers.OfferAsync(new([unit.Id], UnitOfferKind.Transfer, "Other", null, null))).Error);
        var offer = Assert.Single(await Offers.ListAsync(1)).Offer!;
        Assert.False((await Offers.ShipAsync(offer.Id, _outside.Id)).Succeeded);
        Assert.True((await Offers.AnswerAsync(offer.Id, new(UnitOfferStatus.Accepted, null))).Succeeded);
        Assert.Equal(UnitStatus.Available, (await FreshAsync(unit.Id)).Status);
        Assert.Contains("outside location", (await Offers.ShipAsync(offer.Id, _other.Id)).Error);

        var sent = await Offers.ShipAsync(offer.Id, _outside.Id);
        Assert.True(sent.Succeeded, sent.Error);
        Assert.Equal((UnitStatus.Transferred, _outside.Id), ((await FreshAsync(unit.Id)).Status, (await FreshAsync(unit.Id)).CurrentLocationId!.Value));
        Assert.Empty(await Offers.ListAsync(7));
        Assert.False((await Offers.AnswerAsync(offer.Id, new(UnitOfferStatus.Withdrawn, null))).Succeeded);
    }

    [Fact]
    public async Task Offer_DoesNotShipAUnitHeldSinceForAPatient_AndASupplierReturnUsesTheSupplierStatus()
    {
        var (held, back) = (await UnitAsync("U-HOLD", 3), await UnitAsync("U-BACK", 3));
        await Offers.OfferAsync(new([held.Id, back.Id], UnitOfferKind.SupplierReturn, "Regional supplier", null, null));
        var offers = (await Offers.ListAsync(7)).ToDictionary(u => u.UnitNumber, u => u.Offer!.Id);
        foreach (var id in offers.Values) await Offers.AnswerAsync(id, new(UnitOfferStatus.Accepted, null));
        (await _db.BloodUnits.SingleAsync(u => u.Id == held.Id)).Status = UnitStatus.Assigned;
        await _db.SaveChangesAsync();
        Assert.False((await Offers.ShipAsync(offers["U-HOLD"], null)).Succeeded);
        Assert.True((await Offers.ShipAsync(offers["U-BACK"], null)).Succeeded);
        Assert.Equal(UnitStatus.ReturnedToSupplier, (await FreshAsync(back.Id)).Status);
    }

    private async Task<BloodDelivery> DeliveryAsync(int expected, int received)
    {
        var delivery = new BloodDelivery { BloodSupplierId = _supplier.Id, PackingListNumber = $"PL-{Guid.NewGuid():N}"[..12], OrderedUtc = Now.AddDays(-2), ReceivedUtc = Now, Status = DeliveryStatus.Completed, CompletedUtc = Now };
        delivery.Lines.Add(new BloodDeliveryLine { ComponentClass = ComponentClass.RedBloodCells, ExpectedQuantity = expected });
        _db.Add(delivery);
        await _db.SaveChangesAsync();
        for (var i = 0; i < received; i++) await UnitAsync($"U-{delivery.Id}-{i}", more: u => u.DeliveryId = delivery.Id);
        return delivery;
    }

    [Fact]
    public async Task Discrepancy_ShowsUnexplainedCounts_TracksTheClaim_AndScoresTheSupplier()
    {
        var shorted = await DeliveryAsync(3, 2);
        await DeliveryAsync(1, 1);
        Assert.Equal(shorted.Id, Assert.Single((await Discrepancies.GetAsync()).Unexplained).DeliveryId);
        Assert.False((await Discrepancies.RecordAsync(new(shorted.Id, DiscrepancyKind.Short, 1, null, " "))).Succeeded);
        var row = (await Discrepancies.RecordAsync(new(shorted.Id, DiscrepancyKind.Short, 1, null, "One unit missing"))).Value!;
        Assert.Empty((await Discrepancies.GetAsync()).Unexplained);
        Assert.False((await Discrepancies.SettleAsync(row.Id, new(true, 10, null))).Succeeded);
        Assert.True((await Discrepancies.ClaimAsync(row.Id, new(250.5m, "C-1"))).Succeeded);
        Assert.False((await Discrepancies.ClaimAsync(row.Id, new(1, null))).Succeeded);
        Assert.False((await Discrepancies.SettleAsync(row.Id, new(false, null, null))).Succeeded);
        Assert.True((await Discrepancies.SettleAsync(row.Id, new(true, 200, null))).Succeeded);

        var day = FacilityTime.Day(Now);
        var score = Assert.Single(await Discrepancies.ScorecardAsync(day, day));
        Assert.Equal((2, 4, 3, 1, 1), (score.Deliveries, score.UnitsExpected, score.UnitsReceived, score.DeliveriesWithProblems, score.Problems));
        Assert.Equal((2.0, 250.5m, 200m, 0), (score.AverageDaysToArrive, score.Claimed, score.Credited, score.ClaimsOpen));
    }

    [Fact]
    public async Task StandingOrder_DraftsOnceOnItsDay_AndSendsNothing()
    {
        var today = FacilityTime.Day(Now);
        var bit = 1 << (int)today.DayOfWeek;
        Assert.False((await Standing.SaveAsync(null, new("Red cells", _supplier.Id, 0, true, [new(_rbc.Id, AboGroup.O, 4)]))).Succeeded);
        Assert.False((await Standing.SaveAsync(null, new("Red cells", _supplier.Id, bit, true, []))).Succeeded);
        var row = (await Standing.SaveAsync(null, new("Red cells", _supplier.Id, bit, true, [new(_rbc.Id, AboGroup.O, 4), new(_rbc.Id, AboGroup.A, 2)]))).Value!;
        Assert.True((await Standing.SaveAsync(row.Id, new("Red cells", _supplier.Id, bit, true, [new(_rbc.Id, AboGroup.O, 6)]))).Succeeded);
        Assert.Equal(6, Assert.Single(Assert.Single(await Standing.ListAsync()).Lines).Quantity);

        Assert.Equal(1, await Standing.DraftDueAsync());
        Assert.Equal(0, await Standing.DraftDueAsync());
        var draft = Assert.Single(await Standing.ListWaitingDraftsAsync());
        Assert.Equal((SupplierOrderStatus.Draft, _supplier.Id), (draft.Status, draft.BloodSupplierId));
        Assert.Equal(6, (await _db.Set<SupplierOrderLine>().SingleAsync()).Quantity);
        _factory.Clock.UtcNow = Now.AddDays(1);
        Assert.Equal(0, await Standing.DraftDueAsync());
    }

    [Fact]
    public async Task Cost_ValuesStockAndWaste_AndSaysWhatHasNoCost()
    {
        var day = FacilityTime.Day(Now);
        Assert.False((await Costs.AddAsync(new(_rbc.Id, null, 0, day))).Succeeded);
        var cost = (await Costs.AddAsync(new(_rbc.Id, null, 200, day.AddDays(-1)))).Value!;
        Assert.False((await Costs.AddAsync(new(_rbc.Id, null, 220, day.AddDays(-1)))).Succeeded);
        await UnitAsync("U-IN");
        await UnitAsync("U-NOCOST", more: u => u.ProductTypeId = _irradiated.Id);
        var wasted = await UnitAsync("U-WASTE");
        Assert.True((await Inventory.QuarantineAsync(wasted.Id, "Leak")).Succeeded);
        _db.InventoryStatusHistory.Add(new InventoryStatusHistory { BloodProductId = wasted.Id, FromStatus = UnitStatus.Quarantine, ToStatus = UnitStatus.Discarded, Reason = "Leak", ChangedBy = "t", ChangedUtc = Now });
        (wasted.Status, wasted.DiscardReason) = (UnitStatus.Discarded, "Bag leak");
        await _db.SaveChangesAsync();

        var report = await Costs.ReportAsync(day, day);
        Assert.Equal([("Red cells", 1, 0, 200m), ("Red cells, irradiated", 1, 1, 0m)], report.Stock.Select(l => (l.Product, l.Units, l.WithoutCost, l.Total)));
        Assert.Equal(("Bag leak", 200m), (Assert.Single(report.Waste).Reason, report.Waste[0].Total));
        Assert.Empty((await Costs.ReportAsync(day.AddDays(1), day.AddDays(1))).Waste);
        Assert.True((await Costs.VoidAsync(cost.Id)).Succeeded);
        Assert.Equal(0, (await Costs.ReportAsync(day, day)).Waste[0].Total);
    }

    [Fact]
    public async Task Supply_CountsByLot_AndMarksWhatToOrder()
    {
        var today = FacilityTime.Day(Now);
        var item = (await Supplies.SaveAsync(null, new("Filter", SupplyKind.Filter, "each", null, null, 3, 20, true))).Value!;
        Assert.False((await Supplies.SaveAsync(null, new("Filter", SupplyKind.Filter, "each", null, null, 0, 0, true))).Succeeded);
        Assert.False((await Supplies.ReceiveAsync(item.Id, new("A1", today.AddDays(-1), 5))).Succeeded);
        var lot = (await Supplies.ReceiveAsync(item.Id, new("a1", today.AddDays(40), 5))).Value!;
        Assert.False((await Supplies.ReceiveAsync(item.Id, new("A1", today.AddDays(41), 5))).Succeeded);
        Assert.False(Assert.Single(await Supplies.ListAsync()).IsLow);
        Assert.True((await Supplies.MoveAsync(lot.Id, new(SupplyMoveKind.Used, 2, null))).Succeeded);
        Assert.False((await Supplies.MoveAsync(lot.Id, new(SupplyMoveKind.Discarded, 1, null))).Succeeded);
        Assert.True((await Supplies.MoveAsync(lot.Id, new(SupplyMoveKind.Counted, 4, "Found one"))).Succeeded);
        Assert.Equal([1, -2, 5], (await Supplies.MovesAsync(lot.Id)).Select(m => m.Change));
        Assert.True((await Supplies.HoldAsync(lot.Id, "Recall")).Succeeded);
        var row = Assert.Single(await Supplies.ListAsync());
        Assert.Equal((0, true), (row.Usable, row.IsLow));
    }

    private const string Csv = "Sensor,Logged,Temp (F)\nProbe A,2026-05-30 08:00,39.2\nProbe A,2026-05-30 08:10,50\nProbe A,2026-05-30 08:20,51.8\nProbe A,2026-05-30 08:30,39.2\nProbe A,2026-05-30 08:40,60\nProbe B,2026-05-30 08:00,fault\nProbe B,2026-06-30 08:00,40\n";

    [Fact]
    public async Task TemperatureFile_IsPreviewed_FiledOnce_AndOpensOneDeviationForEachExcursion()
    {
        var view = (await Files.PreviewAsync(new("may.csv", Csv, null, null))).Value!;
        Assert.Equal(new MonitorColumns("Sensor", "Logged", "Temp (F)", true, false, false), view.Columns);
        Assert.Equal([("Probe A", (long?)null, 5), ("Probe B", null, 1)], view.Devices.Select(d => (d.Name, d.LocationId, d.Readings)));
        Assert.Equal(2, view.Problems.Count);
        Assert.Empty(_db.StorageTemperatureReadings);

        var map = new Dictionary<string, long> { ["Probe A"] = _fridge.Id };
        Assert.False((await Files.ImportAsync(new("may.csv", Csv, view.Columns, new Dictionary<string, long> { ["Probe A"] = _fridge.Id, ["Probe B"] = _fridge.Id }))).Succeeded);
        var done = (await Files.ImportAsync(new("may.csv", Csv, view.Columns, map))).Value!;
        Assert.Equal((5, 0, 3, 2), (done.Added, done.AlreadyThere, done.OutOfRange, done.NotRead));
        Assert.Equal(2, await _db.Deviations.CountAsync());
        var hot = await _db.StorageTemperatureReadings.Where(r => r.Status == StorageTemperatureStatus.AboveRange).OrderBy(r => r.ReadingUtc).ToListAsync();
        Assert.Equal(hot[0].DeviationId, hot[1].DeviationId);
        Assert.NotEqual(hot[0].DeviationId, hot[2].DeviationId);
        Assert.Equal(10m, hot[0].ReadingC);

        var again = (await Files.ImportAsync(new("may.csv", Csv, view.Columns, map))).Value!;
        Assert.Equal((0, 5), (again.Added, again.AlreadyThere));
        Assert.Equal(2, await _db.Deviations.CountAsync());
        // The next file starts with the columns and devices of the last one.
        Assert.Equal(_fridge.Id, (await Files.PreviewAsync(new("june.csv", Csv, null, null))).Value!.Devices[0].LocationId);
    }

    private async Task<(EquipmentItem Device, long RuleCount)> IrradiatorAsync()
    {
        var device = new EquipmentItem { AssetTag = "IRR", Name = "Irradiator" };
        var code = new ExpirationModificationCode { Code = "28D", OffsetAmount = 28, OffsetUnit = ExpirationOffsetUnit.Days, IsActive = true };
        _db.AddRange(device, code);
        await _db.SaveChangesAsync();
        _db.Add(new ModificationRule { ModificationCode = "IRR", ModificationType = ModificationType.Irradiate, SourceProductTypeId = _rbc.Id, TargetProductTypeId = _irradiated.Id, ExpirationModificationCodeId = code.Id, IsActive = true });
        await _db.SaveChangesAsync();
        return (device, 1);
    }

    private RecordRunRequest Run(long device, string load, bool passed, params string[] units) => new(ModificationType.Irradiate, device, load, Now.AddMinutes(-10), Now, "Tech One", "25 Gy", passed, passed ? null : "Indicator did not change", units);

    [Fact]
    public async Task Run_ChangesEveryUnitInTheLoad_OrNoneWhenOneIsNotEligible()
    {
        var (device, _) = await IrradiatorAsync();
        var (a, b) = (await UnitAsync("U-R1"), await UnitAsync("U-R2"));
        await UnitAsync("U-R3", more: u => u.ProductTypeId = _irradiated.Id);
        var refused = await Runs.RecordAsync(Run(device.Id, "L1", true, "U-R1", "U-R3"));
        Assert.Contains("U-R3", refused.Error);
        Assert.Equal(UnitStatus.Available, (await FreshAsync(a.Id)).Status);
        Assert.Empty(_db.ModificationRuns);

        var done = await Runs.RecordAsync(Run(device.Id, "L1", true, "U-R1", "U-R2", "u-r2"));
        Assert.True(done.Succeeded, done.Error);
        Assert.All(done.Value!.Units, u => Assert.True(u.Changed, u.Problem));
        Assert.Equal(2, done.Value.Units.Count);
        Assert.Equal(UnitStatus.Modified, (await FreshAsync(b.Id)).Status);
        Assert.Equal(2, await _db.BloodUnits.CountAsync(u => u.ProductTypeId == _irradiated.Id && u.UnitNumber != "U-R3"));
        Assert.Contains("already recorded", (await Runs.RecordAsync(Run(device.Id, "L1", true, "U-R1"))).Error);
        var day = FacilityTime.Day(Now);
        Assert.Equal("Tech One", Assert.Single(await Runs.ListAsync(day, day)).OperatorName);
    }

    [Fact]
    public async Task Run_ThatFailedIsKept_AndChangesNoUnit_AndADeviceOutOfServiceIsRefused()
    {
        var (device, _) = await IrradiatorAsync();
        var unit = await UnitAsync("U-F1");
        var failed = await Runs.RecordAsync(Run(device.Id, "L9", false, "U-F1"));
        Assert.True(failed.Succeeded, failed.Error);
        Assert.False(Assert.Single(failed.Value!.Units).Changed);
        Assert.Equal(UnitStatus.Available, (await FreshAsync(unit.Id)).Status);
        Assert.Empty(_db.UnitModifications);
        device.Status = EquipmentStatus.OutOfService;
        await _db.SaveChangesAsync();
        Assert.Contains("not in service", (await Runs.RecordAsync(Run(device.Id, "L10", true, "U-F1"))).Error);
    }
}
