using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BloodBankLIS.Integration.Tests;

public class OperationsWorkflowTests : IClassFixture<SqliteContextFactory>
{
    private readonly SqliteContextFactory _factory;

    public OperationsWorkflowTests(SqliteContextFactory factory) => _factory = factory;

    private DateTime Now => _factory.Clock.UtcNow;
    private DateOnly Today => DateOnly.FromDateTime(Now);

    private static EfRepository<T> Repo<T>(BloodBankDbContext c) where T : Domain.Common.BaseEntity => new(c);

    private MassiveTransfusionService Mtp(BloodBankDbContext c) => new(
        Repo<MassiveTransfusionEvent>(c), Repo<MtpRound>(c), Repo<MtpPackDefinition>(c), Repo<Patient>(c), Repo<PatientBloodTypeHistory>(c), Repo<Issue>(c), Repo<BloodUnit>(c),
        Repo<ProductType>(c), c, _factory.Clock, _factory.CurrentUser);

    private PickupRequestService Pickups(BloodBankDbContext c) => new(
        Repo<BloodPickupRequest>(c), Repo<Patient>(c), Repo<ProductType>(c), Repo<Allocation>(c), c, _factory.Clock, _factory.CurrentUser);

    private CoolerService Coolers(BloodBankDbContext c, IClock? clock = null) => new(
        Repo<TransportCooler>(c), Repo<CoolerTrip>(c), Repo<Issue>(c), Repo<BloodUnit>(c), Repo<Patient>(c), c, clock ?? _factory.Clock, _factory.CurrentUser);

    private InventoryCountService Counts(BloodBankDbContext c) => new(
        Repo<InventoryCount>(c), Repo<InventoryCountScan>(c), Repo<InventoryCountLine>(c), Repo<BloodUnit>(c), Repo<ProductType>(c), Repo<InventoryLocation>(c), c, _factory.Clock, _factory.CurrentUser);

    private DerivativeService Derivatives(BloodBankDbContext c) => new(
        Repo<DerivativeProduct>(c), Repo<DerivativeLot>(c), Repo<DerivativeMove>(c), Repo<DerivativeDispense>(c), Repo<Patient>(c), c, _factory.Clock, _factory.CurrentUser);

    private UnitFinderService Finder(BloodBankDbContext c)
    {
        var compatibility = new CompatibilityService(
            new InventoryRepository(c), Repo<Crossmatch>(c), Repo<Allocation>(c), Repo<Patient>(c), Repo<Specimen>(c), Repo<ProductType>(c), Repo<PatientBloodTypeHistory>(c),
            new BloodAttributeCompatLoader(Repo<AntibodyHistory>(c), Repo<AntigenProfile>(c), Repo<UnitBloodAttribute>(c), Repo<BloodAttributeDefinition>(c)),
            new AntibodyScreenCompatLoader(Repo<TestResult>(c), Repo<TestDefinition>(c), Repo<AntibodyHistory>(c)), c, _factory.Clock, _factory.CurrentUser);
        return new(Repo<BloodUnit>(c), Repo<ProductType>(c), Repo<InventoryLocation>(c), Repo<UnitBloodAttribute>(c), Repo<BloodAttributeDefinition>(c), Repo<ProductAttribute>(c),
            Repo<ProductAttributeAssignment>(c), Repo<Patient>(c), Repo<PatientBloodTypeHistory>(c), Repo<SpecialTransfusionRequirement>(c), Repo<SpecialRequirementDefinition>(c), compatibility, _factory.Clock);
    }

    private async Task<Patient> PatientAsync(BloodBankDbContext c, string mrn, AboGroup? abo = null, RhType rh = RhType.Positive)
    {
        await _factory.SeedAsync();
        var patient = new Patient { MedicalRecordNumber = mrn, LastName = "Ops", FirstName = mrn, DateOfBirth = new DateOnly(1980, 1, 1) };
        c.Patients.Add(patient);
        await c.SaveChangesAsync();
        if (abo is { } group)
        {
            c.Add(new PatientBloodTypeHistory { PatientId = patient.Id, Abo = group, RhD = rh, IsCurrent = true });
            await c.SaveChangesAsync();
        }

        return patient;
    }

