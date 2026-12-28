using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Billing;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Issuing;
using BloodBankLIS.Application.Patients;
using BloodBankLIS.Application.PatientWorkspace;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Interfaces;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.HL7.Messaging;
using BloodBankLIS.HL7.Parsing;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Common;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Integration.Tests;

public class Phase5Hl7Tests : IClassFixture<SqliteContextFactory>
{
    private readonly SqliteContextFactory _factory;

    public Phase5Hl7Tests(SqliteContextFactory factory) => _factory = factory;

    private Hl7InboundProcessor Processor(BloodBankDbContext c, bool withMerge = true)
    {
        var providerSvc = new OrderingProviderService(new EfRepository<OrderingProvider>(c), c);
        var locationSvc = new OrderingLocationService(new EfRepository<OrderingLocation>(c), c);
        var encounters = new EncounterService(
            new EfRepository<Encounter>(c),
            new EfRepository<Patient>(c),
            new EfRepository<OrderingProvider>(c),
            providerSvc,
            c,
            _factory.Clock);
        var orders = new OrderService(
            new EfRepository<Order>(c),
            new EfRepository<OrderLine>(c),
            new EfRepository<OrderSpecimen>(c),
            new EfRepository<Encounter>(c),
            new EfRepository<OrderingLocation>(c),
            new EfRepository<Patient>(c),
            new EfRepository<Specimen>(c),
            new EfRepository<OrderingProvider>(c),
            new EfRepository<ProductType>(c),
            new EfRepository<TestDefinition>(c),
            new EfRepository<TestGrouper>(c),
            _factory.Clock,
            c,
            results: new EfRepository<TestResult>(c),
            allocations: new EfRepository<Allocation>(c));
        return new(
            new EfRepository<Hl7MessageLog>(c),
            new EfRepository<InterfaceErrorQueueItem>(c),
            new EfRepository<Patient>(c),
            new EfRepository<Order>(c),
            new EfRepository<OrderingLocation>(c),
            encounters,
            orders,
            providerSvc,
            locationSvc,
            c,
            _factory.Clock,
            new EfRepository<InterfaceEndpoint>(c),
            new InterfaceFieldMappingRepository(c),
            bpam: Bpam(c),
            translations: new InterfaceValueTranslationRepository(c),
            merges: withMerge ? Merge(c) : null,
            results: Results(c),
            orderSpecimens: new EfRepository<OrderSpecimen>(c),
            specimens: new EfRepository<Specimen>(c),
            currentUser: _factory.CurrentUser,
            audit: new AuditWriter(c, _factory.Clock, _factory.CurrentUser),
            aliasWriter: new PatientHistoricalAliasWriter(new EfRepository<PatientIdentifier>(c)),
            dispenseRequests: new InterfaceDispenseRequestService(
                new EfRepository<Allocation>(c), new EfRepository<Order>(c), new EfRepository<BloodUnit>(c),
                _factory.Clock, new AuditWriter(c, _factory.Clock, _factory.CurrentUser), c),
            alerts: new AlertService(new EfRepository<Alert>(c), c, _factory.Clock, _factory.CurrentUser,
                new AuditWriter(c, _factory.Clock, _factory.CurrentUser)),
            allocations: new EfRepository<Allocation>(c),
            units: new EfRepository<BloodUnit>(c),
            products: new EfRepository<ProductType>(c),
            labValues: new LabValueService(new EfRepository<PatientLabValue>(c), new EfRepository<TestResult>(c), new EfRepository<Patient>(c), new FacilityPolicyService(new EfRepository<SystemSetting>(c)), c, _factory.Clock, _factory.CurrentUser));
    }

    [Fact]
    public async Task InboundOru_KeepsLaboratoryValuesWithNoOrderHere_AndSkipsPreliminaryOnes()
    {
        await using var c = _factory.Create();
        c.Patients.Add(new Patient { MedicalRecordNumber = "LABS-1", LastName = "Doe", FirstName = "John", DateOfBirth = new DateOnly(1980, 1, 1) });
        await c.SaveChangesAsync();
        const string head = "MSH|^~\\&|LIS|LAB|BBLIS|BB|20260530120000||ORU^R01|{0}|P|2.5\rPID|1||{1}^^^HOSP^MR||Doe^John\rORC|RE|CBC-9\rOBR|1|CBC-9||CBC^CBC|||20260530110000\r";
        var ok = await Processor(c).ProcessAsync(string.Format(head, "LAB-A", "LABS-1") + "OBX|1|NM|HGB^Hemoglobin||7.4|g/dL|||||F\rOBX|2|NM|PLT^Platelets||12|K/uL|||||P");
        Assert.True(ok.Accepted, ok.AckMessage);
        var row = Assert.Single(await c.PatientLabValues.AsNoTracking().ToListAsync());
        Assert.Equal(("HGB", 7.4m, "g/dL"), (row.Code, row.Value, row.Unit));
        Assert.Equal(new DateTime(2026, 5, 30, 11, 0, 0), row.CollectedUtc);

        Assert.False((await Processor(c).ProcessAsync(string.Format(head, "LAB-B", "NOBODY") + "OBX|1|NM|HGB^Hemoglobin||7.4|g/dL|||||F")).Accepted);
        Assert.False((await Processor(c).ProcessAsync(string.Format(head, "LAB-C", "LABS-1") + "OBX|1|NM|HGB^Hemoglobin||7.4|g/dL|||||F\rOBX|2|ST|ABO^ABO||A|||||||F")).Accepted);
    }

    private ResultService Results(BloodBankDbContext c) =>
        new(
            new EfRepository<TestResult>(c),
            new EfRepository<Specimen>(c),
            new EfRepository<PatientBloodTypeHistory>(c),
            c,
            _factory.Clock,
            _factory.CurrentUser,
            new AuditWriter(c, _factory.Clock, _factory.CurrentUser),
            orders: new EfRepository<Order>(c),
            orderLines: new EfRepository<OrderLine>(c),
            patients: new EfRepository<Patient>(c));

    private InterfaceTransfusionService Bpam(BloodBankDbContext c) =>
        new(
            new EfRepository<Patient>(c),
            new EfRepository<BloodUnit>(c),
            new EfRepository<Issue>(c),
            new EfRepository<TransfusionEvent>(c),
            new InventoryRepository(c),
            new ReactionInvestigationService(
                new EfRepository<ReactionInvestigation>(c),
                new EfRepository<TransfusionEvent>(c),
                new InventoryRepository(c),
                c,
                _factory.Clock,
                _factory.CurrentUser,
                new AuditWriter(c, _factory.Clock, _factory.CurrentUser)),
            c,
            _factory.Clock,
            _factory.CurrentUser,
            new AuditWriter(c, _factory.Clock, _factory.CurrentUser),
            billing: Billing(c));

    private BillingService Billing(BloodBankDbContext c) =>
        new(
            new EfRepository<BillingEvent>(c),
            new EfRepository<ChargeRule>(c),
            new EfRepository<ChargeCode>(c),
            new EfRepository<TestServiceBilling>(c),
            new EfRepository<ProductBilling>(c),
            new EfRepository<TestResult>(c),
            new EfRepository<Issue>(c),
            new EfRepository<BloodUnit>(c),
            new EfRepository<ProductType>(c),
            c,
            _factory.Clock,
            _factory.CurrentUser,
            new AuditWriter(c, _factory.Clock, _factory.CurrentUser),
            new NoopBillingPublisher());

    private sealed class NoopBillingPublisher : IBillingInterfacePublisher
    {
        public Task<long?> PublishChargeAsync(BillingEvent billingEvent, CancellationToken ct = default) =>
            Task.FromResult<long?>(null);
    }

    private static PatientProductHistoryService History(BloodBankDbContext c) =>
        new(
            new EfRepository<Allocation>(c),
            new EfRepository<Crossmatch>(c),
            new EfRepository<Issue>(c),
            new EfRepository<Return>(c),
            new EfRepository<TransfusionEvent>(c),
            new EfRepository<BloodUnit>(c),
            new EfRepository<ProductType>(c),
            new EfRepository<Encounter>(c),
            new EfRepository<Order>(c),
            new EfRepository<Specimen>(c),
            new EfRepository<PatientBloodTypeHistory>(c),
            new EfRepository<Override>(c));

    private PatientMergeService Merge(BloodBankDbContext c) =>
        new(
            new EfRepository<Patient>(c),
            new EfRepository<PatientIdentifier>(c),
            new EfRepository<AntibodyHistory>(c),
            new EfRepository<PatientBloodTypeHistory>(c),
            new EfRepository<Encounter>(c),
            new EfRepository<Order>(c),
            new EfRepository<Specimen>(c),
            new EfRepository<Allocation>(c),
            new EfRepository<Issue>(c),
            new EfRepository<Crossmatch>(c),
            new EfRepository<BloodUnit>(c),
            new EfRepository<SpecialTransfusionRequirement>(c),
            new EfRepository<TransfusionEvent>(c),
            new EfRepository<ReactionInvestigation>(c),
            new EfRepository<AntigenProfile>(c),
            new EfRepository<BillingEvent>(c),
            new EfRepository<TestResult>(c),
            c,
            workups: new EfRepository<AntibodyIdentificationWorkup>(c),
            datElutions: new EfRepository<DatElutionWorkup>(c),
            ptags: new EfRepository<PtagIdentifier>(c),
            decisions: new EfRepository<BloodComponentCompatibilityDecision>(c),
            mergeLedger: new EfRepository<PatientMerge>(c),
            mergeMoves: new EfRepository<PatientMergeMove>(c),
            clock: _factory.Clock);

    private Hl7OutboundService Outbound(BloodBankDbContext c) =>
        new(
            new EfRepository<TestResult>(c),
            new EfRepository<Patient>(c),
            new EfRepository<Hl7MessageLog>(c),
            c,
            _factory.Clock,
            new EfRepository<InterfaceEndpoint>(c),
            new InterfaceFieldMappingRepository(c),
            new InterfaceValueTranslationRepository(c));

    private static string Adt(string controlId, string mrn, string last, string first, string trigger = "A01") =>
        $"MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ADT^{trigger}|{controlId}|P|2.5\r" +
        $"PID|1||{mrn}^^^HOSP^MR||{last}^{first}||19800101|M";

    private static string AdtWithVisit(string controlId, string mrn, string last, string first, string visitNumber, string trigger = "A01")
    {
        var pv1 = new string[19];
        pv1[0] = "1";
        pv1[1] = "I";
        pv1[2] = "4W^Ward";
        pv1[6] = "12345^Adams^Amy";
        pv1[18] = visitNumber;
        return Adt(controlId, mrn, last, first, trigger) + "\rPV1|" + string.Join("|", pv1);
    }

    // TEST-BB-1036: an EHR cancel (ORC-1 CA) takes the chart's checks: refused while units are reserved for the order,
    // then applied with the ORC-16 reason, cancelling only the test lines not yet verified (end-user testing pass 27).
    [Fact]
    public async Task OrmCancel_RefusedWhileUnitsReserved_KeepsReason_AndVerifiedLines()
    {
        long orderId, verifiedLineId, pendingLineId, allocationId;
        await using (var setup = _factory.Create())
        {
            await Processor(setup).ProcessAsync(Adt("CTRL-CAX-ADT", "HL7-CAX", "Cancel", "Order"));
            if (!await setup.OrderingLocations.AnyAsync(l => l.IsActive))
            {
                setup.OrderingLocations.Add(new OrderingLocation { Code = "ED", Name = "ED", IsActive = true });
                await setup.SaveChangesAsync();
            }

            Assert.True((await Processor(setup).ProcessAsync(Orm("CTRL-CAX-NW", "HL7-CAX", "PLACER-CAX", "XM"))).Accepted);
            var order = await setup.Orders.SingleAsync(o => o.OrderNumber == "PLACER-CAX");
            var patient = await setup.Patients.SingleAsync(p => p.MedicalRecordNumber == "HL7-CAX");
            var screen = new OrderLine { OrderId = order.Id, LineNumber = 90, LineCategory = OrderCategory.Test, LineName = "Antibody Screen", TestCode = "ABSC", IsActive = true };
            var type = new OrderLine { OrderId = order.Id, LineNumber = 91, LineCategory = OrderCategory.Test, LineName = "ABO/Rh", TestCode = "ABORH", IsActive = true };
            setup.OrderLines.AddRange(screen, type);
            var product = new ProductType { ProductCode = "RBC-CAX", Name = "Red cells" };
            setup.ProductTypes.Add(product);
            await setup.SaveChangesAsync();
            var specimen = new Specimen { AccessionNumber = "ACC-CAX", PatientId = patient.Id, SpecimenType = "EDTA", CollectedUtc = _factory.Clock.UtcNow, Status = SpecimenStatus.Accepted };
            setup.Specimens.Add(specimen);
            var unit = new BloodUnit { UnitNumber = "U-CAX", ProductTypeId = product.Id, Abo = AboGroup.O, RhD = RhType.Negative, ExpiresUtc = _factory.Clock.UtcNow.AddDays(10), Status = UnitStatus.Crossmatched };
            setup.BloodUnits.Add(unit);
            await setup.SaveChangesAsync();
            setup.TestResults.Add(new TestResult { OrderId = order.Id, SpecimenId = specimen.Id, PatientId = patient.Id, TestCode = "ABSC", Value = "Negative", Status = ResultStatus.Verified, Source = ResultSource.Manual, EnteredUtc = _factory.Clock.UtcNow, EnteredBy = "tech", VerifiedUtc = _factory.Clock.UtcNow });
            var allocation = new Allocation { BloodProductId = unit.Id, PatientId = patient.Id, OrderId = order.Id, Status = AllocationStatus.Reserved, AllocatedUtc = _factory.Clock.UtcNow, AllocatedBy = "tech" };
            setup.Allocations.Add(allocation);
            await setup.SaveChangesAsync();
            (orderId, verifiedLineId, pendingLineId, allocationId) = (order.Id, screen.Id, type.Id, allocation.Id);
        }

        string Cancel(string control) =>
            $"MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ORM^O01|{control}|P|2.5\r" +
            "PID|1||HL7-CAX^^^HOSP^MR||Order^Cancel\r" +
            "ORC|CA|PLACER-CAX||||||||||||||PT^Patient discharged\r" +
            "OBR|1|PLACER-CAX||XM^Service";

        await using (var refused = _factory.Create())
        {
            var outcome = await Processor(refused).ProcessAsync(Cancel("CTRL-CAX-CA1"));
            Assert.False(outcome.Accepted);
            Assert.Contains("Units are reserved", outcome.AckMessage);
            Assert.NotEqual(OrderStatus.Cancelled, (await refused.Orders.SingleAsync(o => o.Id == orderId)).Status);
            var reserved = await refused.Allocations.SingleAsync(a => a.Id == allocationId);
            reserved.Status = AllocationStatus.Released;
            await refused.SaveChangesAsync();
        }

        await using (var cancel = _factory.Create())
        {
            Assert.True((await Processor(cancel).ProcessAsync(Cancel("CTRL-CAX-CA2"))).Accepted);
        }

        await using var verify = _factory.Create();
        var cancelled = await verify.Orders.SingleAsync(o => o.Id == orderId);
        Assert.Equal((OrderStatus.Cancelled, "Patient discharged"), (cancelled.Status, cancelled.CancellationReason));
        Assert.True((await verify.OrderLines.SingleAsync(l => l.Id == verifiedLineId)).IsActive);
        var pending = await verify.OrderLines.SingleAsync(l => l.Id == pendingLineId);
        Assert.Equal((false, FulfillmentStatus.Cancelled), (pending.IsActive, pending.FulfillmentStatus));
    }

