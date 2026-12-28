using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Patients;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BloodBankLIS.Integration.Tests;

public class BenchWorkflowTests : IClassFixture<SqliteContextFactory>
{
    private readonly SqliteContextFactory _factory;

    public BenchWorkflowTests(SqliteContextFactory factory) => _factory = factory;

    private DateTime Now => _factory.Clock.UtcNow;

    private static EfRepository<T> Repo<T>(BloodBankDbContext c) where T : Domain.Common.BaseEntity => new(c);

    private static FacilityPolicyService Policy(BloodBankDbContext c) => new(Repo<SystemSetting>(c));

    private TestWorklistService Worklist(BloodBankDbContext c) => new(
        Repo<Order>(c), Repo<OrderLine>(c), Repo<OrderSpecimen>(c), Repo<Specimen>(c), Repo<Patient>(c), Repo<PatientBloodTypeHistory>(c),
        Repo<AntibodyHistory>(c), Repo<TestResult>(c), Repo<TestDefinition>(c), Repo<SpecimenTypeDefinition>(c), _factory.Clock,
        policy: Policy(c), assignments: Repo<BenchAssignment>(c));

    private ResultService Results(BloodBankDbContext c) => new(
        Repo<TestResult>(c), Repo<Specimen>(c), Repo<PatientBloodTypeHistory>(c), c, _factory.Clock, _factory.CurrentUser,
        new AuditWriter(c, _factory.Clock, _factory.CurrentUser), Repo<TestDefinition>(c), Repo<SubtestDefinition>(c), Repo<Order>(c), Repo<OrderLine>(c),
        overrides: Repo<Override>(c), policy: Policy(c));

    private CriticalResultService Critical(BloodBankDbContext c) => new(
        Repo<CriticalResultDefinition>(c), Repo<CriticalResultNotice>(c), Repo<TestResult>(c), Repo<Crossmatch>(c), Repo<BloodUnit>(c), Repo<Override>(c),
        Repo<PatientBloodTypeHistory>(c), Repo<Patient>(c), Repo<TestDefinition>(c), c, _factory.Clock, _factory.CurrentUser);

    private SurgicalCaseService Surgery(BloodBankDbContext c) => new(
        Repo<SurgicalCase>(c), Repo<Patient>(c), Repo<Specimen>(c), Repo<TestResult>(c), Repo<TestDefinition>(c), Repo<Allocation>(c), Repo<BloodUnit>(c),
        Repo<ProductType>(c), c, _factory.Clock);

    private SpecimenStorageService Storage(BloodBankDbContext c) => new(
        Repo<SpecimenStorage>(c), Repo<Specimen>(c), Repo<Patient>(c), Repo<Issue>(c), Policy(c), c, _factory.Clock, _factory.CurrentUser);