    private async Task<BloodUnit> UnitAsync(BloodBankDbContext c, string number, ComponentClass kind = ComponentClass.RedBloodCells, AboGroup abo = AboGroup.O, RhType rh = RhType.Positive,
        UnitStatus status = UnitStatus.Available, double days = 10, long? location = null, string? din = null)
    {
        var product = await c.ProductTypes.FirstOrDefaultAsync(p => p.ProductCode == $"OPS-{kind}");
        if (product is null)
        {
            product = new ProductType { ProductCode = $"OPS-{kind}", Name = $"Ops {kind}", ComponentClass = kind };
            c.Add(product);
            await c.SaveChangesAsync();
        }

        var unit = new BloodUnit { UnitNumber = number, Din = din, ProductTypeId = product.Id, Abo = abo, RhD = rh, Status = status, ExpiresUtc = Now.AddDays(days), CurrentLocationId = location };
        c.Add(unit);
        await c.SaveChangesAsync();
        return unit;
    }

    private async Task<Issue> IssueAsync(BloodBankDbContext c, Patient p, BloodUnit u, DateTime at, IssueStatus status = IssueStatus.Issued, string? cooler = null)
    {
        var issue = new Issue { PatientId = p.Id, BloodProductId = u.Id, IssuedUtc = at, IssuedBy = "tech", Status = status, CoolerId = cooler };
        c.Add(issue);
        await c.SaveChangesAsync();
        return issue;
    }

    [Fact]
    public async Task Mtp_ShipsNoPacksAndCountsOnlyWhatWasIssuedDuringTheEvent()
    {
        await using var c = _factory.Create();
        var patient = await PatientAsync(c, "MTP-1", AboGroup.O);
        var service = Mtp(c);
        using (var fresh = new SqliteContextFactory())
        {
            await fresh.SeedAsync();
            await using var seeded = fresh.Create();
            Assert.Empty(await Mtp(seeded).ListPacksAsync());
        }

        await IssueAsync(c, patient, await UnitAsync(c, "MTP-U0"), Now.AddHours(-1));
        var started = await service.StartAsync(new("MTP-1", "OR 1", "5555"));
        Assert.True(started.Succeeded, started.Error);
        Assert.False((await service.StartAsync(new("MTP-1", "OR 1", null))).Succeeded);
        await IssueAsync(c, patient, await UnitAsync(c, "MTP-U1"), Now);
        await IssueAsync(c, patient, await UnitAsync(c, "MTP-U2", ComponentClass.Plasma), Now);
        await IssueAsync(c, patient, await UnitAsync(c, "MTP-U3"), Now, IssueStatus.Returned);

        var row = (await service.ListAsync(false)).Single(e => e.PatientId == patient.Id);
        Assert.Equal(new MtpTotalsDto(1, 1, 0, 0, 0, 0), row.Issued);
    }

    [Fact]
    public async Task Mtp_KeepsPackContentsAsRequestedAndNeedsThemClosedBeforeEnding()
    {
        await using var c = _factory.Create();
        await PatientAsync(c, "MTP-2");
        var service = Mtp(c);
        Assert.False((await service.SavePackAsync(null, new("Empty", 1, 0, 0, 0, 0, null, true))).Succeeded);
        var pack = (await service.SavePackAsync(null, new("Pack A", 1, 2, 1, 0, 0, null, true))).Value!;
        var id = (await service.StartAsync(new("MTP-2", "ED", null))).Value!.Id;
        var round = (await service.RequestPackAsync(id, pack.Id)).Value!;
        await service.SavePackAsync(pack.Id, new("Pack A", 1, 9, 9, 0, 0, null, true));

        var row = (await service.ListAsync(false)).Single(e => e.Id == id);
        Assert.Equal("2 red cells, 1 plasma", row.Rounds.Single().Contents);
        Assert.False((await service.EndAsync(id, "Dr. A, bleeding controlled")).Succeeded);
        Assert.True((await service.AdvanceAsync(round.Id, sent: true)).Succeeded);
        Assert.False((await service.CancelPackAsync(round.Id, "Late")).Succeeded);
        Assert.False((await service.EndAsync(id, " ")).Succeeded);
        Assert.True((await service.EndAsync(id, "Dr. A, bleeding controlled")).Succeeded);
        Assert.False((await service.RequestPackAsync(id, pack.Id)).Succeeded);
    }