    // TEST-BB-1059: an ADT update that changes the date of birth raises a warning naming the patient's current tube; one
    // that changes only the name raises none (end-user testing pass 42: the DOB changed with no word to anyone).
    [Fact]
    public async Task AdtDateOfBirthChange_IsRaised_WithTheCurrentTubes()
    {
        long patientId;
        await using (var setup = _factory.Create())
        {
            Assert.True((await Processor(setup).ProcessAsync(Adt("CTRL-IDC-1", "HL7-IDC", "Change", "Dob"))).Accepted);
            var patient = await setup.Patients.SingleAsync(p => p.MedicalRecordNumber == "HL7-IDC");
            setup.Specimens.Add(new Specimen
            {
                AccessionNumber = "ACC-IDC-1", PatientId = patient.Id, SpecimenType = "EDTA", CollectedUtc = _factory.Clock.UtcNow.AddHours(-2),
                ExpiresUtc = _factory.Clock.UtcNow.AddDays(2), Status = SpecimenStatus.Accepted
            });
            await setup.SaveChangesAsync();
            patientId = patient.Id;
        }

        await using (var c = _factory.Create())
        {
            Assert.True((await Processor(c).ProcessAsync(Adt("CTRL-IDC-2", "HL7-IDC", "Changed", "Dob", "A08"))).Accepted);
            Assert.False(await c.Alerts.AnyAsync(a => a.Source == AlertRule.PatientIdentityChanged && a.Key.StartsWith($"IDCHANGE:{patientId}:")));
            var newDob = "MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ADT^A08|CTRL-IDC-3|P|2.5\r" +
                "PID|1||HL7-IDC^^^HOSP^MR||Changed^Dob||19800110|M";
            Assert.True((await Processor(c).ProcessAsync(newDob)).Accepted);
        }

        await using var verify = _factory.Create();
        var alert = Assert.Single(await verify.Alerts.Where(a => a.Source == AlertRule.PatientIdentityChanged && a.Key.StartsWith($"IDCHANGE:{patientId}:")).ToListAsync());
        Assert.Equal(AlertSeverity.Warning, alert.Severity);
        Assert.Contains("date of birth 1980-01-01 → 1980-01-10", alert.Message);
        Assert.Contains("ACC-IDC-1", alert.Message);
        Assert.Equal(new DateOnly(1980, 1, 10), (await verify.Patients.SingleAsync(p => p.Id == patientId)).DateOfBirth);
    }

    // TEST-BB-1124: an ADT with PID-30 Y and a PID-29 time records the death on the chart, audited, and raises a warning
    // naming the unit still reserved; PID-30 N clears it; an ADT without either changes nothing (end-user testing pass 107).
    [Fact]
    public async Task AdtDeath_IsRecorded_AndRaisedWithTheReservedUnits()
    {
        long patientId;
        await using (var setup = _factory.Create())
        {
            Assert.True((await Processor(setup).ProcessAsync(Adt("CTRL-DTH-1", "HL7-DTH", "Passed", "Pat"))).Accepted);
            var patient = await setup.Patients.SingleAsync(p => p.MedicalRecordNumber == "HL7-DTH");
            Assert.False(patient.Deceased);
            var product = new ProductType { ProductCode = "RBC-DTH", Name = "Red cells", ComponentClass = ComponentClass.RedBloodCells };
            setup.ProductTypes.Add(product);
            await setup.SaveChangesAsync();
            var unit = new BloodUnit { UnitNumber = "U-DTH-1", ProductTypeId = product.Id, Abo = AboGroup.O, RhD = RhType.Positive, ExpiresUtc = _factory.Clock.UtcNow.AddDays(10), Status = UnitStatus.Crossmatched };
            setup.BloodUnits.Add(unit);
            await setup.SaveChangesAsync();
            setup.Allocations.Add(new Allocation { BloodProductId = unit.Id, PatientId = patient.Id, Status = AllocationStatus.Reserved, AllocatedUtc = _factory.Clock.UtcNow, AllocatedBy = "tech" });
            await setup.SaveChangesAsync();
            patientId = patient.Id;
        }

        string Death(string control, string indicator, string? when) =>
            "MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ADT^A08|" + control + "|P|2.5\r" +
            "PID|1||HL7-DTH^^^HOSP^MR||Passed^Pat||19800101|M" + new string('|', 21) + (when ?? "") + "|" + indicator;

        await using (var c = _factory.Create())
        {
            Assert.True((await Processor(c).ProcessAsync(Adt("CTRL-DTH-2", "HL7-DTH", "Passed", "Pat", "A08"))).Accepted);
            Assert.False((await c.Patients.SingleAsync(p => p.Id == patientId)).Deceased);
            var died = await Processor(c).ProcessAsync(Death("CTRL-DTH-3", "Y", "20260530100000"));
            Assert.True(died.Accepted);
            Assert.Contains("1 reserved unit to release", died.AckMessage);
        }

        await using (var verify = _factory.Create())
        {
            var patient = await verify.Patients.SingleAsync(p => p.Id == patientId);
            Assert.True(patient.Deceased);
            Assert.NotNull(patient.DeceasedUtc);
            var alert = Assert.Single(await verify.Alerts.Where(a => a.Source == AlertRule.PatientDeceased && a.Key.StartsWith($"DECEASED:{patientId}:")).ToListAsync());
            Assert.Equal(AlertSeverity.Warning, alert.Severity);
            Assert.Contains("U-DTH-1", alert.Message);
            Assert.True(await verify.AuditEvents.AnyAsync(e => e.EntityType == nameof(Patient) && e.EntityId == patientId && e.Reason!.StartsWith("Death recorded")));
        }

        await using (var c = _factory.Create())
        {
            Assert.True((await Processor(c).ProcessAsync(Death("CTRL-DTH-4", "N", null))).Accepted);
            var patient = await c.Patients.SingleAsync(p => p.Id == patientId);
            Assert.False(patient.Deceased);
            Assert.Null(patient.DeceasedUtc);
        }
    }

    // TEST-BB-1139: an EHR order whose code is a blood product creates a blood order: one product line per unit from
    // TQ1-2, or one line with the volume when TQ1-2 is in mL; a quantity that is not a whole number goes to the error
    // queue and nothing is created (end-user testing pass 119).
    [Fact]
    public async Task OrmForABloodProduct_CreatesABloodOrder()
    {
        await using (var setup = _factory.Create())
        {
            if (!await setup.ProductTypes.AnyAsync(p => p.ProductCode == "RBC-HL7"))
            {
                setup.ProductTypes.Add(new ProductType { ProductCode = "RBC-HL7", Name = "Red cells by interface", ComponentClass = ComponentClass.RedBloodCells });
                await setup.SaveChangesAsync();
            }

            Assert.True((await Processor(setup).ProcessAsync(Adt("CTRL-PRD-ADT", "HL7-PRD", "Prod", "Pat"))).Accepted);
        }

        string Product(string control, string placer, string quantity) =>
            $"MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ORM^O01|{control}|P|2.5\r" +
            "PID|1||HL7-PRD^^^HOSP^MR||Prod^Pat||19800101|M\r" +
            $"ORC|NW|{placer}|||||||||||ICU-PRD\r" +
            $"OBR|1|{placer}||RBC-HL7^Red cells\r" +
            $"TQ1|1|{quantity}";

        await using var c = _factory.Create();
        var first = await Processor(c).ProcessAsync(Product("CTRL-PRD-1", "PLACER-PRD-1", "2^U"));
        Assert.True(first.Accepted, first.Log.ErrorDetail);
        Assert.True((await Processor(c).ProcessAsync(Product("CTRL-PRD-2", "PLACER-PRD-2", "15^mL"))).Accepted);
        var bad = await Processor(c).ProcessAsync(Product("CTRL-PRD-3", "PLACER-PRD-3", "1.5^U"));
        Assert.False(bad.Accepted);
        Assert.Contains("not a whole number", bad.Log.ErrorDetail);

        var units = await c.Orders.Include(o => o.Lines).SingleAsync(o => o.OrderNumber == "PLACER-PRD-1");
        Assert.Equal(2, units.Lines.Count(l => l.LineCategory == OrderCategory.Product && l.RequestedVolumeMl == null));
        var aliquot = await c.Orders.Include(o => o.Lines).SingleAsync(o => o.OrderNumber == "PLACER-PRD-2");
        Assert.Equal(15, Assert.Single(aliquot.Lines, l => l.LineCategory == OrderCategory.Product).RequestedVolumeMl);
        Assert.False(await c.Orders.AnyAsync(o => o.OrderNumber == "PLACER-PRD-3"));
    }

    private static string AdtMerge(string controlId, string survivorMrn, string priorMrn, string last, string first) =>
        $"MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ADT^A40|{controlId}|P|2.5\r" +
        $"PID|1||{survivorMrn}^^^HOSP^MR||{last}^{first}||19800101|M\r" +
        $"MRG|{priorMrn}^^^HOSP^MR";

    private static string Orm(
        string controlId,
        string mrn,
        string placerId,
        string serviceId = "TS",
        string orderControl = "NW",
        string? priority = null)
    {
        var obrPriority = string.IsNullOrEmpty(priority) ? string.Empty : $"|{priority}";
        return $"MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ORM^O01|{controlId}|P|2.5\r" +
            $"PID|1||{mrn}^^^HOSP^MR||Doe^John\r" +
            $"ORC|{orderControl}|{placerId}\r" +
            $"OBR|1|{placerId}||{serviceId}^Service{obrPriority}";
    }

    private static string Oru(
        string controlId,
        string mrn,
        string placerId,
        string testCode,
        string value,
        string obxStatus = "F",
        string? accession = null)
    {
        var specimen = string.IsNullOrWhiteSpace(accession) ? string.Empty : $"SPM|1|{accession}\r";
        return $"MSH|^~\\&|ANALYZER|LAB|BBLIS|BB|20260530120000||ORU^R01|{controlId}|P|2.5\r" +
            $"PID|1||{mrn}^^^HOSP^MR||Doe^John\r" +
            $"ORC|RE|{placerId}\r" +
            $"OBR|1|{placerId}||{testCode}^{testCode}\r" +
            specimen +
            $"OBX|1|ST|{testCode}^{testCode}||{value}|||N|||{obxStatus}";
    }

    private static string Ras(string controlId, string mrn, string unitNumber) =>
        $"MSH|^~\\&|EPIC|HOSP|BBLIS|LAB|20260530120000||RAS^O17|{controlId}|P|2.5\r" +
        $"PID|1||{mrn}^^^HOSP^MR||Interface^Helen\r" +
        "PV1||I|4W Oncology\r" +
        $"RXA|0|1|20260530100000|20260530103000|CODE^RBC|300||||12345^Nurse^Pat|||||{unitNumber}";