    private sealed class Grants(params string[] codes) : IPermissionEvaluator
    {
        public Task<IReadOnlySet<string>> GetPermissionsAsync(string userName, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlySet<string>>(codes.ToHashSet());

        public Task<bool> HasPermissionAsync(string userName, string permissionCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(codes.Contains(permissionCode));

        public Task<int> GetMaxSecurityLevelAsync(string userName, CancellationToken cancellationToken = default) => Task.FromResult(1);
    }

    private BenchAssignmentService Assignments(BloodBankDbContext c, params string[] permissions) => new(
        Repo<BenchAssignment>(c), Repo<OrderLine>(c), Repo<User>(c), new Grants(permissions), c, _factory.Clock, _factory.CurrentUser);

    /// <summary>A new patient with an accepted specimen and one ordered test on it.</summary>
    private async Task<(Patient Patient, Specimen Specimen, Order Order, OrderLine Line)> ArrangeAsync(
        BloodBankDbContext c, string key, string testCode, OrderPriority priority = OrderPriority.Routine, double receivedHoursAgo = 1)
    {
        await _factory.SeedAsync();
        var patient = new Patient { MedicalRecordNumber = key, LastName = "Bench", FirstName = key, DateOfBirth = new DateOnly(1980, 1, 1) };
        c.Patients.Add(patient);
        await c.SaveChangesAsync();
        var visit = new Encounter { PatientId = patient.Id, VisitNumber = $"V-{key}", Status = EncounterStatus.Active, AdmitUtc = Now };
        var specimen = new Specimen
        {
            PatientId = patient.Id, AccessionNumber = $"A-{key}", SpecimenType = "EDTA", Status = SpecimenStatus.Accepted,
            CollectedUtc = Now.AddHours(-receivedHoursAgo), ReceivedUtc = Now.AddHours(-receivedHoursAgo), ExpiresUtc = Now.AddDays(3)
        };
        c.AddRange(visit, specimen);
        await c.SaveChangesAsync();
        var order = new Order
        {
            PatientId = patient.Id, EncounterId = visit.Id, OrderingLocationId = await c.OrderingLocations.Select(l => l.Id).FirstAsync(),
            OrderNumber = $"O-{key}", OrderName = testCode, Priority = priority, Status = OrderStatus.New, OrderedUtc = Now.AddHours(-receivedHoursAgo)
        };
        c.Orders.Add(order);
        await c.SaveChangesAsync();
        var line = new OrderLine { OrderId = order.Id, LineNumber = 1, LineCategory = OrderCategory.Test, TestCode = testCode, LineName = testCode };
        c.AddRange(line, new OrderSpecimen { OrderId = order.Id, SpecimenId = specimen.Id });
        await c.SaveChangesAsync();
        return (patient, specimen, order, line);
    }

    private async Task<TestResult> VerifiedAsync(BloodBankDbContext c, Specimen s, Order? o, string code, string value, DateTime? verifiedUtc = null)
    {
        var row = new TestResult
        {
            SpecimenId = s.Id, PatientId = s.PatientId, OrderId = o?.Id, TestCode = code, Value = value, Status = ResultStatus.Verified,
            EnteredUtc = verifiedUtc ?? Now, EnteredBy = "tech", VerifiedUtc = verifiedUtc ?? Now, VerifiedBy = "lead"
        };
        c.TestResults.Add(row);
        await c.SaveChangesAsync();
        return row;
    }

    [Fact]
    public async Task Worklist_FlagsAStatThatIsLateAndLeavesARoutineAlone()
    {
        await using var c = _factory.Create();
        var stat = await ArrangeAsync(c, "TAT-S", "DAT", OrderPriority.Stat, receivedHoursAgo: 2);
        var routine = await ArrangeAsync(c, "TAT-R", "DAT", receivedHoursAgo: 2);

        var rows = await Worklist(c).ListPendingGlobalAsync();

        var late = rows.Single(r => r.OrderLineId == stat.Line.Id);
        Assert.True(late.Overdue);
        Assert.Equal(Now.AddHours(-1), late.DueUtc);
        Assert.False(rows.Single(r => r.OrderLineId == routine.Line.Id).Overdue);
        Assert.Contains(await Worklist(c).ListOverdueAsync(), r => r.OrderLineId == stat.Line.Id);
    }

    [Fact]
    public async Task Assignment_ATechClaimsForThemselfButCannotTakeOrAssign()
    {
        await using var c = _factory.Create();
        var a = await ArrangeAsync(c, "ASG-1", "DAT");
        var tech = Assignments(c, PermissionCodes.ResultEnter);

        Assert.Equal(1, (await tech.AssignAsync(new([a.Line.Id], _factory.CurrentUser.UserName))).Value!.Done);
        Assert.Equal(_factory.CurrentUser.UserName, (await Worklist(c).ListPendingGlobalAsync()).Single(r => r.OrderLineId == a.Line.Id).AssignedTo);
        Assert.False((await tech.AssignAsync(new([a.Line.Id], "someone.else"))).Succeeded);

        (await c.BenchAssignments.SingleAsync(x => x.OrderLineId == a.Line.Id)).AssignedTo = "someone.else";
        await c.SaveChangesAsync();
        var taken = await tech.AssignAsync(new([a.Line.Id], null));
        Assert.Equal(0, taken.Value!.Done);
        Assert.Contains("someone.else", taken.Value.NotDone.Single());

        var lead = Assignments(c, PermissionCodes.ResultEnter, PermissionCodes.ResultVerify);
        Assert.Equal(1, (await lead.AssignAsync(new([a.Line.Id], null))).Value!.Done);
    }

    [Fact]
    public async Task Batch_RefusesATestThatNeedsItsOwnScreen_AndAnExistingResult()
    {
        await using var c = _factory.Create();
        var dat = await ArrangeAsync(c, "BAT-1", "DAT");
        var abo = await ArrangeAsync(c, "BAT-2", "ABORH");
        var service = new BatchResultService(Worklist(c), Repo<TestDefinition>(c), Repo<TestResult>(c));
        SaveTestResultRequest Row((Patient, Specimen Specimen, Order Order, OrderLine Line) a, string value) => new(
            a.Specimen.Id, a.Order.Id, a.Line.Id, a.Line.TestCode!, value, null, null, null, null, null, false, null, null, null, null, null);

        Assert.Null(await service.NotAllowedReasonAsync(Row(dat, "Negative")));
        Assert.Contains("one specimen", await service.NotAllowedReasonAsync(Row(abo, "x")));

        Assert.True((await Results(c).SaveTestResultAsync(Row(dat, "Negative"))).Succeeded);
        Assert.Contains("already entered", await service.NotAllowedReasonAsync(Row(dat, "Positive")));
        Assert.Contains(await service.ListAwaitingVerificationAsync(), w => w.PatientId == dat.Patient.Id && w.Value == "Negative");
    }

    [Fact]
    public async Task Verify_OnItsOwn_AlsoCompletesTheOrderLine()
    {
        await using var c = _factory.Create();
        var a = await ArrangeAsync(c, "VER-1", "DAT");
        var saved = await Results(c).SaveTestResultAsync(new(a.Specimen.Id, a.Order.Id, a.Line.Id, "DAT", "Negative", null, null, null, null, null, false, null, null, null, null, null));
        Assert.True((await Results(c).VerifyResultAsync(saved.Value!.Id)).Succeeded);
        Assert.Equal(ResultStatus.Verified, (await c.OrderLines.AsNoTracking().SingleAsync(l => l.Id == a.Line.Id)).ResultStatus);
    }

    [Fact]
    public async Task Titers_KeepAntibodiesThatDifferOnlyByCaseApart_AndSkipVoidedOnes()
    {
        await using var c = _factory.Create();
        var a = await ArrangeAsync(c, "TIT-1", "DAT");
        var service = new AntibodyTiterService(Repo<AntibodyTiter>(c), Repo<Patient>(c), Repo<Specimen>(c), c, _factory.Clock, _factory.CurrentUser);
        async Task<long> Add(string name, int titer, int daysAgo)
        {
            var r = await service.RecordAsync(a.Patient.Id, new(name, titer, null, "Tube", Now.AddDays(-daysAgo), null));
            Assert.True(r.Succeeded, r.Error);
            return r.Value!.Id;
        }

        await Add("anti-c", 4, 30);
        var wrong = await Add("anti-c", 256, 20);
        await Add("anti-c", 16, 1);
        await Add("anti-C", 2, 1);
        Assert.False((await service.VoidAsync(a.Patient.Id, wrong, " ")).Succeeded);
        Assert.True((await service.VoidAsync(a.Patient.Id, wrong, "Wrong tube")).Succeeded);
        Assert.False((await service.RecordAsync(a.Patient.Id, new("anti-c", 12, null, null, Now, null))).Succeeded);

        var rows = await service.ListAsync(a.Patient.Id);
        Assert.Equal("Up 2 dilutions from 1:4", rows.First(r => r.AntibodyName == "anti-c").Change);
        Assert.Equal("First titer", rows.Single(r => r.AntibodyName == "anti-C").Change);
        Assert.Equal("Voided", rows.Single(r => r.Id == wrong).Change);
    }

    [Fact]
    public async Task SendOut_FollowsTheSpecimenUntilTheReportIsBack()
    {
        await using var c = _factory.Create();
        var a = await ArrangeAsync(c, "REF-1", "DAT");
        var service = new ReferenceSendOutService(Repo<ReferenceSendOut>(c), Repo<Specimen>(c), Repo<Patient>(c), c, _factory.Clock, _factory.CurrentUser);
        Assert.False((await service.CreateAsync(new("A-REF-1", "Ref Lab", "Panel", Now, Now, null))).Succeeded);
        var sent = await service.CreateAsync(new("A-REF-1", "Ref Lab", "Panel", Now.AddDays(-2), Now.AddDays(-1), "T1"));
        Assert.True(sent.Succeeded, sent.Error);
        Assert.Contains(await service.ListOverdueAsync(), s => s.Id == sent.Value!.Id);

        Assert.True((await service.RecordResultAsync(sent.Value!.Id, new("Anti-Jka identified", "R9"))).Succeeded);
        Assert.DoesNotContain(await service.ListOverdueAsync(), s => s.Id == sent.Value.Id);
        Assert.False((await service.CancelAsync(sent.Value.Id, "late")).Succeeded);
        Assert.False(await c.AntibodyHistory.AnyAsync(h => h.PatientId == a.Patient.Id));
    }

    [Fact]
    public async Task Storage_OnePositionHoldsOneSpecimen_AndDiscardWaitsForTheRetentionTime()
    {
        await using var c = _factory.Create();
        await ArrangeAsync(c, "STO-1", "DAT");
        var old = await ArrangeAsync(c, "STO-2", "DAT");
        old.Specimen.ExpiresUtc = Now.AddDays(-30);
        await c.SaveChangesAsync();
        var service = Storage(c);

        Assert.True((await service.StoreAsync(new("A-STO-1", "r1", "1"))).Succeeded);
        Assert.Contains("A-STO-1", (await service.StoreAsync(new("A-STO-2", "R1", "1"))).Error);
        Assert.True((await service.StoreAsync(new("A-STO-2", "R1", "2"))).Succeeded);

        var kept = (await service.ListAsync("A-STO-1", false)).Single();
        var refused = await service.DiscardAsync([kept.SpecimenId]);
        Assert.Equal(0, refused.Value!.Done);
        Assert.Contains("must be kept", refused.Value.NotDone.Single());

        // A later issue to the patient restarts the clock.
        c.Issues.Add(new Issue { PatientId = old.Patient.Id, BloodProductId = await c.BloodUnits.Select(u => u.Id).FirstAsync(), IssuedUtc = Now.AddDays(-1) });
        await c.SaveChangesAsync();
        Assert.Equal(0, (await service.DiscardAsync([old.Specimen.Id])).Value!.Done);
        (await c.Issues.SingleAsync(i => i.PatientId == old.Patient.Id)).IssuedUtc = Now.AddDays(-20);
        await c.SaveChangesAsync();
        Assert.Contains(await service.ListAsync(null, true), s => s.SpecimenId == old.Specimen.Id);
        Assert.Equal(1, (await service.DiscardAsync([old.Specimen.Id])).Value!.Done);
        Assert.Contains("was discarded", (await service.StoreAsync(new("A-STO-2", "R1", "3"))).Error);
    }

    [Fact]
    public async Task Critical_StaysOnTheListUntilTheCallIsConfirmed()
    {
        await using var c = _factory.Create();
        var a = await ArrangeAsync(c, "CRT-1", "DAT");
        await c.CriticalResultDefinitions.ExecuteUpdateAsync(s => s.SetProperty(d => d.AppliesFromUtc, Now.AddDays(-1)));
        await VerifiedAsync(c, a.Specimen, a.Order, "DAT", "Positive");
        await VerifiedAsync(c, a.Specimen, null, "DAT", "Positive", Now.AddDays(-5));
        var service = Critical(c);

        var item = Assert.Single(await service.ListOutstandingAsync(), r => r.PatientId == a.Patient.Id);
        Assert.Equal("Positive DAT", item.RuleName);
        RecordNoticeRequest Call(CriticalNoticeOutcome outcome, bool readBack, string? comment = null) =>
            new(item.SourceType, item.SourceId, item.RuleName, outcome, "Nurse Kim", readBack, Now, comment);

        Assert.False((await service.RecordAsync(Call(CriticalNoticeOutcome.Notified, false))).Succeeded);
        Assert.True((await service.RecordAsync(Call(CriticalNoticeOutcome.AttemptFailed, false, "No answer on 4 West"))).Succeeded);
        Assert.Equal(1, Assert.Single(await service.ListOutstandingAsync(), r => r.PatientId == a.Patient.Id).FailedAttempts);
        Assert.True((await service.RecordAsync(Call(CriticalNoticeOutcome.Notified, true))).Succeeded);
        Assert.DoesNotContain(await service.ListOutstandingAsync(), r => r.PatientId == a.Patient.Id);
        Assert.False((await service.RecordAsync(Call(CriticalNoticeOutcome.Notified, true))).Succeeded);
    }

    [Fact]
    public async Task Critical_FindsAnAboDiscrepancyBeforeAndAfterVerification_AndAnIncompatibleCrossmatch()
    {
        await using var c = _factory.Create();
        var a = await ArrangeAsync(c, "CRT-2", "ABORH");
        await c.CriticalResultDefinitions.ExecuteUpdateAsync(s => s.SetProperty(d => d.AppliesFromUtc, Now.AddDays(-1)));
        c.PatientBloodTypeHistory.Add(new PatientBloodTypeHistory { PatientId = a.Patient.Id, Abo = AboGroup.O, RhD = RhType.Positive, IsCurrent = true });
        var result = await VerifiedAsync(c, a.Specimen, a.Order, "ABORH", "A|Positive");
        result.Status = ResultStatus.Entered;
        var unitId = await c.BloodUnits.Select(u => u.Id).FirstAsync();
        c.Crossmatches.Add(new Crossmatch { PatientId = a.Patient.Id, SpecimenId = a.Specimen.Id, BloodProductId = unitId, Result = CrossmatchResult.Incompatible, PerformedUtc = Now });
        await c.SaveChangesAsync();
        var service = Critical(c);
        async Task<List<string>> NamesAsync() => (await service.ListOutstandingAsync()).Where(r => r.PatientId == a.Patient.Id).Select(r => r.RuleName).Order().ToList();

        Assert.Equal(["ABO/Rh discrepancy", "Incompatible crossmatch"], await NamesAsync());

        // Verified with an override that replaced the type: the record now agrees, but the call is still owed.
        result.Status = ResultStatus.Verified;
        (await c.PatientBloodTypeHistory.SingleAsync(h => h.PatientId == a.Patient.Id)).Abo = AboGroup.A;
        c.Overrides.Add(new Override { ContextType = nameof(TestResult), ContextId = result.Id, RuleCode = AboRhDeltaRule.DeltaCode, Reason = "r", AuthorizedBy = "lead", OverriddenUtc = Now });
        await c.SaveChangesAsync();
        Assert.Contains("ABO/Rh discrepancy", await NamesAsync());
    }

    [Fact]
    public async Task Turnaround_UsesTheFirstVerifiedVersion()
    {
        await using var c = _factory.Create();
        var a = await ArrangeAsync(c, "TRN-1", "WEAKD", OrderPriority.Stat, receivedHoursAgo: 10);
        var first = await VerifiedAsync(c, a.Specimen, a.Order, "WEAKD", "Negative", a.Specimen.ReceivedUtc!.Value.AddMinutes(30));
        var second = await VerifiedAsync(c, a.Specimen, a.Order, "WEAKD", "Positive", Now);
        first.SupersededByResultId = second.Id;
        await c.SaveChangesAsync();
        var service = new TurnaroundService(Repo<TestResult>(c), Repo<Order>(c), Repo<Specimen>(c), Repo<TestDefinition>(c), Policy(c));

        var row = Assert.Single(await service.ReportAsync(Now.AddDays(-1), Now.AddDays(1)), r => r.TestCode == "WEAKD");
        Assert.Equal((1, 1, 30, 60), (row.Completed, row.OnTime, row.LongestMinutes, row.TargetMinutes));
        Assert.DoesNotContain(await service.ReportAsync(Now.AddHours(-1), Now.AddDays(1)), r => r.TestCode == "WEAKD");
    }

    [Fact]
    public async Task OrderSet_ListsWhatCanNoLongerBeOrdered()
    {
        await _factory.SeedAsync();
        await using var c = _factory.Create();
        var service = new OrderSetService(Repo<OrderSet>(c), Repo<TestDefinition>(c), Repo<ProductType>(c), c);
        Assert.False((await service.SaveAsync(null, new("Bad", OrderPriority.Routine, ["NOPE"], [], null, true))).Succeeded);
        var saved = await service.SaveAsync(null, new("My set", OrderPriority.PreOp, ["dat", "ABSC"], [], null, true));
        Assert.True(saved.Succeeded, saved.Error);
        Assert.False((await service.SaveAsync(null, new("my SET", OrderPriority.PreOp, ["DAT"], [], null, true))).Succeeded);

        saved.Value!.TestCodes = "DAT,GONE";
        await c.SaveChangesAsync();
        Assert.Equal("GONE", (await service.ListAsync(false)).Single(s => s.Name == "My set").Unavailable.Single());
        Assert.DoesNotContain(await service.ListAsync(false), s => s.Name == "Pre-op type and screen");
    }

    [Fact]
    public async Task Surgery_BecomesReadyWhenSpecimenScreenAndUnitsAreInPlace()
    {
        await using var c = _factory.Create();
        var a = await ArrangeAsync(c, "SUR-1", "ABSC");
        var unit = await c.BloodUnits.FirstAsync(u => u.ExpiresUtc > Now.AddDays(2));
        var service = Surgery(c);
        Assert.False((await service.SaveAsync(null, new("SUR-1", "Repair", Now.AddDays(-1), null, null, 1, null, null))).Succeeded);
        var saved = await service.SaveAsync(null, new("SUR-1", "Repair", Now.AddDays(1), "OR 2", null, 1, unit.ProductTypeId, null));
        Assert.True(saved.Succeeded, saved.Error);
        async Task<SurgicalCaseDto> ReadAsync() => (await service.ListAsync(false)).Single(x => x.Id == saved.Value!.Id);

        Assert.Equal(2, (await ReadAsync()).Missing.Count);
        await VerifiedAsync(c, a.Specimen, a.Order, "ABSC", "Negative");
        c.Allocations.Add(new Allocation { PatientId = a.Patient.Id, BloodProductId = unit.Id, AllocatedUtc = Now, Status = AllocationStatus.Reserved });
        await c.SaveChangesAsync();
        Assert.True((await ReadAsync()).IsReady);

        a.Specimen.ExpiresUtc = Now.AddHours(2);
        await c.SaveChangesAsync();
        Assert.Contains("before the case", (await ReadAsync()).Missing[0]);
        Assert.False((await service.CloseAsync(saved.Value!.Id, true, null)).Succeeded);
        Assert.True((await service.CloseAsync(saved.Value.Id, true, "Postponed")).Succeeded);
        Assert.Contains(await service.ListAsync(true), x => x.Id == saved.Value.Id);
    }

    [Fact]
    public async Task Merge_MovesBenchRecordsAndUnmergeCanPutThemBack()
    {
        await using var c = _factory.Create();
        var from = await ArrangeAsync(c, "LNK-1", "DAT");
        var to = await ArrangeAsync(c, "LNK-2", "DAT");
        var titer = new AntibodyTiter { PatientId = from.Patient.Id, AntibodyName = "anti-D", Titer = 8, TestedUtc = Now, RecordedBy = "t" };
        var surgery = new SurgicalCase { PatientId = from.Patient.Id, ProcedureName = "x", ScheduledUtc = Now };
        c.AddRange(titer, surgery);
        await c.SaveChangesAsync();
        var tables = new PatientLinkedTables(Repo<AntibodyTiter>(c), Repo<ReferenceSendOut>(c), Repo<CriticalResultNotice>(c), Repo<SurgicalCase>(c),
            Repo<MassiveTransfusionEvent>(c), Repo<BloodPickupRequest>(c), Repo<TransfusionVital>(c), Repo<DerivativeDispense>(c));

        var moved = await tables.MoveAllAsync(from.Patient.Id, to.Patient.Id, default);
        await c.SaveChangesAsync();
        Assert.Equal(2, moved.Count);
        Assert.Equal(to.Patient.Id, titer.PatientId);
        Assert.False(await tables.ChangedAsync(nameof(AntibodyTiter), titer.Id, to.Patient.Id, Now, default));
        await tables.AssignAsync(nameof(AntibodyTiter), titer.Id, from.Patient.Id, default);
        Assert.True(await tables.ChangedAsync(nameof(AntibodyTiter), titer.Id, to.Patient.Id, Now, default));
        Assert.False(tables.Handles("SomethingElse"));
    }
}