    [Fact]
    public async Task Pickup_PutsRushFirstMarksLateAndNeedsACollector()
    {
        await using var c = _factory.Create();
        var patient = await PatientAsync(c, "PU-1");
        var service = Pickups(c);
        Assert.False((await service.CreateAsync(new("NOPE", "RN", "ICU", null, 1, OrderPriority.Routine, null, null))).Succeeded);
        var routine = (await service.CreateAsync(new("PU-1", "RN", "ICU", null, 1, OrderPriority.Routine, Now.AddMinutes(-5), null))).Value!;
        var stat = (await service.CreateAsync(new("PU-1", "RN", "OR", null, 2, OrderPriority.Stat, Now.AddHours(1), null))).Value!;
        c.Add(new Allocation { PatientId = patient.Id, BloodProductId = (await UnitAsync(c, "PU-U1")).Id, AllocatedUtc = Now, Status = AllocationStatus.Reserved });
        await c.SaveChangesAsync();

        var open = (await service.ListAsync(false)).Where(r => r.PatientId == patient.Id).ToList();
        Assert.Equal([stat.Id, routine.Id], open.Select(r => r.Id));
        Assert.Equal([false, true], open.Select(r => r.IsLate));
        Assert.Equal(1, open[0].UnitsReserved);

        Assert.False((await service.MoveAsync(stat.Id, PickupStatus.PickedUp, null)).Succeeded);
        Assert.True((await service.MoveAsync(stat.Id, PickupStatus.PickedUp, "Runner 4")).Succeeded);
        Assert.False((await service.MoveAsync(stat.Id, PickupStatus.Cancelled, "Changed")).Succeeded);
        Assert.Contains(await service.ListAsync(true), r => r.Id == stat.Id && r.PickedUpBy == "Runner 4");
    }

    [Fact]
    public async Task Cooler_ShowsItsOwnContentsAndStartsEmptyAfterAReturn()
    {
        await using var c = _factory.Create();
        var patient = await PatientAsync(c, "CO-1");
        var service = Coolers(c);
        Assert.False((await service.SaveAsync(null, new("c-9", null, 0, null, true))).Succeeded);
        var cooler = (await service.SaveAsync(null, new("c-9", null, 4, null, true))).Value!;
        await IssueAsync(c, patient, await UnitAsync(c, "CO-U1"), Now.AddMinutes(-10), cooler: "C-9");
        var trip = (await service.SendAsync(cooler.Id, new("OR 3"))).Value!;
        Assert.Equal(Now.AddHours(4), trip.DueUtc);
        Assert.False((await service.SendAsync(cooler.Id, new("OR 4"))).Succeeded);

        async Task<CoolerDto> ReadAsync(IClock? clock = null) => (await Coolers(c, clock).ListAsync()).Single(x => x.Id == cooler.Id);
        Assert.Equal("CO-U1", Assert.Single((await ReadAsync()).Contents).UnitNumber);
        Assert.False((await ReadAsync()).IsOverdue);
        Assert.True((await ReadAsync(new FixedClock(Now.AddHours(5)))).IsOverdue);

        Assert.False((await service.ReturnAsync(trip.Id, new(false, null))).Succeeded);
        Assert.True((await service.ReturnAsync(trip.Id, new(true, null))).Succeeded);
        Assert.Empty((await ReadAsync()).Contents);
        Assert.False((await service.SaveAsync(cooler.Id, new("NEW", null, 4, null, true))).Succeeded);
    }