    private async Task<(Patient Patient, BloodUnit Unit)> SeedIssuedUnitForBpamAsync(
        BloodBankDbContext context,
        string mrn,
        string unitNumber)
    {
        var patient = new Patient
        {
            MedicalRecordNumber = mrn,
            LastName = "Bpam",
            FirstName = "Iris",
            DateOfBirth = new DateOnly(1985, 6, 2),
            Sex = Sex.Female
        };
        context.Patients.Add(patient);
        await context.SaveChangesAsync();

        var product = new ProductType
        {
            ProductCode = $"RBC-{unitNumber}",
            Name = "Red Blood Cells",
            ComponentClass = ComponentClass.RedBloodCells
        };
        context.ProductTypes.Add(product);
        await context.SaveChangesAsync();

        var unit = new BloodUnit
        {
            UnitNumber = unitNumber,
            ProductTypeId = product.Id,
            Abo = AboGroup.O,
            RhD = RhType.Positive,
            ExpiresUtc = _factory.Clock.UtcNow.AddDays(10),
            Status = UnitStatus.Issued
        };
        context.BloodUnits.Add(unit);
        await context.SaveChangesAsync();

        context.Issues.Add(new Issue
        {
            BloodProductId = unit.Id,
            PatientId = patient.Id,
            IssuedUtc = _factory.Clock.UtcNow.AddHours(-2),
            IssuedBy = "tech2",
            IssuedToLocation = "4W",
            Status = IssueStatus.Issued
        });
        await context.SaveChangesAsync();
        return (patient, unit);
    }

    private async Task SeedLinkedOrderAsync(
        BloodBankDbContext context,
        string mrn,
        string accession,
        string placerId,
        string testCode)
    {
        var patient = new Patient
        {
            MedicalRecordNumber = mrn,
            LastName = "Oru",
            FirstName = "In",
            DateOfBirth = new DateOnly(1990, 1, 1),
            Sex = Sex.Unknown
        };
        context.Patients.Add(patient);
        await context.SaveChangesAsync();

        var location = new OrderingLocation { Code = $"BB-{placerId}", Name = "Blood Bank", IsActive = true };
        context.OrderingLocations.Add(location);
        await context.SaveChangesAsync();

        var encounter = new Encounter
        {
            PatientId = patient.Id,
            VisitNumber = $"VIS-{placerId}",
            Status = EncounterStatus.Active
        };
        context.Encounters.Add(encounter);
        await context.SaveChangesAsync();

        var specimen = new Specimen
        {
            AccessionNumber = accession,
            PatientId = patient.Id,
            EncounterId = encounter.Id,
            SpecimenType = "EDTA",
            CollectedUtc = _factory.Clock.UtcNow.AddHours(-1),
            Status = SpecimenStatus.Accepted
        };
        context.Specimens.Add(specimen);
        await context.SaveChangesAsync();

        var order = new Order
        {
            OrderNumber = placerId,
            PatientId = patient.Id,
            EncounterId = encounter.Id,
            OrderingLocationId = location.Id,
            TestCode = testCode,
            Status = OrderStatus.InProcess,
            OrderedUtc = _factory.Clock.UtcNow
        };
        context.Orders.Add(order);
        await context.SaveChangesAsync();

        context.OrderLines.Add(new OrderLine
        {
            OrderId = order.Id,
            LineNumber = 1,
            LineName = testCode,
            TestCode = testCode,
            ResultStatus = ResultStatus.Pending,
            IsActive = true
        });
        context.OrderSpecimens.Add(new OrderSpecimen
        {
            OrderId = order.Id,
            SpecimenId = specimen.Id,
            IsPrimary = true
        });
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task InboundAdt_CreatesPatient_AndAcksAccept()
    {
        await using var context = _factory.Create();
        var result = await Processor(context).ProcessAsync(Adt("CTRL-A1", "HL7-100", "Newman", "Pat"));

        Assert.True(result.Accepted);
        Assert.Equal("AA", result.AckCode);
        Assert.Equal(Hl7MessageStatus.Processed, result.Log.Status);

        var patient = await context.Patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == "HL7-100");
        Assert.NotNull(patient);
        Assert.Equal("Newman", patient!.LastName);

        // The ACK is itself a valid HL7 message echoing the control id.
        var ack = Hl7Parser.Parse(result.AckMessage);
        Assert.Equal("CTRL-A1", ack.Get("MSA-2"));
    }

    // TEST-BB-611: a newborn's ADT with PID-21 links the infant's chart to the registered mother (audited, noted in the
    // ACK); an unregistered mother or a refused link only adds a note; a different existing link is never replaced.
    [Fact]
    public async Task InboundAdt_Pid21_LinksTheNewbornToTheMother()
    {
        static string Newborn(string control, string mrn, string motherMrn) =>
            $"MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ADT^A04|{control}|P|2.5\r" +
            $"PID|1||{mrn}^^^HOSP^MR||Rivera^Baby||20260529|F" + new string('|', 13) + $"{motherMrn}^^^HOSP^MR";

        await using var context = _factory.Create();
        var mother = new Patient { MedicalRecordNumber = "HL7-MOM-21", LastName = "Rivera", FirstName = "Ana", DateOfBirth = new DateOnly(1994, 3, 14), Sex = Sex.Female };
        var other = new Patient { MedicalRecordNumber = "HL7-MOM-22", LastName = "Other", FirstName = "Mia", DateOfBirth = new DateOnly(1990, 1, 1), Sex = Sex.Female };
        context.Patients.AddRange(mother, other);
        await context.SaveChangesAsync();

        var linked = await Processor(context).ProcessAsync(Newborn("CTRL-P21-1", "HL7-BABY-21", "HL7-MOM-21"));
        Assert.True(linked.Accepted);
        Assert.Contains("Mother HL7-MOM-21 linked.", linked.AckMessage);
        var baby = await context.Patients.AsNoTracking().SingleAsync(p => p.MedicalRecordNumber == "HL7-BABY-21");
        Assert.Equal(mother.Id, baby.MotherPatientId);
        Assert.True(await context.AuditEvents.AnyAsync(a => a.EntityId == baby.Id && a.Reason == "Mother linked from ADT^A04 PID-21: HL7-MOM-21."));

        // The same mother again is quiet; another mother is flagged and the link kept.
        Assert.DoesNotContain("PID-21", (await Processor(context).ProcessAsync(Newborn("CTRL-P21-2", "HL7-BABY-21", "HL7-MOM-21"))).AckMessage);
        var conflict = await Processor(context).ProcessAsync(Newborn("CTRL-P21-3", "HL7-BABY-21", "HL7-MOM-22"));
        Assert.True(conflict.Accepted);
        Assert.Contains("linked to another mother", conflict.AckMessage);
        Assert.Equal(mother.Id, (await context.Patients.AsNoTracking().SingleAsync(p => p.Id == baby.Id)).MotherPatientId);

        var unknown = await Processor(context).ProcessAsync(Newborn("CTRL-P21-4", "HL7-BABY-23", "HL7-MOM-NOPE"));
        Assert.True(unknown.Accepted);
        Assert.Contains("is not registered here", unknown.AckMessage);
        Assert.Null((await context.Patients.AsNoTracking().SingleAsync(p => p.MedicalRecordNumber == "HL7-BABY-23")).MotherPatientId);

        // A "mother" born after the infant is refused, with a note; the message is still accepted.
        var refused = await Processor(context).ProcessAsync(Newborn("CTRL-P21-5", "HL7-MOM-21", "HL7-BABY-23"));
        Assert.True(refused.Accepted);
        Assert.Contains("not linked", refused.AckMessage);
    }

    [Fact]
    public async Task InboundAdt_WithPv1_CreatesVisitAndProvider()
    {
        await using var context = _factory.Create();
        var result = await Processor(context).ProcessAsync(AdtWithVisit("CTRL-VIS", "HL7-VIS", "Visit", "Patient", "VIS-9001"));
        Assert.True(result.Accepted);

        var enc = await context.Encounters.FirstOrDefaultAsync(e => e.VisitNumber == "VIS-9001");
        Assert.NotNull(enc);
        Assert.Equal("12345", (await context.OrderingProviders.FirstOrDefaultAsync(p => p.Id == enc!.AttendingProviderId))!.ProviderId);
    }

    // End-user testing pass 60: an ADT for one patient naming another patient's visit moved the visit to it. It is refused
    // (error queue), nothing applied; the owner's own message still updates it.
    [Fact]
    public async Task InboundAdt_VisitOfAnotherPatient_IsRefused()
    {
        await using var context = _factory.Create();
        Assert.True((await Processor(context).ProcessAsync(AdtWithVisit("CTRL-VO-1", "HL7-VO-A", "Owner", "Ann", "VIS-VO-1"))).Accepted);
        var owner = await context.Patients.AsNoTracking().SingleAsync(p => p.MedicalRecordNumber == "HL7-VO-A");

        var other = await Processor(context).ProcessAsync(AdtWithVisit("CTRL-VO-2", "HL7-VO-B", "Other", "Bea", "VIS-VO-1"));
        Assert.False(other.Accepted);
        Assert.Contains("ADT-VISIT-OTHER-PATIENT", other.AckMessage);
        Assert.Equal(owner.Id, (await context.Encounters.AsNoTracking().SingleAsync(e => e.VisitNumber == "VIS-VO-1")).PatientId);
        Assert.False(await context.Patients.AnyAsync(p => p.MedicalRecordNumber == "HL7-VO-B"));
        Assert.True(await context.InterfaceErrorQueue.AnyAsync(q => q.ErrorDetail.Contains("ADT-VISIT-OTHER-PATIENT")));

        Assert.True((await Processor(context).ProcessAsync(AdtWithVisit("CTRL-VO-3", "HL7-VO-A", "Owner", "Ann", "VIS-VO-1"))).Accepted);
    }

    [Fact]
    public async Task InboundAdt_Update_ChangesDemographicsWithoutDuplicating()
    {
        await using (var c1 = _factory.Create())
        {
            await Processor(c1).ProcessAsync(Adt("CTRL-U1", "HL7-200", "Before", "Name"));
        }

        await using (var c2 = _factory.Create())
        {
            var result = await Processor(c2).ProcessAsync(Adt("CTRL-U2", "HL7-200", "After", "Name", "A08"));
            Assert.True(result.Accepted);
        }

        await using var verify = _factory.Create();
        var patients = await verify.Patients.Where(p => p.MedicalRecordNumber == "HL7-200").ToListAsync();
        Assert.Single(patients);
        Assert.Equal("After", patients[0].LastName);
        var alias = Assert.Single(await verify.PatientIdentifiers.Where(i =>
            i.PatientId == patients[0].Id
            && i.IdentifierType == IdentityTokenType.PriorFullName).ToListAsync());
        Assert.Equal("Before, Name", alias.Value);
        Assert.True(await verify.AuditEvents.AnyAsync(a =>
            a.EntityId == patients[0].Id
            && a.Reason == PatientHistoricalAliasRule.AdtArchiveReason));
    }

    [Fact]
    public async Task InboundAdt_TakesTheMrRepetition_AndKeepsTheOthersAsExternalIdentifiers()
    {
        // TEST-BB-568
        const string pid3 = "EPI-77001^^^EPI^PI~HL7-PID3^^^HOSP^MR~ACCT-9^^^HOSP^AN";
        string Message(string control) =>
            $"MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ADT^A08|{control}|P|2.5\r" +
            $"PID|1||{pid3}||Pidthree^Pat||19800101|M";

        await using (var setup = _factory.Create())
        {
            Assert.True((await Processor(setup).ProcessAsync(Message("CTRL-PID3-1"))).Accepted);
            Assert.True((await Processor(setup).ProcessAsync(Message("CTRL-PID3-2"))).Accepted);
        }

        await using var context = _factory.Create();
        Assert.False(await context.Patients.AnyAsync(p => p.MedicalRecordNumber == "EPI-77001"));
        var patient = await context.Patients.SingleAsync(p => p.MedicalRecordNumber == "HL7-PID3");
        var identifiers = await context.PatientIdentifiers.Where(i => i.PatientId == patient.Id).ToListAsync();
        var external = Assert.Single(identifiers, i => i.IdentifierType == IdentityTokenType.Other);
        Assert.Equal("EPI-77001", external.Value);
        Assert.Equal("EPI PI", external.AssigningAuthority);
        Assert.Single(identifiers, i => i.IdentifierType == IdentityTokenType.AccountNumber && i.Value == "ACCT-9");
        Assert.True(await context.AuditEvents.AnyAsync(a =>
            a.EntityType == nameof(Patient) && a.EntityId == patient.Id && a.Reason != null && a.Reason.StartsWith("External identifiers recorded")));

        // TEST-BB-569: a new chart arriving with the same enterprise id says it is a possible duplicate.
        var second = await Processor(context).ProcessAsync(
            "MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ADT^A04|CTRL-PID3-3|P|2.5\r" +
            "PID|1||EPI-77001^^^EPI^PI~HL7-PID3B^^^HOSP^MR||Other^Name||19900101|F");
        Assert.True(second.Accepted);
        Assert.Contains("Possible duplicate: EPI-77001 is also on HL7-PID3", second.AckMessage);
        var newChart = await context.Patients.SingleAsync(p => p.MedicalRecordNumber == "HL7-PID3B");
        var copy = await context.PatientIdentifiers.SingleAsync(i => i.PatientId == newChart.Id && i.Value == "EPI-77001");
        Assert.Equal("EPI PI, also on HL7-PID3", copy.AssigningAuthority);
    }