    [Fact]
    public async Task Vitals_ShowChangeFromTheBeforeReadingAndKeepARemovedOne()
    {
        await using var c = _factory.Create();
        var patient = await PatientAsync(c, "VI-1");
        var issue = await IssueAsync(c, patient, await UnitAsync(c, "VI-U1"), Now.AddHours(-1));
        var service = new TransfusionVitalsService(Repo<TransfusionVital>(c), Repo<Issue>(c), c, _factory.Clock, _factory.CurrentUser);
        RecordVitalsRequest Reading(VitalStage stage, double minutes, decimal temperature) => new(stage, Now.AddMinutes(minutes), temperature, 80, 120, 70, 16, 98, null);

        var wrong = (await service.RecordAsync(issue.Id, Reading(VitalStage.Before, -50, 35.0m))).Value!;
        await service.RecordAsync(issue.Id, Reading(VitalStage.Before, -45, 36.5m));
        await service.RecordAsync(issue.Id, Reading(VitalStage.During, -30, 37.7m));
        Assert.False((await service.RecordAsync(issue.Id, Reading(VitalStage.After, 60, 37))).Succeeded);
        Assert.False((await service.VoidAsync(issue.Id, wrong.Id, "")).Succeeded);
        Assert.True((await service.VoidAsync(issue.Id, wrong.Id, "Wrong patient")).Succeeded);

        var rows = await service.ListAsync(issue.Id);
        Assert.Equal(3, rows.Count);
        Assert.True(rows[0].IsVoided);
        Assert.Equal(1.2m, rows[2].TemperatureChange);
    }

    [Fact]
    public async Task Find_LeavesOutPositiveAndUntypedUnitsUnlessAsked()
    {
        await using var c = _factory.Create();
        await _factory.SeedAsync();
        var antigens = await c.BloodAttributeDefinitions.Where(d => d.IsActive).OrderBy(d => d.Id).Take(2).ToListAsync();
        var negative = await UnitAsync(c, "FI-NEG");
        var positive = await UnitAsync(c, "FI-POS");
        var untyped = await UnitAsync(c, "FI-NONE", days: 2);
        foreach (var (unit, result) in new[] { (negative, AntigenResult.Negative), (positive, AntigenResult.Positive) })
        {
            c.Add(new UnitBloodAttribute { BloodProductId = unit.Id, BloodAttributeDefinitionId = antigens[0].Id, AttributeKind = BloodAttributeKind.Antigen, Result = result });
        }

        await c.SaveChangesAsync();
        FindUnitsRequest Ask(bool include) => new(null, negative.ProductTypeId, null, null, [antigens[0].Id], null, include);

        var strict = (await Finder(c).FindAsync(Ask(false))).Value!;
        Assert.Contains(strict.Units, u => u.UnitId == negative.Id && u.Reasons.Contains($"{antigens[0].Name} negative"));
        Assert.DoesNotContain(strict.Units, u => u.UnitId == positive.Id || u.UnitId == untyped.Id);
        var loose = (await Finder(c).FindAsync(Ask(true))).Value!;
        Assert.DoesNotContain(loose.Units, u => u.UnitId == positive.Id);
        Assert.Contains(loose.Units, u => u.UnitId == untyped.Id && u.Cautions.Count == 1);
        // An untyped unit stays behind a typed one even though it expires first.
        Assert.True(loose.Units.ToList().FindIndex(u => u.UnitId == negative.Id) < loose.Units.ToList().FindIndex(u => u.UnitId == untyped.Id));
    }

    [Fact]
    public async Task Find_ForAPatientLeavesOutIncompatibleUnitsAndPutsTheirOwnTypeFirst()
    {
        await using var c = _factory.Create();
        await PatientAsync(c, "FP-1", AboGroup.A);
        await PatientAsync(c, "FP-2");
        var own = await UnitAsync(c, "FP-A", abo: AboGroup.A, days: 20);
        var compatible = await UnitAsync(c, "FP-O", abo: AboGroup.O, days: 5);
        var wrong = await UnitAsync(c, "FP-B", abo: AboGroup.B, days: 3);
        var expired = await UnitAsync(c, "FP-X", abo: AboGroup.A, days: -1);

        var found = await Finder(c).FindAsync(new("FP-1", own.ProductTypeId, null, null, null, null, false));
        Assert.True(found.Succeeded, found.Error);
        var ids = found.Value!.Units.Select(u => u.UnitId).ToList();
        Assert.DoesNotContain(wrong.Id, ids);
        Assert.DoesNotContain(expired.Id, ids);
        Assert.True(ids.IndexOf(own.Id) < ids.IndexOf(compatible.Id));
        Assert.Contains("Same ABO/Rh as the patient", found.Value.Units.Single(u => u.UnitId == own.Id).Reasons);
        Assert.NotEmpty(found.Value.Excluded);
        Assert.False((await Finder(c).FindAsync(new("FP-1", null, null, null, null, null, false))).Succeeded); // No component chosen.
        Assert.False((await Finder(c).FindAsync(new("FP-2", own.ProductTypeId, null, null, null, null, false))).Succeeded); // No blood type on file.
        var plasma = await UnitAsync(c, "FP-PL", ComponentClass.Plasma, AboGroup.A);
        var other = (await Finder(c).FindAsync(new("FP-1", null, null, null, null, null, false, ComponentClass.Plasma))).Value!;
        Assert.Contains(other.Units, u => u.UnitId == plasma.Id);
        Assert.DoesNotContain(other.Units, u => u.UnitId == own.Id);
    }

    [Fact]
    public async Task Count_ReportsDifferencesAndKeepsThemAfterTheUnitMoves()
    {
        await using var c = _factory.Create();
        await _factory.SeedAsync();
        var here = new InventoryLocation { Code = "CNT-1", Name = "Count fridge", IsActive = true };
        var there = new InventoryLocation { Code = "CNT-2", Name = "Other fridge", IsActive = true };
        c.AddRange(here, there);
        await c.SaveChangesAsync();
        await UnitAsync(c, "CN-OK", location: here.Id, din: "W000026000001");
        var missing = await UnitAsync(c, "CN-LOST", location: here.Id);
        await UnitAsync(c, "CN-AWAY", location: there.Id);
        await UnitAsync(c, "CN-GONE", location: here.Id, status: UnitStatus.Issued);
        await UnitAsync(c, "CN-S1", location: there.Id, din: "W000026000002");
        await UnitAsync(c, "CN-S2", location: there.Id, din: "W000026000002");

        var service = Counts(c);
        var id = (await service.StartAsync(new(here.Id))).Value!.Id;
        Assert.False((await service.StartAsync(new(here.Id))).Succeeded);
        async Task<CountOutcome?> ScanAsync(string text) => (await service.ScanAsync(id, text)).Value?.Outcome;
        Assert.Equal(CountOutcome.Found, await ScanAsync("=W00002600000100"));
        Assert.Null(await ScanAsync("CN-OK")); // The same unit, already scanned by its barcode.
        Assert.Equal(CountOutcome.WrongLocation, await ScanAsync("CN-AWAY"));
        Assert.Equal(CountOutcome.NotInStock, await ScanAsync("CN-GONE"));
        Assert.Equal(CountOutcome.NotRecognized, await ScanAsync("CN-WHAT"));
        Assert.Contains("CN-S1, CN-S2", (await service.ScanAsync(id, "W000026000002")).Error);

        Assert.False((await service.CloseAsync(id, null)).Succeeded);
        Assert.True((await service.CloseAsync(id, "Looked again, asked the ward")).Succeeded);
        missing.CurrentLocationId = there.Id;
        await c.SaveChangesAsync();
        var closed = (await service.GetAsync(id))!;
        Assert.Equal(CountOutcome.Missing, closed.Rows.Single(r => r.UnitText == "CN-LOST").Outcome);
        Assert.Equal(4, closed.Rows.Count(r => r.Outcome != CountOutcome.Found));
        Assert.Equal(UnitStatus.Issued, (await c.BloodUnits.SingleAsync(u => u.UnitNumber == "CN-GONE")).Status);
    }