    [Fact]
    public async Task InboundAdt_SparseA08_DoesNotArchiveWhenNameUnchanged()
    {
        await using (var setup = _factory.Create())
        {
            await Processor(setup).ProcessAsync(Adt("CTRL-ALIAS-1", "HL7-ALIAS", "Stable", "Pat"));
        }

        await using var context = _factory.Create();
        var sparse =
            "MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ADT^A08|CTRL-ALIAS-2|P|2.5\r" +
            "PID|1||HL7-ALIAS^^^HOSP^MR";
        Assert.True((await Processor(context).ProcessAsync(sparse)).Accepted);
        var patientId = (await context.Patients.SingleAsync(p => p.MedicalRecordNumber == "HL7-ALIAS")).Id;
        Assert.False(await context.PatientIdentifiers.AnyAsync(i =>
            i.PatientId == patientId
            && i.IdentifierType == IdentityTokenType.PriorFullName));
    }

    [Fact]
    public async Task InboundAdt_SparseA08_KeepsNameSexAndDateOfBirth()
    {
        await using (var setup = _factory.Create())
        {
            await Processor(setup).ProcessAsync(Adt("CTRL-SPARSE-1", "HL7-SPARSE", "Kept", "Helen"));
            var patient = await setup.Patients.SingleAsync(p => p.MedicalRecordNumber == "HL7-SPARSE");
            patient.Sex = Sex.Female;
            patient.MiddleName = "Ann";
            await setup.SaveChangesAsync();
        }

        await using var context = _factory.Create();
        var sparse =
            "MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ADT^A08|CTRL-SPARSE-2|P|2.5\r" +
            "PID|1||HL7-SPARSE^^^HOSP^MR";
        var result = await Processor(context).ProcessAsync(sparse);

        Assert.True(result.Accepted);
        var kept = await context.Patients.SingleAsync(p => p.MedicalRecordNumber == "HL7-SPARSE");
        Assert.Equal("Kept", kept.LastName);
        Assert.Equal("Helen", kept.FirstName);
        Assert.Equal("Ann", kept.MiddleName);
        Assert.Equal(Sex.Female, kept.Sex);
        Assert.Equal(new DateOnly(1980, 1, 1), kept.DateOfBirth);
    }

    [Fact]
    public async Task InboundAdt_A40_MergesPriorPatientIntoSurvivor()
    {
        await using (var setup = _factory.Create())
        {
            await Processor(setup).ProcessAsync(Adt("CTRL-M-S", "HL7-SURV", "Survivor", "Pat"));
            await Processor(setup).ProcessAsync(Adt("CTRL-M-D", "HL7-DUP", "Duplicate", "Pat"));
            var duplicate = await setup.Patients.FirstAsync(p => p.MedicalRecordNumber == "HL7-DUP");
            setup.AntibodyHistory.Add(new AntibodyHistory
            {
                PatientId = duplicate.Id,
                AntibodySpecificity = "anti-K",
                Status = AntibodyStatus.Identified,
                IsActive = true
            });
            setup.Encounters.Add(new Encounter
            {
                PatientId = duplicate.Id,
                VisitNumber = "VIS-MERGE-1",
                EncounterType = EncounterType.Inpatient,
                Status = EncounterStatus.Active,
                AdmitUtc = _factory.Clock.UtcNow,
                SourceSystem = "HL7"
            });
            await setup.SaveChangesAsync();
        }

        await using var context = _factory.Create();
        var result = await Processor(context).ProcessAsync(AdtMerge("CTRL-M40", "HL7-SURV", "HL7-DUP", "Survivor", "Pat"));
        Assert.True(result.Accepted);
        Assert.Contains("merged", result.AckMessage, StringComparison.OrdinalIgnoreCase);

        var survivor = await context.Patients.FirstAsync(p => p.MedicalRecordNumber == "HL7-SURV");
        var loser = await context.Patients.FirstAsync(p => p.MedicalRecordNumber == "HL7-DUP");
        Assert.Equal(PatientStatus.Merged, loser.Status);
        Assert.Equal(survivor.Id, loser.MergedIntoPatientId);
        Assert.True(await context.AntibodyHistory.AnyAsync(
            a => a.PatientId == survivor.Id && a.AntibodySpecificity == "anti-K"));
        Assert.True(await context.PatientIdentifiers.AnyAsync(
            i => i.PatientId == survivor.Id
                 && i.IdentifierType == IdentityTokenType.PriorMedicalRecordNumber
                 && i.Value == "HL7-DUP"));
        Assert.True(await context.Encounters.AnyAsync(e => e.VisitNumber == "VIS-MERGE-1" && e.PatientId == survivor.Id));
    }

    [Fact]
    public async Task InboundAdt_A40_DiscordantAbo_IsApplicationError()
    {
        await using (var setup = _factory.Create())
        {
            await Processor(setup).ProcessAsync(Adt("CTRL-ABO-S", "HL7-ABO-S", "Type", "One"));
            await Processor(setup).ProcessAsync(Adt("CTRL-ABO-D", "HL7-ABO-D", "Type", "Two"));
            var survivor = await setup.Patients.FirstAsync(p => p.MedicalRecordNumber == "HL7-ABO-S");
            var duplicate = await setup.Patients.FirstAsync(p => p.MedicalRecordNumber == "HL7-ABO-D");
            setup.PatientBloodTypeHistory.AddRange(
                new PatientBloodTypeHistory
                {
                    PatientId = survivor.Id,
                    Abo = AboGroup.O,
                    RhD = RhType.Positive,
                    IsCurrent = true,
                    Source = BloodTypeSource.TestResult
                },
                new PatientBloodTypeHistory
                {
                    PatientId = duplicate.Id,
                    Abo = AboGroup.A,
                    RhD = RhType.Positive,
                    IsCurrent = true,
                    Source = BloodTypeSource.TestResult
                });
            await setup.SaveChangesAsync();
        }

        await using var context = _factory.Create();
        var result = await Processor(context).ProcessAsync(AdtMerge("CTRL-ABO-M", "HL7-ABO-S", "HL7-ABO-D", "Type", "One"));
        Assert.False(result.Accepted);
        Assert.Equal("AE", result.AckCode);
        var loser = await context.Patients.FirstAsync(p => p.MedicalRecordNumber == "HL7-ABO-D");
        Assert.NotEqual(PatientStatus.Merged, loser.Status);
    }

    [Fact]
    public async Task InboundAdt_A08OnPriorMrn_AfterMerge_UpdatesSurvivor()
    {
        await using (var setup = _factory.Create())
        {
            await Processor(setup).ProcessAsync(Adt("CTRL-F1", "HL7-CANON", "Canon", "Pat"));
            await Processor(setup).ProcessAsync(Adt("CTRL-F2", "HL7-ALIAS", "Alias", "Pat"));
            await Processor(setup).ProcessAsync(AdtMerge("CTRL-F3", "HL7-CANON", "HL7-ALIAS", "Canon", "Pat"));
        }

        await using var context = _factory.Create();
        var result = await Processor(context).ProcessAsync(Adt("CTRL-F4", "HL7-ALIAS", "Resolved", "Pat", "A08"));
        Assert.True(result.Accepted);

        var survivor = await context.Patients.FirstAsync(p => p.MedicalRecordNumber == "HL7-CANON");
        var loser = await context.Patients.FirstAsync(p => p.MedicalRecordNumber == "HL7-ALIAS");
        Assert.Equal("Resolved", survivor.LastName);
        Assert.Equal("Alias", loser.LastName);
        Assert.Equal(PatientStatus.Merged, loser.Status);
    }

    [Fact]
    public async Task InboundAdt_A08OnMergedMrn_WithoutMergeService_UpdatesSurvivor()
    {
        await using (var setup = _factory.Create())
        {
            var surviving = new Patient
            {
                MedicalRecordNumber = "HL7-FB-SURV",
                LastName = "Survivor",
                FirstName = "Pat",
                DateOfBirth = new DateOnly(1980, 1, 1)
            };
            var losing = new Patient
            {
                MedicalRecordNumber = "HL7-FB-LOSE",
                LastName = "Loser",
                FirstName = "Pat",
                DateOfBirth = new DateOnly(1980, 1, 1),
                Status = PatientStatus.Merged
            };
            setup.Patients.AddRange(surviving, losing);
            await setup.SaveChangesAsync();
            losing.MergedIntoPatientId = surviving.Id;
            await setup.SaveChangesAsync();
        }

        await using var context = _factory.Create();
        var result = await Processor(context, withMerge: false)
            .ProcessAsync(Adt("CTRL-FB", "HL7-FB-LOSE", "Followed", "Pat", "A08"));
        Assert.True(result.Accepted);

        var followed = await context.Patients.FirstAsync(p => p.MedicalRecordNumber == "HL7-FB-SURV");
        var retired = await context.Patients.FirstAsync(p => p.MedicalRecordNumber == "HL7-FB-LOSE");
        Assert.Equal("Followed", followed.LastName);
        Assert.Equal("Loser", retired.LastName);
    }

    [Fact]
    public async Task InboundAdt_A11_CancelsExistingVisit()
    {
        await using (var setup = _factory.Create())
        {
            await Processor(setup).ProcessAsync(AdtWithVisit("CTRL-C1", "HL7-CAN", "Cancel", "Visit", "VIS-CAN-1"));
        }

        await using var context = _factory.Create();
        var result = await Processor(context).ProcessAsync(AdtWithVisit("CTRL-C2", "HL7-CAN", "Cancel", "Visit", "VIS-CAN-1", "A11"));
        Assert.True(result.Accepted);

        var visit = await context.Encounters.FirstAsync(e => e.VisitNumber == "VIS-CAN-1");
        Assert.Equal(EncounterStatus.Cancelled, visit.Status);
    }

    [Fact]
    public async Task InboundAdt_DuplicateControlId_IsAcknowledgedButNotReprocessed()
    {
        await using (var c1 = _factory.Create())
        {
            await Processor(c1).ProcessAsync(Adt("CTRL-DUP", "HL7-300", "First", "One"));
        }

        await using (var c2 = _factory.Create())
        {
            // Same control id, different demographics: must be ignored (idempotent).
            var result = await Processor(c2).ProcessAsync(Adt("CTRL-DUP", "HL7-300", "ShouldNotApply", "Two"));
            Assert.True(result.Accepted);
            Assert.Contains("Duplicate", result.Log.ErrorDetail);
        }

        await using var verify = _factory.Create();
        var patient = await verify.Patients.FirstAsync(p => p.MedicalRecordNumber == "HL7-300");
        Assert.Equal("First", patient.LastName);
    }

    // End-user testing pass 61: an order message naming another patient's order number is refused, nothing applied: a new
    // order is not "already exists" for the wrong patient, and a cancel does not cancel the other patient's order.
    [Fact]
    public async Task InboundOrm_OrderOfAnotherPatient_IsRefused()
    {
        await using (var c1 = _factory.Create())
        {
            await Processor(c1).ProcessAsync(Adt("CTRL-PO-ADT1", "HL7-PO-A", "Owner", "Ann"));
            await Processor(c1).ProcessAsync(Adt("CTRL-PO-ADT2", "HL7-PO-B", "Other", "Bea"));
            if (!await c1.OrderingLocations.AnyAsync(l => l.Code == "ED"))
            {
                c1.OrderingLocations.Add(new OrderingLocation { Code = "ED", Name = "ED", IsActive = true });
                await c1.SaveChangesAsync();
            }

            Assert.True((await Processor(c1).ProcessAsync(Orm("CTRL-PO-NW1", "HL7-PO-A", "PLACER-PO-1", "XM"))).Accepted);
        }

        await using var context = _factory.Create();
        var duplicate = await Processor(context).ProcessAsync(Orm("CTRL-PO-NW2", "HL7-PO-B", "PLACER-PO-1", "XM"));
        Assert.False(duplicate.Accepted);
        Assert.Contains("ORM-PLACER-OTHER-PATIENT", duplicate.AckMessage);

        var cancel = await Processor(context).ProcessAsync(Orm("CTRL-PO-CA", "HL7-PO-B", "PLACER-PO-1", "XM", "CA"));
        Assert.False(cancel.Accepted);
        Assert.Contains("ORM-PLACER-OTHER-PATIENT", cancel.AckMessage);

        var order = await context.Orders.AsNoTracking().SingleAsync(o => o.OrderNumber == "PLACER-PO-1");
        Assert.NotEqual(OrderStatus.Cancelled, order.Status);
        Assert.Equal((await context.Patients.AsNoTracking().SingleAsync(p => p.MedicalRecordNumber == "HL7-PO-A")).Id, order.PatientId);
    }

    [Fact]
    public async Task InboundOrm_CreatesOrder_WhenPatientExists()
    {
        await using (var c1 = _factory.Create())
        {
            await Processor(c1).ProcessAsync(Adt("CTRL-O-ADT", "HL7-400", "Order", "Patient"));
            if (!await c1.OrderingLocations.AnyAsync(l => l.Code == "ED"))
            {
                c1.OrderingLocations.Add(new OrderingLocation { Code = "ED", Name = "ED", IsActive = true });
                await c1.SaveChangesAsync();
            }
        }

        await using var context = _factory.Create();
        var result = await Processor(context).ProcessAsync(Orm("CTRL-O1", "HL7-400", "PLACER-400", "XM"));

        Assert.True(result.Accepted);
        var order = await context.Orders.FirstOrDefaultAsync(o => o.OrderNumber == "PLACER-400");
        Assert.NotNull(order);
        Assert.Equal(OrderType.Crossmatch, order!.OrderType);
        Assert.Equal(OrderSource.Hl7, order.Source);
        var line = await context.OrderLines.FirstAsync(l => l.OrderId == order.Id && l.IsActive);
        Assert.Equal("XM", line.TestCode);
        Assert.True(order.EncounterId > 0);
        Assert.True(order.OrderingLocationId > 0);
        Assert.Equal(OrderPriority.Routine, order.Priority);
    }

    [Fact]
    public async Task InboundOrm_StatPriority_CreatesStatOrder()
    {
        await using (var setup = _factory.Create())
        {
            await Processor(setup).ProcessAsync(Adt("CTRL-STAT-ADT", "HL7-STAT", "Stat", "Order"));
            if (!await setup.OrderingLocations.AnyAsync(l => l.Code == "ED"))
            {
                setup.OrderingLocations.Add(new OrderingLocation { Code = "ED", Name = "ED", IsActive = true });
                await setup.SaveChangesAsync();
            }
        }

        await using var context = _factory.Create();
        var result = await Processor(context).ProcessAsync(
            Orm("CTRL-STAT", "HL7-STAT", "PLACER-STAT", "TS", "NW", "S"));

        Assert.True(result.Accepted);
        var order = await context.Orders.SingleAsync(o => o.OrderNumber == "PLACER-STAT");
        Assert.Equal(OrderPriority.Stat, order.Priority);
    }

    [Fact]
    public async Task InboundOrm_HoldReleaseAndDiscontinue_UpdateExistingOrder()
    {
        await using (var setup = _factory.Create())
        {
            await Processor(setup).ProcessAsync(Adt("CTRL-ORC-ADT", "HL7-ORC", "Control", "Order"));
            if (!await setup.OrderingLocations.AnyAsync(l => l.Code == "ED"))
            {
                setup.OrderingLocations.Add(new OrderingLocation { Code = "ED", Name = "ED", IsActive = true });
                await setup.SaveChangesAsync();
            }
            var created = await Processor(setup).ProcessAsync(Orm("CTRL-ORC-NW", "HL7-ORC", "PLACER-ORC", "XM"));
            Assert.True(created.Accepted);
        }

        await using (var holdCtx = _factory.Create())
        {
            var held = await Processor(holdCtx).ProcessAsync(
                Orm("CTRL-ORC-HD", "HL7-ORC", "PLACER-ORC", "XM", "HD"));
            Assert.True(held.Accepted);
            Assert.Equal(OrderStatus.OnHold, (await holdCtx.Orders.SingleAsync(o => o.OrderNumber == "PLACER-ORC")).Status);
        }

        await using (var releaseCtx = _factory.Create())
        {
            var released = await Processor(releaseCtx).ProcessAsync(
                Orm("CTRL-ORC-RL", "HL7-ORC", "PLACER-ORC", "XM", "RL"));
            Assert.True(released.Accepted);
            Assert.Equal(OrderStatus.InProcess, (await releaseCtx.Orders.SingleAsync(o => o.OrderNumber == "PLACER-ORC")).Status);
        }

        await using (var dcCtx = _factory.Create())
        {
            var discontinued = await Processor(dcCtx).ProcessAsync(
                Orm("CTRL-ORC-DC", "HL7-ORC", "PLACER-ORC", "XM", "DC"));
            Assert.True(discontinued.Accepted);
            var order = await dcCtx.Orders.SingleAsync(o => o.OrderNumber == "PLACER-ORC");
            Assert.Equal(OrderStatus.Discontinued, order.Status);
            Assert.Equal(FulfillmentStatus.Cancelled, order.FulfillmentStatus);
        }

        await using var deny = _factory.Create();
        var holdClosed = await Processor(deny).ProcessAsync(
            Orm("CTRL-ORC-HD2", "HL7-ORC", "PLACER-ORC", "XM", "HD"));
        Assert.False(holdClosed.Accepted);
        Assert.Equal("AE", holdClosed.AckCode);
    }

    [Fact]
    public async Task InboundOrm_UnknownPatient_ProducesApplicationErrorAndQueuesIt()
    {
        await using var context = _factory.Create();
        var result = await Processor(context).ProcessAsync(Orm("CTRL-O-ERR", "MISSING-MRN", "PLACER-999"));

        Assert.False(result.Accepted);
        Assert.Equal("AE", result.AckCode);
        Assert.Equal(Hl7MessageStatus.Errored, result.Log.Status);

        var queued = await context.InterfaceErrorQueue.AnyAsync(e => e.Hl7MessageId == result.Log.Id && !e.Resolved);
        Assert.True(queued);
        Assert.Equal("CTRL-O-ERR", result.Log.MessageControlId);
        Assert.Equal("ORM", result.Log.MessageType);
        Assert.True(Hl7MessageIdentity.TryRead(result.Log.RawMessage, out var identity));
        Assert.Equal("MISSING-MRN", identity.MedicalRecordNumber);
        Assert.Equal("Doe, John", identity.DisplayName);
        Assert.Equal("PLACER-999", identity.PlacerOrderNumber);
        Assert.Equal("TS", identity.TestCode);
    }

    [Fact]
    public async Task Replay_AfterPatientExists_ResolvesMappingError()
    {
        long messageId;
        await using (var c = _factory.Create())
        {
            var failed = await Processor(c).ProcessAsync(Orm("CTRL-O-FIX", "HL7-O-FIX", "PLACER-FIX"));
            Assert.False(failed.Accepted);
            messageId = failed.Log.Id;
            Assert.True(await c.InterfaceErrorQueue.AnyAsync(e => e.Hl7MessageId == messageId && !e.Resolved));
        }

        await using (var c = _factory.Create())
        {
            var registered = await Processor(c).ProcessAsync(Adt("CTRL-O-FIX-ADT", "HL7-O-FIX", "Mapped", "Pat"));
            Assert.True(registered.Accepted);
            if (!await c.OrderingLocations.AnyAsync(l => l.Code == "ED"))
            {
                c.OrderingLocations.Add(new OrderingLocation { Code = "ED", Name = "ED", IsActive = true });
                await c.SaveChangesAsync();
            }

            var replay = await Processor(c).ReplayAsync(messageId);
            Assert.NotNull(replay);
            Assert.True(replay!.Accepted, replay.AckMessage);
        }

        await using var verify = _factory.Create();
        var original = Assert.Single(await verify.InterfaceErrorQueue.Where(e => e.Hl7MessageId == messageId).ToListAsync());
        Assert.True(original.Resolved);
        Assert.False(string.IsNullOrWhiteSpace(original.ResolvedBy));
        Assert.NotNull(original.ResolvedUtc);
        // TEST-BB-399: a replay that applies records why the error closed, and audits it.
        Assert.Equal(Hl7InboundProcessor.ReplayResolutionNote, original.ResolutionNote);
        Assert.True(await verify.AuditEvents.AnyAsync(e => e.EventType == AuditEventType.Interface
            && e.EntityType == nameof(InterfaceErrorQueueItem) && e.EntityId == original.Id
            && e.Reason == Hl7InboundProcessor.ReplayResolutionNote));
        Assert.True(await verify.Orders.AnyAsync(o => o.OrderNumber == "PLACER-FIX"));
    }

    [Fact]
    public async Task MalformedMessage_IsRejectedWithNak_AndLoggedErrored()
    {
        await using var context = _factory.Create();
        var result = await Processor(context).ProcessAsync("this is not HL7");

        Assert.False(result.Accepted);
        Assert.Equal("AR", result.AckCode);
        Assert.Equal(Hl7MessageStatus.Errored, result.Log.Status);
    }

    [Fact]
    public async Task Replay_AlreadyApplied_DoesNotRunAgain()
    {
        long messageId;
        await using (var c1 = _factory.Create())
        {
            var result = await Processor(c1).ProcessAsync(Adt("CTRL-RP", "HL7-500", "Replay", "Me"));
            Assert.True(result.Accepted);
            messageId = result.Log.Id;
            var patient = await c1.Patients.SingleAsync(p => p.MedicalRecordNumber == "HL7-500");
            patient.LastName = "Kept";
            await c1.SaveChangesAsync();
        }

        await using (var c2 = _factory.Create())
        {
            var replay = await Processor(c2).ReplayAsync(messageId);
            Assert.NotNull(replay);
            Assert.False(replay!.Accepted);
            Assert.Equal(Hl7InboundProcessor.AlreadyAppliedMessage, replay.AckMessage);
            Assert.Equal(messageId, replay.Log.Id);
        }

        await using var verify = _factory.Create();
        var patients = await verify.Patients.Where(p => p.MedicalRecordNumber == "HL7-500").ToListAsync();
        var chart = Assert.Single(patients);
        Assert.Equal("Kept", chart.LastName);
        Assert.Equal(1, await verify.Hl7Messages.CountAsync(m => m.MessageControlId == "CTRL-RP"));
    }

    [Fact]
    public async Task Replay_ErroredCopy_WhenSiblingAlreadyApplied_DoesNotRunAgain()
    {
        long erroredId;
        await using (var c = _factory.Create())
        {
            var now = _factory.Clock.UtcNow;
            var errored = new Hl7MessageLog
            {
                Direction = Hl7Direction.Inbound,
                MessageType = "ADT",
                TriggerEvent = "A01",
                MessageControlId = "CTRL-SIB",
                RawMessage = Adt("CTRL-SIB", "HL7-SIB", "Later", "Copy"),
                Status = Hl7MessageStatus.Errored,
                ReceivedUtc = now.AddMinutes(-5),
                ErrorDetail = "Earlier copy failed."
            };
            c.Hl7Messages.Add(errored);
            c.Hl7Messages.Add(new Hl7MessageLog
            {
                Direction = Hl7Direction.Inbound,
                MessageType = "ADT",
                TriggerEvent = "A01",
                MessageControlId = "CTRL-SIB",
                RawMessage = "already applied",
                Status = Hl7MessageStatus.Processed,
                ReceivedUtc = now,
                ProcessedUtc = now
            });
            c.InterfaceErrorQueue.Add(new InterfaceErrorQueueItem
            {
                Hl7Message = errored,
                ErrorType = "Mapping",
                ErrorDetail = "Earlier copy failed.",
                Resolved = false
            });
            await c.SaveChangesAsync();
            erroredId = errored.Id;

            var replay = await Processor(c).ReplayAsync(erroredId);
            Assert.NotNull(replay);
            Assert.False(replay!.Accepted);
            Assert.Equal(Hl7InboundProcessor.AlreadyAppliedMessage, replay.AckMessage);
            Assert.Equal(erroredId, replay.Log.Id);
        }

        await using var verify = _factory.Create();
        Assert.False(await verify.Patients.AnyAsync(p => p.MedicalRecordNumber == "HL7-SIB"));
        Assert.Equal(Hl7MessageStatus.Errored, (await verify.Hl7Messages.SingleAsync(m => m.Id == erroredId)).Status);
        Assert.Equal(2, await verify.Hl7Messages.CountAsync(m => m.MessageControlId == "CTRL-SIB"));
        Assert.True(await verify.InterfaceErrorQueue.AnyAsync(e => e.Hl7MessageId == erroredId && !e.Resolved));
    }

    [Fact]
    public async Task Replay_WhenEndpointDisallows_DoesNotReprocess()
    {
        long messageId;
        await using (var c = _factory.Create())
        {
            var endpoint = new InterfaceEndpoint
            {
                Name = "ZZZ replay off",
                Direction = Hl7Direction.Inbound,
                InterfaceType = InterfaceType.Adt,
                MessageTypes = "ZZZ",
                IsEnabled = false,
                ReplayAllowed = false
            };
            c.InterfaceEndpoints.Add(endpoint);
            await c.SaveChangesAsync();

            var first = await Processor(c).ProcessAsync(Adt("CTRL-NOREPLAY", "HL7-NR", "No", "Replay"), endpoint.Id);
            Assert.True(first.Accepted, first.AckMessage);
            messageId = first.Log.Id;

            var patient = await c.Patients.SingleAsync(p => p.MedicalRecordNumber == "HL7-NR");
            patient.LastName = "Corrected";
            await c.SaveChangesAsync();

            var replay = await Processor(c).ReplayAsync(messageId);
            Assert.NotNull(replay);
            Assert.False(replay!.Accepted);
            Assert.Equal(Hl7InboundProcessor.ReplayDisabledMessage, replay.AckMessage);
            Assert.Equal(messageId, replay.Log.Id);
        }

        await using var verify = _factory.Create();
        var still = await verify.Patients.SingleAsync(p => p.MedicalRecordNumber == "HL7-NR");
        Assert.Equal("Corrected", still.LastName);
        Assert.Equal(1, await verify.Hl7Messages.CountAsync(m => m.MessageControlId == "CTRL-NOREPLAY"));
    }