    [Fact]
    public async Task Forecast_IgnoresReturnedUnitsAndUsesTheFacilitySettings()
    {
        await using var c = _factory.Create();
        var patient = await PatientAsync(c, "FC-1");
        for (var i = 0; i < 3; i++) await IssueAsync(c, patient, await UnitAsync(c, $"FC-{i}", ComponentClass.Granulocytes, AboGroup.AB), Now.AddDays(-2));
        await IssueAsync(c, patient, await UnitAsync(c, "FC-R", ComponentClass.Granulocytes, AboGroup.AB), Now.AddDays(-1), IssueStatus.Returned);
        await IssueAsync(c, patient, await UnitAsync(c, "FC-OLD", ComponentClass.Granulocytes, AboGroup.AB), Now.AddDays(-40));
        var service = new ParForecastService(Repo<Issue>(c), Repo<BloodUnit>(c), Repo<ProductType>(c), Repo<StockParLevel>(c), new FacilityPolicyService(Repo<SystemSetting>(c)), _factory.Clock);

        var result = (await service.ForecastAsync(null, null)).Value!;
        Assert.Equal((28, 3), (result.DaysOfHistory, result.DaysOfStock));
        var row = result.Rows.Single(r => r.ProductCode == "OPS-Granulocytes");
        Assert.Equal((3, 3, 1), (row.Used, row.BusiestDay, row.SuggestedPar));
        Assert.Equal(3, (await service.ForecastAsync(7, 7)).Value!.Rows.Single(r => r.ProductCode == "OPS-Granulocytes").SuggestedPar);
        Assert.False((await service.ForecastAsync(1, 3)).Succeeded);
    }

    [Fact]
    public async Task Derivative_TracesALotToItsPatientAndKeepsEveryStockChange()
    {
        await using var c = _factory.Create();
        await PatientAsync(c, "DE-1");
        var service = Derivatives(c);
        var product = (await service.SaveProductAsync(null, new("alb", "Albumin", "vial", 5, true))).Value!;
        Assert.False((await service.ReceiveAsync(new(product.Id, "L1", null, Today.AddDays(-1), 4))).Succeeded);
        var lot = (await service.ReceiveAsync(new(product.Id, "l1", "Maker", Today.AddDays(30), 4))).Value!;
        Assert.Equal(lot.Id, (await service.ReceiveAsync(new(product.Id, "L1", null, Today.AddDays(30), 2))).Value!.Id);
        Assert.False((await service.ReceiveAsync(new(product.Id, "L1", null, Today.AddDays(31), 2))).Succeeded);

        Assert.False((await service.DispenseAsync(new(lot.Id, "DE-1", "1980-01-02", 2, "ICU"))).Succeeded);
        Assert.False((await service.DispenseAsync(new(lot.Id, "DE-1", "1980-01-01", 7, "ICU"))).Succeeded);
        Assert.True((await service.DispenseAsync(new(lot.Id, "DE-1", "1980-01-01", 3, "ICU"))).Succeeded);
        var detail = (await service.GetLotAsync(lot.Id))!;
        var given = Assert.Single(detail.Recipients);
        Assert.Equal(("DE-1", 3), (given.Mrn, detail.Lot.QuantityOnHand));
        Assert.False((await service.ReturnAsync(given.DispenseId, 4, "Unused")).Succeeded);
        Assert.True((await service.ReturnAsync(given.DispenseId, 1, "Unused, never left the fridge")).Succeeded);

        Assert.True((await service.AdjustAsync(lot.Id, new(DerivativeMoveKind.Corrected, 2, "Counted"))).Succeeded);
        Assert.True((await service.HoldAsync(lot.Id, "Recall")).Succeeded);
        Assert.False((await service.DispenseAsync(new(lot.Id, "DE-1", "1980-01-01", 1, "ICU"))).Succeeded);
        Assert.True((await service.AdjustAsync(lot.Id, new(DerivativeMoveKind.Discarded, 2, "Recall"))).Succeeded);
        detail = (await service.GetLotAsync(lot.Id))!;
        Assert.Equal([0, 2, 4, 3, 6, 4], detail.Moves.Select(m => m.QuantityAfter));
        Assert.Equal(detail.Lot.QuantityOnHand, detail.Moves.Sum(m => m.Change));
        Assert.True((await service.ListAsync(false)).Single(p => p.Id == product.Id).IsLow);
        Assert.Single(await service.FindLotsAsync("l1"));
    }
}