    [Fact]
    public async Task ResolveQueueItem_ClearsTheRow_WithoutReprocessing()
    {
        long errorId;
        long messageId;
        await using (var c = _factory.Create())
        {
            var first = await Processor(c).ProcessAsync(Adt("CTRL-RESOLVE", "HL7-RES", "Keep", "Name"));
            Assert.True(first.Accepted, first.AckMessage);
            messageId = first.Log.Id;
            var patient = await c.Patients.SingleAsync(p => p.MedicalRecordNumber == "HL7-RES");
            patient.LastName = "Corrected";
            var error = new InterfaceErrorQueueItem
            {
                Hl7MessageId = messageId,
                ErrorType = "Mapping",
                ErrorDetail = "Handled on the chart."
            };
            c.InterfaceErrorQueue.Add(error);
            await c.SaveChangesAsync();
            errorId = error.Id;

            var blank = await Processor(c).ResolveQueueItemAsync(errorId, "  ");
            Assert.False(blank.Succeeded);
            Assert.Equal(Hl7InboundProcessor.ResolveReasonRequired, blank.Error);

            var resolved = await Processor(c).ResolveQueueItemAsync(errorId, "Entered on the chart.");
            Assert.True(resolved.Succeeded, resolved.Error);
            Assert.True(resolved.Value!.Resolved);
            Assert.NotNull(resolved.Value.ResolvedUtc);
        }

        await using var verify = _factory.Create();
        var row = await verify.InterfaceErrorQueue.SingleAsync(e => e.Id == errorId);
        Assert.True(row.Resolved);
        Assert.Equal("Entered on the chart.", row.ResolutionNote);
        var still = await verify.Patients.SingleAsync(p => p.MedicalRecordNumber == "HL7-RES");
        Assert.Equal("Corrected", still.LastName);
        Assert.Equal(1, await verify.Hl7Messages.CountAsync(m => m.MessageControlId == "CTRL-RESOLVE"));
        Assert.Contains(verify.AuditEvents, e =>
            e.EventType == AuditEventType.Interface
            && e.EntityId == errorId
            && e.Reason == "Entered on the chart.");
    }

    [Fact]
    public async Task Outbound_QueuesVerifiedResultAsValidOru()
    {
        long resultId;
        await using (var setup = _factory.Create())
        {
            var patient = new Patient
            {
                MedicalRecordNumber = "HL7-600",
                LastName = "Result",
                FirstName = "Out",
                DateOfBirth = new DateOnly(1990, 6, 1),
                Sex = Sex.Female
            };
            setup.Patients.Add(patient);
            await setup.SaveChangesAsync();

            var specimen = new Specimen
            {
                AccessionNumber = "ACC-HL7-600",
                PatientId = patient.Id,
                SpecimenType = "EDTA",
                CollectedUtc = _factory.Clock.UtcNow.AddHours(-1),
                Status = SpecimenStatus.Accepted
            };
            setup.Specimens.Add(specimen);
            await setup.SaveChangesAsync();

            var result = new TestResult
            {
                PatientId = patient.Id,
                SpecimenId = specimen.Id,
                TestCode = "ABORH",
                Value = "A POS",
                Status = ResultStatus.Verified,
                VerifiedBy = "tech",
                VerifiedUtc = _factory.Clock.UtcNow
            };
            setup.TestResults.Add(result);
            await setup.SaveChangesAsync();
            resultId = result.Id;
        }

        await using var context = _factory.Create();
        var outcome = await Outbound(context).QueueResultMessageAsync(resultId);

        Assert.True(outcome.Succeeded);
        Assert.Equal(Hl7Direction.Outbound, outcome.Value!.Direction);

        var oru = Hl7Parser.Parse(outcome.Value.RawMessage);
        Assert.Equal("ORU", oru.MessageType);
        Assert.Equal("HL7-600", oru.Get("PID-3-1"));
        Assert.Equal("A POS", oru.Get("OBX-5"));
    }

    [Fact]
    public async Task InboundAdt_HonorsCustomMrnMapping()
    {
        long endpointId;
        await using (var setup = _factory.Create())
        {
            var endpoint = new InterfaceEndpoint
            {
                Name = "Meditech ADT",
                InterfaceType = InterfaceType.Adt,
                Direction = Hl7Direction.Inbound,
                Transport = InterfaceTransport.File,
                MessageTypes = "ADT",
                VendorCode = InterfaceVendorCodes.Meditech,
                MappingMode = InterfaceMappingMode.Custom,
                IsEnabled = false
            };
            setup.InterfaceEndpoints.Add(endpoint);
            await setup.SaveChangesAsync();
            setup.InterfaceFieldMappings.Add(new InterfaceFieldMapping
            {
                EndpointId = endpoint.Id,
                DataItemKey = InterfaceDataItemKeys.PatientMrn,
                Hl7Path = "PID-2",
                IsRequired = true
            });
            await setup.SaveChangesAsync();
            endpointId = endpoint.Id;
        }

        await using var context = _factory.Create();
        var raw =
            "MSH|^~\\&|MEDITECH|HOSP|BBLIS|LAB|20260530120000||ADT^A08|CTRL-MAP|P|2.5\r" +
            "PID|1|MAP-MRN||IGNORED^^^HOSP^MR||Mapped^Pat||19800101|M";
        var result = await Processor(context).ProcessAsync(raw, endpointId);

        Assert.True(result.Accepted);
        var patient = await context.Patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == "MAP-MRN");
        Assert.NotNull(patient);
        Assert.Null(await context.Patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == "IGNORED"));
    }

    [Fact]
    public async Task InboundAdt_TranslatesValues_WhenEnabledEndpointExists()
    {
        await using (var setup = _factory.Create())
        {
            setup.InterfaceEndpoints.Add(new InterfaceEndpoint
            {
                Name = "Enabled ADT",
                InterfaceType = InterfaceType.Adt,
                Direction = Hl7Direction.Inbound,
                Transport = InterfaceTransport.File,
                MessageTypes = "ADT",
                IsEnabled = true
            });
            setup.InterfaceValueTranslations.Add(new InterfaceValueTranslation
            {
                DataItemKey = InterfaceDataItemKeys.PatientSex,
                InternalValue = "F",
                ExternalValue = "FEMALE",
                Direction = InterfaceTranslationDirection.Both
            });
            await setup.SaveChangesAsync();
        }

        await using var context = _factory.Create();
        var raw =
            "MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ADT^A08|CTRL-TX|P|2.5\r" +
            "PID|1||HL7-TX^^^HOSP^MR||Translated^Pat||19800101|FEMALE";
        var result = await Processor(context).ProcessAsync(raw);

        Assert.True(result.Accepted);
        var patient = await context.Patients.FirstAsync(p => p.MedicalRecordNumber == "HL7-TX");
        Assert.Equal(Sex.Female, patient.Sex);
    }

    [Fact]
    public async Task InboundAdt_DoesNotTranslate_WhenEndpointIsDisabled()
    {
        long endpointId;
        await using (var setup = _factory.Create())
        {
            var endpoint = new InterfaceEndpoint
            {
                Name = "Disabled ADT",
                InterfaceType = InterfaceType.Adt,
                Direction = Hl7Direction.Inbound,
                Transport = InterfaceTransport.File,
                MessageTypes = "ADT",
                IsEnabled = false
            };
            setup.InterfaceEndpoints.Add(endpoint);
            setup.InterfaceValueTranslations.Add(new InterfaceValueTranslation
            {
                DataItemKey = InterfaceDataItemKeys.PatientSex,
                InternalValue = "F",
                ExternalValue = "XXFEMALE",
                Direction = InterfaceTranslationDirection.Both
            });
            await setup.SaveChangesAsync();
            endpointId = endpoint.Id;
        }

        await using var context = _factory.Create();
        var raw =
            "MSH|^~\\&|EHR|HOSP|BBLIS|LAB|20260530120000||ADT^A08|CTRL-NOTX|P|2.5\r" +
            "PID|1||HL7-NOTX^^^HOSP^MR||Plain^Pat||19800101|XXFEMALE";
        var result = await Processor(context).ProcessAsync(raw, endpointId);

        Assert.True(result.Accepted);
        var patient = await context.Patients.FirstAsync(p => p.MedicalRecordNumber == "HL7-NOTX");
        Assert.Equal(Sex.Unknown, patient.Sex);
    }

    [Fact]
    public async Task Outbound_TranslatesInternalResultValue()
    {
        long resultId;
        await using (var setup = _factory.Create())
        {
            var patient = new Patient
            {
                MedicalRecordNumber = "HL7-TX-OUT",
                LastName = "Out",
                FirstName = "Tx",
                DateOfBirth = new DateOnly(1990, 6, 1),
                Sex = Sex.Female
            };
            setup.Patients.Add(patient);
            await setup.SaveChangesAsync();

            var specimen = new Specimen
            {
                AccessionNumber = "ACC-HL7-TX-OUT",
                PatientId = patient.Id,
                SpecimenType = "EDTA",
                CollectedUtc = _factory.Clock.UtcNow.AddHours(-1),
                Status = SpecimenStatus.Accepted
            };
            setup.Specimens.Add(specimen);
            await setup.SaveChangesAsync();

            var result = new TestResult
            {
                PatientId = patient.Id,
                SpecimenId = specimen.Id,
                TestCode = "ABORH",
                Value = "TX-A-POS",
                Status = ResultStatus.Verified,
                VerifiedBy = "tech",
                VerifiedUtc = _factory.Clock.UtcNow
            };
            setup.TestResults.Add(result);
            setup.InterfaceValueTranslations.Add(new InterfaceValueTranslation
            {
                DataItemKey = InterfaceDataItemKeys.ResultValue,
                InternalValue = "TX-A-POS",
                ExternalValue = "A+TX",
                Direction = InterfaceTranslationDirection.Outbound
            });
            await setup.SaveChangesAsync();
            resultId = result.Id;
        }

        await using var context = _factory.Create();
        var outcome = await Outbound(context).QueueResultMessageAsync(resultId);
        Assert.True(outcome.Succeeded, outcome.Error);
        var oru = Hl7Parser.Parse(outcome.Value!.RawMessage);
        Assert.Equal("A+TX", oru.Get("OBX-5"));
    }

    [Fact]
    public async Task OutboundSender_TransmitsQueuedMessage_AndRecordsAa()
    {
        var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;

        long messageId;
        await using (var setup = _factory.Create())
        {
            setup.InterfaceEndpoints.Add(new InterfaceEndpoint
            {
                Name = "EHR-ORU",
                Direction = Hl7Direction.Outbound,
                Transport = InterfaceTransport.Mllp,
                InterfaceType = InterfaceType.Results,
                Host = "127.0.0.1",
                Port = port,
                IsEnabled = true,
                AckTimeoutSeconds = 5,
                MessageTypes = "ORU"
            });
            var log = new Hl7MessageLog
            {
                Direction = Hl7Direction.Outbound,
                MessageType = "ORU",
                TriggerEvent = "R01",
                MessageControlId = "OUT-SEND-1",
                RawMessage = "MSH|^~\\&|BBLIS|LAB|EHR|HOSP|20260530120000||ORU^R01|OUT-SEND-1|P|2.5\rPID|1||MRN1",
                Status = Hl7MessageStatus.Received,
                ReceivedUtc = _factory.Clock.UtcNow
            };
            setup.Hl7Messages.Add(log);
            await setup.SaveChangesAsync();
            messageId = log.Id;
        }

        var accept = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            var buffer = new byte[8192];
            var read = await stream.ReadAsync(buffer);
            var frames = BloodBankLIS.HL7.Mllp.MllpFraming.Extract(buffer.AsSpan(0, read), out _);
            var inbound = Hl7Parser.Parse(frames[0]);
            var ack = Hl7AckBuilder.BuildAck(inbound, AckCode.Accept, "ok", "ACK-SEND", _factory.Clock.UtcNow);
            await stream.WriteAsync(BloodBankLIS.HL7.Mllp.MllpFraming.Wrap(ack));
        });

        await using (var context = _factory.Create())
        {
            var sender = new Hl7OutboundSender(
                new EfRepository<Hl7MessageLog>(context),
                new EfRepository<InterfaceEndpoint>(context),
                new EfRepository<InterfaceErrorQueueItem>(context),
                new Hl7OutboundClaimStore(context, _factory.CurrentUser),
                context,
                _factory.Clock);
            var result = await sender.SendOneAsync(messageId);
            Assert.True(result.Succeeded, result.Error);
            Assert.Equal(Hl7MessageStatus.Acked, result.Value!.Status);
            Assert.Equal(AckCode.Accept, result.Value.AckCode);
        }

        await accept;
        listener.Stop();

        await using var verify = _factory.Create();
        var stored = await verify.Hl7Messages.FindAsync(messageId);
        Assert.Equal(Hl7MessageStatus.Acked, stored!.Status);
    }

    [Fact]
    public async Task OutboundSender_Aa_ResolvesErrorQueue()
    {
        var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;

        long messageId;
        await using (var setup = _factory.Create())
        {
            setup.InterfaceEndpoints.Add(new InterfaceEndpoint
            {
                Name = "EHR-ORU-RESOLVE",
                Direction = Hl7Direction.Outbound,
                Transport = InterfaceTransport.Mllp,
                InterfaceType = InterfaceType.Results,
                Host = "127.0.0.1",
                Port = port,
                IsEnabled = true,
                AckTimeoutSeconds = 5,
                MessageTypes = "ORU"
            });
            var log = new Hl7MessageLog
            {
                Direction = Hl7Direction.Outbound,
                MessageType = "ORU",
                TriggerEvent = "R01",
                MessageControlId = "OUT-RESOLVE-1",
                RawMessage = "MSH|^~\\&|BBLIS|LAB|EHR|HOSP|20260530120000||ORU^R01|OUT-RESOLVE-1|P|2.5\rPID|1||MRN1\rORC|RE|PLACER-OUT\rOBR|1|PLACER-OUT||ABO",
                Status = Hl7MessageStatus.Errored,
                ReceivedUtc = _factory.Clock.UtcNow,
                ErrorDetail = "prior send failed"
            };
            setup.Hl7Messages.Add(log);
            await setup.SaveChangesAsync();
            messageId = log.Id;
            setup.InterfaceErrorQueue.Add(new InterfaceErrorQueueItem
            {
                Hl7MessageId = messageId,
                ErrorType = "MLLP_SEND",
                ErrorDetail = "prior send failed",
                RetryCount = 1
            });
            await setup.SaveChangesAsync();
        }

        var accept = Task.Run(async () =>
        {
            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            var buffer = new byte[8192];
            var read = await stream.ReadAsync(buffer);
            var frames = BloodBankLIS.HL7.Mllp.MllpFraming.Extract(buffer.AsSpan(0, read), out _);
            var inbound = Hl7Parser.Parse(frames[0]);
            var ack = Hl7AckBuilder.BuildAck(inbound, AckCode.Accept, "ok", "ACK-RESOLVE", _factory.Clock.UtcNow);
            await stream.WriteAsync(BloodBankLIS.HL7.Mllp.MllpFraming.Wrap(ack));
        });

        await using (var context = _factory.Create())
        {
            var sender = new Hl7OutboundSender(
                new EfRepository<Hl7MessageLog>(context),
                new EfRepository<InterfaceEndpoint>(context),
                new EfRepository<InterfaceErrorQueueItem>(context),
                new Hl7OutboundClaimStore(context, _factory.CurrentUser),
                context,
                _factory.Clock,
                new AuditWriter(context, _factory.Clock, _factory.CurrentUser));
            var result = await sender.SendOneAsync(messageId);
            Assert.True(result.Succeeded, result.Error);
            Assert.Equal(Hl7MessageStatus.Acked, result.Value!.Status);
        }

        await accept;
        listener.Stop();

        await using var verify = _factory.Create();
        var item = Assert.Single(await verify.InterfaceErrorQueue.Where(e => e.Hl7MessageId == messageId).ToListAsync());
        Assert.True(item.Resolved);
        Assert.Equal("outbound", item.ResolvedBy);
        Assert.NotNull(item.ResolvedUtc);
        // TEST-BB-399: a later successful send records why the error closed, and audits it.
        Assert.Equal(Hl7OutboundSender.DeliveredResolutionNote, item.ResolutionNote);
        Assert.True(await verify.AuditEvents.AnyAsync(e => e.EventType == AuditEventType.Interface
            && e.EntityType == nameof(InterfaceErrorQueueItem) && e.EntityId == item.Id
            && e.Reason == Hl7OutboundSender.DeliveredResolutionNote));
        Assert.True(Hl7MessageIdentity.TryRead(
            (await verify.Hl7Messages.FindAsync(messageId))!.RawMessage, out var identity));
        Assert.Equal("PLACER-OUT", identity.PlacerOrderNumber);
        Assert.Equal("ABO", identity.TestCode);
    }

    [Fact]
    public async Task OutboundSender_ExhaustedRetries_DoesNotSend()
    {
        long messageId;
        await using (var setup = _factory.Create())
        {
            var endpoint = new InterfaceEndpoint
            {
                Name = "EHR-ORU-EXHAUST",
                Direction = Hl7Direction.Outbound,
                Transport = InterfaceTransport.Mllp,
                InterfaceType = InterfaceType.Results,
                Host = "127.0.0.1",
                Port = 2575,
                IsEnabled = true,
                MaxRetryCount = 2,
                MessageTypes = "ORU"
            };
            setup.InterfaceEndpoints.Add(endpoint);
            var log = new Hl7MessageLog
            {
                Direction = Hl7Direction.Outbound,
                MessageType = "ORU",
                TriggerEvent = "R01",
                MessageControlId = "OUT-EXHAUST-1",
                RawMessage = "MSH|^~\\&|BBLIS|LAB|EHR|HOSP|20260530120000||ORU^R01|OUT-EXHAUST-1|P|2.5",
                Status = Hl7MessageStatus.Errored,
                ReceivedUtc = _factory.Clock.UtcNow,
                RetryCount = 2,
                ErrorDetail = "prior send failed"
            };
            setup.Hl7Messages.Add(log);
            await setup.SaveChangesAsync();
            log.EndpointId = endpoint.Id;
            await setup.SaveChangesAsync();
            messageId = log.Id;
        }

        await using var context = _factory.Create();
        var sender = new Hl7OutboundSender(
            new EfRepository<Hl7MessageLog>(context),
            new EfRepository<InterfaceEndpoint>(context),
            new EfRepository<InterfaceErrorQueueItem>(context),
            new Hl7OutboundClaimStore(context, _factory.CurrentUser),
            context,
            _factory.Clock);
        var result = await sender.SendOneAsync(messageId);
        Assert.False(result.Succeeded);
        Assert.Contains("exhausted", result.Error, StringComparison.OrdinalIgnoreCase);

        var stored = await context.Hl7Messages.FindAsync(messageId);
        Assert.Equal(2, stored!.RetryCount);
        Assert.Equal(Hl7MessageStatus.Errored, stored.Status);
    }

    [Fact]
    public async Task InboundOru_PostsPendingVerification_AndWritesInterfaceAudit()
    {
        await using var context = _factory.Create();
        await SeedLinkedOrderAsync(context, "HL7-ORU-1", "ACC-HL7-ORU-1", "PLACER-ORU-1", "HGB");

        var result = await Processor(context).ProcessAsync(Oru("CTRL-ORU-1", "HL7-ORU-1", "PLACER-ORU-1", "HGB", "13.4"));
        Assert.True(result.Accepted, result.Log.ErrorDetail);
        Assert.Contains("PendingVerification", result.AckMessage);

        var posted = await context.TestResults.SingleAsync(r => r.SourceReference == "CTRL-ORU-1");
        Assert.Equal(ResultStatus.PendingVerification, posted.Status);
        Assert.Equal(ResultSource.Interface, posted.Source);
        Assert.Equal("13.4", posted.Value);
        Assert.Equal("HGB", posted.TestCode);
        Assert.NotEqual(ResultStatus.Verified, posted.Status);

        var audit = await context.AuditEvents.SingleAsync(
            a => a.EventType == AuditEventType.Interface && a.EntityId == posted.Id);
        Assert.Equal("Inbound interface result posted; pending verification.", audit.Reason);
        Assert.Contains("13.4", audit.NewValueJson);
    }

    [Fact]
    public async Task InboundOru_DoesNotOverwriteVerifiedResult()
    {
        await using var context = _factory.Create();
        await SeedLinkedOrderAsync(context, "HL7-ORU-V", "ACC-HL7-ORU-V", "PLACER-ORU-V", "HGB");
        var order = await context.Orders.SingleAsync(o => o.OrderNumber == "PLACER-ORU-V");
        var specimen = await context.Specimens.SingleAsync(s => s.AccessionNumber == "ACC-HL7-ORU-V");
        context.TestResults.Add(new TestResult
        {
            PatientId = order.PatientId,
            SpecimenId = specimen.Id,
            OrderId = order.Id,
            TestCode = "HGB",
            Value = "10.0",
            Status = ResultStatus.Verified,
            Source = ResultSource.Manual,
            Version = 1
        });
        await context.SaveChangesAsync();

        var result = await Processor(context).ProcessAsync(Oru("CTRL-ORU-V", "HL7-ORU-V", "PLACER-ORU-V", "HGB", "14.0"));
        Assert.False(result.Accepted);
        Assert.Equal(AckCode.ApplicationError, result.AckCode);
        Assert.Contains("verified", result.Log.ErrorDetail, StringComparison.OrdinalIgnoreCase);

        var current = await context.TestResults.SingleAsync(r => r.OrderId == order.Id && r.TestCode == "HGB");
        Assert.Equal("10.0", current.Value);
        Assert.Equal(ResultStatus.Verified, current.Status);
    }

    [Fact]
    public async Task InboundOru_RejectsDestructiveObxStatus()
    {
        await using var context = _factory.Create();
        await SeedLinkedOrderAsync(context, "HL7-ORU-X", "ACC-HL7-ORU-X", "PLACER-ORU-X", "HGB");
        var order = await context.Orders.SingleAsync(o => o.OrderNumber == "PLACER-ORU-X");

        var result = await Processor(context).ProcessAsync(
            Oru("CTRL-ORU-X", "HL7-ORU-X", "PLACER-ORU-X", "HGB", "9.9", obxStatus: "X"));
        Assert.False(result.Accepted);
        Assert.Contains("not accepted", result.Log.ErrorDetail, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await context.TestResults.Where(r => r.OrderId == order.Id).ToListAsync());
    }

    [Fact]
    public async Task InboundOru_CancelledOrder_DoesNotPost()
    {
        await using var context = _factory.Create();
        await SeedLinkedOrderAsync(context, "HL7-ORU-CXL", "ACC-HL7-ORU-CXL", "PLACER-ORU-CXL", "HGB");
        var order = await context.Orders.SingleAsync(o => o.OrderNumber == "PLACER-ORU-CXL");
        order.Status = OrderStatus.Cancelled;
        order.CancellationReason = "Cancelled via HL7 ORM";
        await context.SaveChangesAsync();

        var result = await Processor(context).ProcessAsync(
            Oru("CTRL-ORU-CXL", "HL7-ORU-CXL", "PLACER-ORU-CXL", "HGB", "12.8"));
        Assert.False(result.Accepted);
        Assert.Equal(AckCode.ApplicationError, result.AckCode);
        Assert.Contains("cancelled", result.Log.ErrorDetail, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await context.TestResults.Where(r => r.OrderId == order.Id).ToListAsync());
        Assert.True(await context.InterfaceErrorQueue.AnyAsync(
            e => e.Hl7MessageId == result.Log.Id && !e.Resolved));
    }

    [Fact]
    public async Task InboundOru_RejectsOrderForDifferentPatient()
    {
        await using var context = _factory.Create();
        await SeedLinkedOrderAsync(context, "HL7-ORU-OWN", "ACC-HL7-ORU-OWN", "PLACER-ORU-OWN", "HGB");
        context.Patients.Add(new Patient
        {
            MedicalRecordNumber = "HL7-ORU-OTHER",
            LastName = "Other",
            FirstName = "Pat",
            DateOfBirth = new DateOnly(1988, 2, 2),
            Sex = Sex.Unknown
        });
        await context.SaveChangesAsync();

        var result = await Processor(context).ProcessAsync(
            Oru("CTRL-ORU-OWN", "HL7-ORU-OTHER", "PLACER-ORU-OWN", "HGB", "11.1"));
        Assert.False(result.Accepted);
        Assert.Contains("does not belong", result.Log.ErrorDetail, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await context.TestResults.Where(r => r.SourceReference == "CTRL-ORU-OWN").ToListAsync());
    }

    [Fact]
    public async Task InboundOru_LinksNamedAcceptedSpecimen_AndPosts()
    {
        await using var context = _factory.Create();
        await SeedLinkedOrderAsync(context, "HL7-ORU-SPM", "ACC-HL7-ORU-SPM", "PLACER-ORU-SPM", "HGB");
        var order = await context.Orders.SingleAsync(o => o.OrderNumber == "PLACER-ORU-SPM");
        var specimen = await context.Specimens.SingleAsync(s => s.AccessionNumber == "ACC-HL7-ORU-SPM");
        context.OrderSpecimens.RemoveRange(context.OrderSpecimens.Where(l => l.OrderId == order.Id));
        await context.SaveChangesAsync();

        var unnamed = await Processor(context).ProcessAsync(
            Oru("CTRL-ORU-SPM-NONE", "HL7-ORU-SPM", "PLACER-ORU-SPM", "HGB", "12.0"));
        Assert.False(unnamed.Accepted);
        Assert.Contains("no accepted specimen", unnamed.Log.ErrorDetail, StringComparison.OrdinalIgnoreCase);

        var named = await Processor(context).ProcessAsync(
            Oru("CTRL-ORU-SPM", "HL7-ORU-SPM", "PLACER-ORU-SPM", "HGB", "12.2", accession: "ACC-HL7-ORU-SPM"));
        Assert.True(named.Accepted, named.Log.ErrorDetail);

        var posted = await context.TestResults.SingleAsync(r => r.SourceReference == "CTRL-ORU-SPM");
        Assert.Equal(specimen.Id, posted.SpecimenId);
        Assert.Equal("12.2", posted.Value);
        Assert.True(await context.OrderSpecimens.AnyAsync(l => l.OrderId == order.Id && l.SpecimenId == specimen.Id));
    }

    [Fact]
    public async Task InboundOru_RejectsNamedSpecimenForAnotherPatient()
    {
        await using var context = _factory.Create();
        await SeedLinkedOrderAsync(context, "HL7-ORU-SPM-A", "ACC-HL7-ORU-A", "PLACER-ORU-SPM-A", "HGB");
        var order = await context.Orders.SingleAsync(o => o.OrderNumber == "PLACER-ORU-SPM-A");
        context.OrderSpecimens.RemoveRange(context.OrderSpecimens.Where(l => l.OrderId == order.Id));
        var other = new Patient
        {
            MedicalRecordNumber = "HL7-ORU-SPM-B",
            LastName = "Other",
            FirstName = "Spec",
            DateOfBirth = new DateOnly(1991, 3, 3),
            Sex = Sex.Unknown
        };
        context.Patients.Add(other);
        await context.SaveChangesAsync();
        context.Specimens.Add(new Specimen
        {
            AccessionNumber = "ACC-HL7-ORU-B",
            PatientId = other.Id,
            SpecimenType = "EDTA",
            CollectedUtc = _factory.Clock.UtcNow.AddHours(-1),
            Status = SpecimenStatus.Accepted
        });
        await context.SaveChangesAsync();

        var result = await Processor(context).ProcessAsync(
            Oru("CTRL-ORU-SPM-B", "HL7-ORU-SPM-A", "PLACER-ORU-SPM-A", "HGB", "9.1", accession: "ACC-HL7-ORU-B"));
        Assert.False(result.Accepted);
        Assert.Contains("does not belong", result.Log.ErrorDetail, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(await context.TestResults.Where(r => r.OrderId == order.Id).ToListAsync());
        Assert.Empty(await context.OrderSpecimens.Where(l => l.OrderId == order.Id).ToListAsync());
    }

    // End-user testing pass 62: a transfusion message under an MRN merged into another chart found no issued unit; it now
    // follows the merge, records on the surviving chart, and says so.
    [Fact]
    public async Task InboundRas_MergedMrn_RecordsOnTheSurvivingChart()
    {
        await using var context = _factory.Create();
        var (survivor, unit) = await SeedIssuedUnitForBpamAsync(context, "HL7-BPAM-SURV", "W-BPAM-MERGE");
        var merged = new Patient
        {
            MedicalRecordNumber = "HL7-BPAM-OLD", LastName = "Bpam", FirstName = "Iris",
            DateOfBirth = new DateOnly(1985, 6, 2), Sex = Sex.Female, Status = PatientStatus.Merged, MergedIntoPatientId = survivor.Id
        };
        context.Patients.Add(merged);
        await context.SaveChangesAsync();

        var result = await Processor(context).ProcessAsync(Ras("CTRL-RAS-MRG", "HL7-BPAM-OLD", "W-BPAM-MERGE"));
        Assert.True(result.Accepted, result.Log.ErrorDetail);
        Assert.Contains("merged into HL7-BPAM-SURV", result.AckMessage);
        var transfusion = await context.TransfusionEvents.SingleAsync(t => t.BloodProductId == unit.Id);
        Assert.Equal(survivor.Id, transfusion.PatientId);
    }

    [Fact]
    public async Task InboundRas_DocumentsTransfusionOnIssuedUnitWithoutRekey()
    {
        await using var context = _factory.Create();
        var (patient, unit) = await SeedIssuedUnitForBpamAsync(context, "HL7-BPAM-1", "W-BPAM-LIVE");

        var result = await Processor(context).ProcessAsync(Ras("CTRL-RAS-1", "HL7-BPAM-1", "W-BPAM-LIVE"));
        Assert.True(result.Accepted, result.Log.ErrorDetail);
        Assert.Contains("documented from BPAM", result.AckMessage);

        var transfusion = await context.TransfusionEvents.SingleAsync(t => t.PatientId == patient.Id);
        Assert.Equal(unit.Id, transfusion.BloodProductId);
        Assert.Equal("HL7-BPAM", transfusion.PatientIdentificationMethod);
        Assert.Equal(TransfusionDisposition.Completed, transfusion.FinalDisposition);
        Assert.Equal(300m, transfusion.VolumeTransfused);
        Assert.Equal("4W Oncology", transfusion.Location);
        Assert.Equal("Nurse, Pat", transfusion.Transfusionist);

        var history = await History(context).ListByPatientAsync(patient.Id);
        var row = Assert.Single(history, h => h.EventType == PatientProductHistoryEventType.Transfused);
        Assert.Equal("W-BPAM-LIVE", row.UnitNumber);
        Assert.Equal("HL7-BPAM", row.PatientIdentificationMethod);
        Assert.Equal(300m, row.VolumeTransfused);
        Assert.Equal("4W Oncology", row.IssuedToLocation);
        Assert.Equal("Nurse, Pat", row.Transfusionist);
        Assert.False(await context.Issues.AnyAsync(i => i.PatientId == patient.Id && i.Status == IssueStatus.Issued));
    }

    [Fact]
    public async Task InboundRas_CapturesCompletedTransfusionChargeWithoutRecapture()
    {
        await using var context = _factory.Create();
        var (patient, _) = await SeedIssuedUnitForBpamAsync(context, "HL7-BPAM-BILL", "W-BPAM-BILL");
        context.ChargeCodes.Add(new ChargeCode
        {
            Code = "BB-RAS-TX",
            Description = "Interface transfusion",
            DefaultAmount = 75m
        });
        await context.SaveChangesAsync();
        var code = await context.ChargeCodes.SingleAsync(c => c.Code == "BB-RAS-TX");
        context.ChargeRules.Add(new ChargeRule
        {
            TriggerType = BillingTriggerType.UnitTransfused,
            TriggerKey = "RBC-W-BPAM-BILL",
            ChargeCodeId = code.Id
        });
        await context.SaveChangesAsync();

        var result = await Processor(context).ProcessAsync(Ras("CTRL-RAS-BILL", "HL7-BPAM-BILL", "W-BPAM-BILL"));
        Assert.True(result.Accepted, result.Log.ErrorDetail);

        var charge = Assert.Single(await context.BillingEvents.Where(e => e.PatientId == patient.Id).ToListAsync());
        Assert.Equal("BB-RAS-TX", charge.BillingCode);
        Assert.Equal(BillingTriggerType.UnitTransfused, charge.TriggerType);
        Assert.Equal(BillingEventStatus.Pending, charge.Status);

        var again = await Processor(context).ProcessAsync(Ras("CTRL-RAS-BILL-2", "HL7-BPAM-BILL", "W-BPAM-BILL"));
        Assert.True(again.Accepted, again.Log.ErrorDetail);
        Assert.Equal(1, await context.BillingEvents.CountAsync(e => e.PatientId == patient.Id));
    }

    // TEST-BB-499 (OCD-063): an OMB^O27 from the EHR asks for a reserved unit to be sent now. It becomes the same issue
    // request a ward makes in the LIS, never an issue; it is refused to the error queue when the unit cannot be
    // identified without guessing; a cancel withdraws it.
    private static string Omb(string controlId, string mrn, string control, string orderNumber, string? deliverTo, string patientLocation = "ICU 4") =>
        $"MSH|^~\\&|EPIC|HOSP|BBLIS|LAB|20261106120000||OMB^O27|{controlId}|P|2.5\r" +
        $"PID|1||{mrn}^^^HOSP^MR||Request^Rita\r" +
        $"PV1||I|{patientLocation}\r" +
        $"ORC|{control}|{orderNumber}||||||||||1234^Wells^Dana\r" +
        $"BPO|1|RBC^Red cells||||||||||||{deliverTo}";

    private async Task<(Patient Patient, List<Allocation> Reserved)> SeedReservedOnOrderAsync(BloodBankDbContext c, string key, int units)
    {
        var patient = new Patient { MedicalRecordNumber = $"HL7-OMB-{key}", LastName = "Request", FirstName = "Rita", DateOfBirth = new DateOnly(1970, 3, 3), Sex = Sex.Female };
        var location = new OrderingLocation { Code = $"OMB-{key}", Name = "ICU", IsActive = true };
        var product = new ProductType { ProductCode = $"RBC-OMB-{key}", Name = "Red Blood Cells", ComponentClass = ComponentClass.RedBloodCells };
        c.Patients.Add(patient);
        c.OrderingLocations.Add(location);
        c.ProductTypes.Add(product);
        await c.SaveChangesAsync();
        var visit = new Encounter { PatientId = patient.Id, VisitNumber = $"V-OMB-{key}", Status = EncounterStatus.Active, AdmitUtc = _factory.Clock.UtcNow.AddDays(-1) };
        c.Encounters.Add(visit);
        await c.SaveChangesAsync();
        var order = new Order
        {
            OrderNumber = $"ORD-OMB-{key}", PatientId = patient.Id, EncounterId = visit.Id, OrderingLocationId = location.Id,
            OrderCategory = OrderCategory.Product, Priority = OrderPriority.Routine, OrderedUtc = _factory.Clock.UtcNow, Status = OrderStatus.InProcess
        };
        c.Orders.Add(order);
        await c.SaveChangesAsync();
        var reserved = new List<Allocation>();
        for (var i = 1; i <= units; i++)
        {
            var unit = new BloodUnit
            {
                UnitNumber = $"W-OMB-{key}-{i}", ProductTypeId = product.Id, Abo = AboGroup.O, RhD = RhType.Positive,
                ExpiresUtc = _factory.Clock.UtcNow.AddDays(10), Status = UnitStatus.Allocated
            };
            c.BloodUnits.Add(unit);
            await c.SaveChangesAsync();
            var allocation = new Allocation
            {
                BloodProductId = unit.Id, PatientId = patient.Id, EncounterId = visit.Id, OrderId = order.Id,
                Status = AllocationStatus.Reserved, AllocatedUtc = _factory.Clock.UtcNow.AddHours(-1), AllocatedBy = "tech1"
            };
            c.Allocations.Add(allocation);
            reserved.Add(allocation);
        }

        await c.SaveChangesAsync();
        return (patient, reserved);
    }

    [Fact]
    public async Task DispenseRequest_RequestsTheOneReservedUnit_ThenACancelWithdrawsIt()
    {
        await using var c = _factory.Create();
        var (patient, reserved) = await SeedReservedOnOrderAsync(c, "ONE", units: 1);

        var request = await Processor(c).ProcessAsync(Omb("CTRL-OMB-1", patient.MedicalRecordNumber, "NW", "ORD-OMB-ONE", "OR 3"));
        Assert.True(request.Accepted, request.AckMessage);
        await c.Entry(reserved[0]).ReloadAsync();
        Assert.Equal("OR 3", reserved[0].IssueRequestedTo);
        Assert.StartsWith("EHR (HL7)", reserved[0].IssueRequestedBy);
        Assert.Equal(AllocationStatus.Reserved, reserved[0].Status);
        Assert.Contains(c.AuditEvents.ToList(), e => e.EntityType == nameof(Allocation) && e.EntityId == reserved[0].Id && (e.Reason ?? string.Empty).Contains("CTRL-OMB-1"));

        var cancel = await Processor(c).ProcessAsync(Omb("CTRL-OMB-2", patient.MedicalRecordNumber, "CA", "ORD-OMB-ONE", null));
        Assert.True(cancel.Accepted, cancel.AckMessage);
        await c.Entry(reserved[0]).ReloadAsync();
        Assert.Null(reserved[0].IssueRequestedUtc);
    }

    [Fact]
    public async Task DispenseRequest_UsesThePatientLocation_WhenNoDeliverToIsSent()
    {
        await using var c = _factory.Create();
        var (patient, reserved) = await SeedReservedOnOrderAsync(c, "PV1", units: 1);

        var request = await Processor(c).ProcessAsync(Omb("CTRL-OMB-3", patient.MedicalRecordNumber, "NW", "ORD-OMB-PV1", null, patientLocation: "4W Med/Surg"));
        Assert.True(request.Accepted, request.AckMessage);
        await c.Entry(reserved[0]).ReloadAsync();
        Assert.Equal("4W Med/Surg", reserved[0].IssueRequestedTo);
    }

    [Fact]
    public async Task DispenseRequest_ForAnOrderWithSeveralUnits_GoesToTheErrorQueue_AndChangesNothing()
    {
        await using var c = _factory.Create();
        var (patient, reserved) = await SeedReservedOnOrderAsync(c, "TWO", units: 2);

        var request = await Processor(c).ProcessAsync(Omb("CTRL-OMB-4", patient.MedicalRecordNumber, "NW", "ORD-OMB-TWO", "OR 3"));
        Assert.False(request.Accepted);
        Assert.Contains("2 reserved units", request.AckMessage);
        Assert.True(await c.InterfaceErrorQueue.AnyAsync(e => e.Hl7MessageId == request.Log.Id && !e.Resolved));
        foreach (var a in reserved)
        {
            await c.Entry(a).ReloadAsync();
            Assert.Null(a.IssueRequestedUtc);
        }
    }

    [Fact]
    public async Task DispenseRequest_ByDin_PicksThatUnit_EvenWhenTheOrderHasSeveral()
    {
        await using var c = _factory.Create();
        var (patient, reserved) = await SeedReservedOnOrderAsync(c, "DIN", units: 2);
        var service = new InterfaceDispenseRequestService(
            new EfRepository<Allocation>(c), new EfRepository<Order>(c), new EfRepository<BloodUnit>(c),
            _factory.Clock, new AuditWriter(c, _factory.Clock, _factory.CurrentUser), c);

        var text = await service.HandleAsync(new InterfaceDispenseRequest(patient.Id, false, "ORD-OMB-DIN", "W-OMB-DIN-2", "PACU", null, "CTRL-OMB-DIN"));
        Assert.Contains("W-OMB-DIN-2", text);
        foreach (var a in reserved)
        {
            await c.Entry(a).ReloadAsync();
        }

        Assert.Null(reserved[0].IssueRequestedUtc);
        Assert.Equal("PACU", reserved[1].IssueRequestedTo);

        var unknown = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.HandleAsync(new InterfaceDispenseRequest(patient.Id, false, null, "W-NOT-RESERVED", "PACU", null, "CTRL-OMB-DIN2")));
        Assert.Contains("No unit W-NOT-RESERVED is reserved", unknown.Message);
    }
}
