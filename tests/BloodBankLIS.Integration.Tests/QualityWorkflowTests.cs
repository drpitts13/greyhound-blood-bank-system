using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Audit;
using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Quality;
using BloodBankLIS.Application.Reporting;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.HL7.Messaging;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Persistence;
using BloodBankLIS.Infrastructure.Reporting;
using BloodBankLIS.Printing.Rendering;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BloodBankLIS.Integration.Tests;

/// <summary>Each test gets its own database, because the audit check and the packet look at everything in it.</summary>
public sealed class QualityWorkflowTests : IDisposable
{
    private readonly SqliteContextFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private DateTime Now => _factory.Clock.UtcNow;
    private DateOnly Today => DateOnly.FromDateTime(Now);

    private static EfRepository<T> Repo<T>(BloodBankDbContext c) where T : Domain.Common.BaseEntity => new(c);

    private AuditWriter Audit(BloodBankDbContext c) => new(c, _factory.Clock, _factory.CurrentUser);

    private static FacilityPolicyService Policy(BloodBankDbContext c) => new(Repo<SystemSetting>(c));

    private DeviationCapaService Capa(BloodBankDbContext c) => new(Repo<Deviation>(c), Repo<DeviationTask>(c), Repo<User>(c), c, _factory.Clock, _factory.CurrentUser);

    private DeviationService Deviations(BloodBankDbContext c) => new(Repo<Deviation>(c), c, _factory.Clock, _factory.CurrentUser, Audit(c), tasks: Repo<DeviationTask>(c));

    private EquipmentService Equipment(BloodBankDbContext c) => new(Repo<EquipmentItem>(c), Repo<EquipmentTask>(c), Repo<EquipmentServiceRecord>(c), Policy(c), c, _factory.Clock, _factory.CurrentUser);

    private CompetencyService Competency(BloodBankDbContext c) => new(
        Repo<CompetencyDefinition>(c), Repo<CompetencyAssignment>(c), Repo<CompetencyRecord>(c), Repo<User>(c), Policy(c), c, _factory.Clock, _factory.CurrentUser);

    private ReportScheduleService Schedules(BloodBankDbContext c) => new(
        Repo<ReportSchedule>(c), new ReportDefinitionStore(c),
        // The scheduler runs without a signed-in person, so nobody here has any permission.
        new ReportService(new ReportDefinitionStore(c), new EfReportSourceReader(c), new AdoReportSqlExecutor(c), new TabularReportRenderer(), Audit(c), c, _factory.CurrentUser, new FixedPermissionEvaluator(0, "none")),
        new StoredReportStore(c), Audit(c), c, _factory.Clock, _factory.CurrentUser);

    private DowntimePacketService Packet(BloodBankDbContext c, string? folder = null) => new(
        Repo<Patient>(c), Repo<PatientBloodTypeHistory>(c), Repo<AntibodyHistory>(c), Repo<SpecialTransfusionRequirement>(c), Repo<Specimen>(c), Repo<Allocation>(c), Repo<Order>(c), Repo<BloodUnit>(c),
        Repo<ProductType>(c), Repo<InventoryLocation>(c), new DowntimePacketRenderer(), new StoredReportStore(c), Policy(c), new DowntimePacketOptions(folder), c, _factory.Clock, _factory.CurrentUser);

    private AuditChainService Chain(BloodBankDbContext c) => new(new AuditQuery(c), Repo<AuditChainCheck>(c), Policy(c), c, _factory.Clock, _factory.CurrentUser);

    private Hl7OutboundSender Sender(BloodBankDbContext c) => new(Repo<Hl7MessageLog>(c), Repo<InterfaceEndpoint>(c), Repo<InterfaceErrorQueueItem>(c), c, _factory.Clock);

    private InterfaceHealthService Health(BloodBankDbContext c) => new(Repo<Hl7MessageLog>(c), Repo<InterfaceEndpoint>(c), Repo<InterfaceErrorQueueItem>(c), Policy(c), Audit(c), c, _factory.Clock);

    private static async Task<User> UserAsync(BloodBankDbContext c, string name)
    {
        var user = new User { UserName = name, DisplayName = name, IsActive = true };
        c.Add(user);
        await c.SaveChangesAsync();
        return user;
    }

    [Fact]
    public async Task Deviation_ClosesAfterItsTasks_AndComesBackWhenTheActionDidNotWork()
    {
        await using var c = _factory.Create();
        await UserAsync(c, "owner1");
        var id = (await Deviations(c).CreateAsync(new CreateDeviationRequest("Late QC", "QC was late.", DeviationSeverity.Minor))).Value!.Id;
        Assert.False((await Capa(c).SavePlanAsync(id, new("nobody", null, null, null))).Succeeded);
        Assert.True((await Capa(c).SavePlanAsync(id, new("owner1", "No reminder", Today.AddDays(7), Today.AddDays(30)))).Succeeded);
        var task = (await Capa(c).AddTaskAsync(id, new("Add a reminder", "owner1", Today.AddDays(-1)))).Value!;
        Assert.Single(await Capa(c).ListOverdueAsync());

        var early = await Deviations(c).UpdateStatusAsync(id, DeviationStatus.Closed, "Reminder added");
        Assert.False(early.Succeeded);
        Assert.Contains("open", early.Error);
        Assert.False((await Capa(c).EndTaskAsync(task.Id, cancel: true, " ")).Succeeded);
        Assert.True((await Capa(c).EndTaskAsync(task.Id, cancel: false, "Done")).Succeeded);
        Assert.False((await Capa(c).RecordEffectivenessAsync(id, new(true, "Looked"))).Succeeded);
        Assert.True((await Deviations(c).UpdateStatusAsync(id, DeviationStatus.Closed, "Reminder added")).Succeeded);
        Assert.False((await Capa(c).AddTaskAsync(id, new("More", "owner1", Today))).Succeeded);

        Assert.True((await Capa(c).RecordEffectivenessAsync(id, new(false, "Late again"))).Succeeded);
        var back = (await Capa(c).ListAsync()).Single();
        Assert.Equal((DeviationStatus.CorrectiveAction, EffectivenessResult.NotEffective), (back.Status, back.Effectiveness));
        Assert.True((await Deviations(c).UpdateStatusAsync(id, DeviationStatus.Closed, "Moved to a hard stop")).Succeeded);
        Assert.Equal(EffectivenessResult.NotChecked, (await Capa(c).ListAsync()).Single().Effectiveness);
        Assert.True((await Capa(c).RecordEffectivenessAsync(id, new(true, "No repeats"))).Succeeded);
    }

    [Fact]
    public async Task Equipment_PassMovesTheDueDate_FailureTakesItOutOfService()
    {
        await using var c = _factory.Create();
        var id = (await Equipment(c).SaveAsync(null, new("cent-1", "Centrifuge", null, "Bench"))).Value!.Id;
        Assert.False((await Equipment(c).SaveAsync(null, new("CENT-1 ", "Other", null, null))).Succeeded);
        var task = (await Equipment(c).SaveTaskAsync(id, null, new("Speed check", 90, Today.AddDays(-1), true))).Value!;
        Assert.Equal(DueState.Overdue, (await Equipment(c).ListAsync()).Single().State);

        Assert.False((await Equipment(c).RecordAsync(id, new(task.Id, null, Today.AddDays(1), "Tech", true, null, null))).Succeeded);
        Assert.True((await Equipment(c).RecordAsync(id, new(task.Id, null, Today, "Tech", true, "CERT-1", null))).Succeeded);
        var row = (await Equipment(c).ListAsync()).Single();
        Assert.Equal((Today.AddDays(90), DueState.Current), (row.NextDueOn!.Value, row.State));

        Assert.False((await Equipment(c).RecordAsync(id, new(task.Id, null, Today, "Tech", false, null, null))).Succeeded);
        Assert.True((await Equipment(c).RecordAsync(id, new(task.Id, null, Today, "Tech", false, null, "Too slow"))).Succeeded);
        row = (await Equipment(c).ListAsync()).Single();
        Assert.Equal(EquipmentStatus.OutOfService, row.Status);
        Assert.Contains("Too slow", row.StatusReason);
        Assert.Equal(2, (await Equipment(c).HistoryAsync(id)).Count);
    }

    [Fact]
    public async Task Competency_SomeoneElseAssesses_AndExpiryShows()
    {
        await using var c = _factory.Create();
        await UserAsync(c, "tech2");
        await UserAsync(c, _factory.CurrentUser.UserName);
        var id = (await Competency(c).SaveDefinitionAsync(null, new("Crossmatch", null, 12, true))).Value!.Id;
        Assert.False((await Competency(c).RecordAsync(new(id, "tech2", Today, true, null))).Succeeded);
        Assert.True((await Competency(c).AssignAsync(id, new(["tech2", _factory.CurrentUser.UserName, "tech2"]))).Succeeded);
        Assert.All(await Competency(c).StatusAsync(null), s => Assert.Equal(DueState.Missing, s.State));

        Assert.False((await Competency(c).RecordAsync(new(id, _factory.CurrentUser.UserName, Today, true, null))).Succeeded);
        var record = (await Competency(c).RecordAsync(new(id, "tech2", Today.AddMonths(-12).AddDays(10), true, null))).Value!;
        var mine = Assert.Single(await Competency(c).StatusAsync("TECH2"));
        Assert.Equal(DueState.DueSoon, mine.State);
        Assert.True((await Competency(c).VoidAsync(record.Id, "Wrong person")).Succeeded);
        Assert.Equal(DueState.Missing, (await Competency(c).StatusAsync("tech2")).Single().State);
    }

    [Fact]
    public async Task Schedule_StoresFiles_KeepsOnlyTheNewest_AndMovesOn()
    {
        await using var c = _factory.Create();
        c.ReportDefinitions.AddRange(ReportSeedCatalog.Create());
        await c.SaveChangesAsync();
        var reports = await c.ReportDefinitions.AsNoTracking().ToListAsync();
        foreach (var report in reports) Assert.True((await Schedules(c).SaveAsync(null, new(report.Id, "csv", ReportFrequency.Daily, 0, 6, 7, 2, true))).Succeeded);
        Assert.False((await Schedules(c).SaveAsync(null, new(reports[0].Id, "docx", ReportFrequency.Daily, 0, 6, 7, 2, true))).Succeeded);
        Assert.Equal(0, await Schedules(c).RunDueAsync());

        for (var day = 1; day <= 3; day++)
        {
            _factory.Clock.UtcNow = Now.AddDays(1);
            Assert.Equal(reports.Count, await Schedules(c).RunDueAsync());
            Assert.Equal(0, await Schedules(c).RunDueAsync());
        }

        var files = await Schedules(c).ListFilesAsync();
        Assert.Equal(reports.Count * 2, files.Count);
        var opened = await Schedules(c).OpenAsync(files[0].Id, StoredReportKind.Report);
        Assert.NotEmpty(opened!.Content);
        Assert.Null(await Schedules(c).OpenAsync(files[0].Id, StoredReportKind.DowntimePacket));
        // The audit trail keeps the size of a file, never its content.
        Assert.DoesNotContain(await c.AuditEvents.AsNoTracking().Where(a => a.EntityType == nameof(StoredReport)).ToListAsync(), a => a.NewValueJson?.Contains("\"Content\"") == true);
    }

    [Fact]
    public async Task Schedule_OfADeletedReport_SaysSo()
    {
        await using var c = _factory.Create();
        c.Add(new ReportSchedule { ReportDefinitionId = 999, KeepCount = 1, DaysBack = 1, NextRunUtc = Now.AddMinutes(-1) });
        await c.SaveChangesAsync();
        Assert.Equal(0, await Schedules(c).RunDueAsync());
        var row = Assert.Single(await Schedules(c).ListAsync());
        Assert.NotNull(row.LastError);
        Assert.True(row.NextRunUtc > Now);
    }

    [Fact]
    public async Task DowntimePacket_ListsPatientsWithWork_AndEveryAntibody()
    {
        await using var c = _factory.Create();
        var busy = new Patient { MedicalRecordNumber = "DT-1", LastName = "Busy", FirstName = "Pat", DateOfBirth = new(1970, 1, 1) };
        var idle = new Patient { MedicalRecordNumber = "DT-2", LastName = "Idle", FirstName = "Pat", DateOfBirth = new(1970, 1, 1) };
        var product = new ProductType { ProductCode = "DT-RBC", Name = "Red cells", ComponentClass = ComponentClass.RedBloodCells };
        c.AddRange(busy, idle, product);
        await c.SaveChangesAsync();
        c.AddRange(
            new Specimen { PatientId = busy.Id, AccessionNumber = "ACC-DT-1", CollectedUtc = Now.AddHours(-2), ExpiresUtc = Now.AddDays(3), Status = SpecimenStatus.Accepted },
            new Specimen { PatientId = idle.Id, AccessionNumber = "ACC-DT-2", CollectedUtc = Now.AddDays(-9), ExpiresUtc = Now.AddDays(-6), Status = SpecimenStatus.Accepted },
            new PatientBloodTypeHistory { PatientId = busy.Id, Abo = AboGroup.A, RhD = RhType.Negative, IsCurrent = true },
            new AntibodyHistory { PatientId = busy.Id, AntibodySpecificity = "Anti-K", IsActive = true, Status = AntibodyStatus.Identified },
            new AntibodyHistory { PatientId = busy.Id, AntibodySpecificity = "Anti-k", IsActive = false },
            new BloodUnit { UnitNumber = "DT-U1", ProductTypeId = product.Id, Abo = AboGroup.O, RhD = RhType.Negative, Status = UnitStatus.Available, ExpiresUtc = Now.AddDays(5) },
            new BloodUnit { UnitNumber = "DT-U2", ProductTypeId = product.Id, Abo = AboGroup.O, RhD = RhType.Negative, Status = UnitStatus.Quarantine, ExpiresUtc = Now.AddDays(5) });
        await c.SaveChangesAsync();

        var model = await Packet(c).ModelAsync();
        var patient = Assert.Single(model.Patients);
        Assert.Equal("DT-1", patient.Mrn);
        Assert.Contains("Anti-K", patient.Antibodies);
        Assert.Contains("Anti-k (past)", patient.Antibodies);
        var shelf = Assert.Single(model.Units);
        Assert.Equal(("DT-U1", (string?)null), (shelf.UnitNumber, shelf.OnlyFor));
        c.Add(new Allocation { BloodProductId = (await c.BloodUnits.SingleAsync(u => u.UnitNumber == "DT-U1")).Id, PatientId = idle.Id, Status = AllocationStatus.Reserved });
        await c.SaveChangesAsync();
        Assert.Equal("DT-2", Assert.Single((await Packet(c).ModelAsync()).Units).OnlyFor);

        Assert.True(await Packet(c).IsDueAsync());
        var folder = Path.Combine(Path.GetTempPath(), $"bblis-packet-{Guid.NewGuid():N}");
        try
        {
            Assert.True((await Packet(c, folder).BuildAsync()).Succeeded);
            Assert.False(await Packet(c).IsDueAsync());
            for (var i = 0; i < DowntimePacketService.KeepCount; i++)
            {
                _factory.Clock.UtcNow = Now.AddHours(13);
                Assert.True(await Packet(c).IsDueAsync());
                Assert.True((await Packet(c, folder).BuildAsync()).Succeeded);
            }

            Assert.Equal(DowntimePacketService.KeepCount, (await Packet(c).StatusAsync()).Files.Count);
            Assert.True(new FileInfo(Assert.Single(Directory.GetFiles(folder))).Length > 1000);
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public async Task AuditCheck_FindsAChangedRow_AndMissingNewestRows()
    {
        await using var c = _factory.Create();
        for (var i = 0; i < 4; i++) await UserAsync(c, $"chain{i}");
        Assert.True((await Chain(c).CheckAsync()).Passed);
        Assert.False(await Chain(c).IsDueAsync());
        Assert.True((await Chain(c).CheckAsync()).Passed);

        var newest = await c.AuditEvents.MaxAsync(a => a.Id);
        await c.Database.ExecuteSqlRawAsync("DELETE FROM AuditEvents WHERE Id >= {0}", newest - 1);
        // A row written after the last check leaves no trace when it is removed. The one before it does.
        // The rows left still form a whole chain, so only the kept outcome shows the loss.
        var lost = await Chain(c).CheckAsync();
        Assert.False(lost.Passed);
        Assert.False((await Chain(c).LastAsync())!.Passed);

        await using var other = new SqliteContextFactory().Create();
        await UserAsync(other, "x");
        await other.Database.ExecuteSqlRawAsync("UPDATE AuditEvents SET UserName = 'someone else' WHERE Id = (SELECT MAX(Id) FROM AuditEvents)");
        Assert.False((await Chain(other).CheckAsync()).Passed);
    }

    [Fact]
    public async Task Audit_NeverHoldsPasswordHashes()
    {
        await using var c = _factory.Create();
        var user = await UserAsync(c, "secret1");
        (user.PasswordHash, user.PinHash) = ("HASH-VALUE", "PIN-VALUE");
        await c.SaveChangesAsync();
        var rows = await c.AuditEvents.AsNoTracking().Where(a => a.EntityType == nameof(User)).ToListAsync();
        Assert.Contains(rows, r => r.NewValueJson!.Contains("(hidden)"));
        Assert.DoesNotContain(rows, r => (r.NewValueJson + r.OldValueJson).Contains("HASH-VALUE") || (r.NewValueJson + r.OldValueJson).Contains("PIN-VALUE"));
    }

    private async Task<(InterfaceEndpoint Endpoint, List<Hl7MessageLog> Messages)> QueueAsync(BloodBankDbContext c, int count, int port, int maxTries = 3)
    {
        var endpoint = new InterfaceEndpoint { Name = "Lab", Direction = Hl7Direction.Outbound, Transport = InterfaceTransport.Mllp, Host = "127.0.0.1", Port = port, AckTimeoutSeconds = 2, MaxRetryCount = maxTries };
        c.Add(endpoint);
        await c.SaveChangesAsync();
        var messages = Enumerable.Range(0, count).Select(i => new Hl7MessageLog
        {
            Direction = Hl7Direction.Outbound, EndpointId = endpoint.Id, MessageType = "ORU", MessageControlId = $"Q{i}", RawMessage = "MSH|^~\\&|", Status = Hl7MessageStatus.Received, ReceivedUtc = Now.AddMinutes(i - count)
        }).ToList();
        c.AddRange(messages);
        await c.SaveChangesAsync();
        return (endpoint, messages);
    }

    /// <summary>A port nothing listens on.</summary>
    private static int ClosedPort()
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        return ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
    }

    [Fact]
    public async Task Interface_OneFailureStopsTheCycle_ThenWaitsLongerEachTime()
    {
        await using var c = _factory.Create();
        var (endpoint, messages) = await QueueAsync(c, 3, ClosedPort());
        async Task<int[]> TriesAsync() => await c.Hl7Messages.AsNoTracking().OrderBy(m => m.Id).Select(m => m.RetryCount).ToArrayAsync();

        await Sender(c).SendPendingAsync();
        Assert.Equal((int[])[1, 0, 0], await TriesAsync());
        await Sender(c).SendPendingAsync();
        Assert.Equal((int[])[1, 0, 0], await TriesAsync());
        _factory.Clock.UtcNow = Now.AddSeconds(31);
        await Sender(c).SendPendingAsync();
        _factory.Clock.UtcNow = Now.AddSeconds(31);
        await Sender(c).SendPendingAsync();
        Assert.Equal((int[])[2, 0, 0], await TriesAsync());
        await Sender(c).SendPendingAsync(ignoreWaits: true);
        // The first one is out of tries and no longer holds up the next.
        await Sender(c).SendPendingAsync();
        Assert.Equal((int[])[3, 1, 0], await TriesAsync());

        var health = Assert.Single(await Health(c).GetAsync());
        Assert.Equal((2, 1, 1, 0), (health.Waiting, health.Retrying, health.GaveUp, health.Refused));
        Assert.NotNull(health.NextRetryUtc);
        Assert.Single(await Health(c).ListProblemsAsync());

        Assert.Equal(1, (await Health(c).SendAgainAsync(endpoint.Id)).Value);
        Assert.Equal((int[])[0, 1, 0], await TriesAsync());
        Assert.False((await Health(c).SendAgainAsync(endpoint.Id)).Succeeded);
        Assert.NotEmpty(messages);
    }

    [Fact]
    public async Task Interface_TurnedOff_HoldsMessages()
    {
        await using var c = _factory.Create();
        var (endpoint, _) = await QueueAsync(c, 2, ClosedPort());
        endpoint.IsEnabled = false;
        await c.SaveChangesAsync();
        Assert.Equal(0, await Sender(c).SendPendingAsync());
        Assert.All(await c.Hl7Messages.AsNoTracking().ToListAsync(), m => Assert.Equal(0, m.RetryCount));
        Assert.Contains("turned off", Assert.Single(await Health(c).ListProblemsAsync()).Problem);
    }

    [Fact]
    public async Task ReagentTrend_AndLotComparison()
    {
        await using var c = _factory.Create();
        var reagent = new Reagent { Code = "RG-T", Name = "Anti-A" };
        var other = new Reagent { Code = "RG-O", Name = "Anti-B" };
        c.AddRange(reagent, other);
        await c.SaveChangesAsync();
        ReagentLot Lot(long id, string n) => new() { ReagentId = id, LotNumber = n, ReceivedUtc = Now.AddDays(-20), ExpiresUtc = Now.AddDays(60) };
        ReagentLot one = Lot(reagent.Id, "L1"), two = Lot(reagent.Id, "L2"), wrong = Lot(other.Id, "L3");
        c.AddRange(one, two, wrong);
        await c.SaveChangesAsync();
        c.AddRange(
            new ReagentDailyQc { ReagentLotId = one.Id, QcDateUtc = Now.Date.AddDays(-2), PerformedUtc = Now.AddDays(-2), ExpectedResult = "4+", ObservedResult = "4+", Passed = true, PerformedBy = "t" },
            new ReagentDailyQc { ReagentLotId = one.Id, QcDateUtc = Now.Date.AddDays(-1), PerformedUtc = Now.AddDays(-1), ExpectedResult = "4+", ObservedResult = "2+", Passed = false, PerformedBy = "t" });
        await c.SaveChangesAsync();

        ReagentTrendService service = new(Repo<ReagentLot>(c), Repo<ReagentDailyQc>(c), Repo<ReagentLotComparison>(c), c, _factory.Clock, _factory.CurrentUser);
        Assert.False((await service.CompareAsync(new(one.Id, wrong.Id, "S1", "4+", "4+", true, null))).Succeeded);
        Assert.False((await service.CompareAsync(new(one.Id, two.Id, "S1", "4+", "1+", false, null))).Succeeded);
        Assert.True((await service.CompareAsync(new(one.Id, two.Id, "S1", "4+", "4+", true, null))).Succeeded);
        var trend = await service.GetAsync(reagent.Id, 90);
        Assert.Equal([4m, 2m], trend.Runs.Select(r => r.ObservedGrade!.Value));
        Assert.Equal((2, 1), trend.Lots.Where(l => l.LotNumber == "L1").Select(l => (l.Runs, l.Passed)).Single());
        Assert.Single(trend.Comparisons);
    }

    [Fact]
    public async Task Indicators_AndHemovigilance_CountTheSameTransfusions()
    {
        await using var c = _factory.Create();
        var patient = new Patient { MedicalRecordNumber = "QI-1", LastName = "Secretname", FirstName = "Pat", DateOfBirth = new(1970, 1, 1) };
        var product = new ProductType { ProductCode = "QI-RBC", Name = "Red cells", ComponentClass = ComponentClass.RedBloodCells };
        c.AddRange(patient, product);
        await c.SaveChangesAsync();
        BloodUnit Unit(string n, UnitStatus s) => new() { UnitNumber = n, ProductTypeId = product.Id, Abo = AboGroup.O, RhD = RhType.Positive, Status = s, ExpiresUtc = Now.AddDays(5) };
        BloodUnit given = Unit("QI-1", UnitStatus.Transfused), lost = Unit("QI-2", UnitStatus.Discarded);
        c.AddRange(given, lost);
        await c.SaveChangesAsync();
        var issue = new Issue { PatientId = patient.Id, BloodProductId = given.Id, IssuedUtc = Now.AddHours(-3), IssuedBy = "t" };
        c.Add(issue);
        await c.SaveChangesAsync();
        var transfusion = new TransfusionEvent { IssueId = issue.Id, BloodProductId = given.Id, PatientId = patient.Id, StartUtc = Now.AddHours(-2), StopUtc = Now.AddHours(-1), FinalDisposition = TransfusionDisposition.Completed };
        c.Add(transfusion);
        c.Set<InventoryStatusHistory>().Add(new InventoryStatusHistory { BloodProductId = lost.Id, FromStatus = UnitStatus.Available, ToStatus = UnitStatus.Discarded, ChangedUtc = Now.AddHours(-1), ChangedBy = "t" });
        await c.SaveChangesAsync();
        var reaction = new ReactionInvestigation { TransfusionEventId = transfusion.Id, PatientId = patient.Id, BloodProductId = given.Id, ReportedUtc = Now, Severity = ReactionSeverity.Mild };
        c.Add(reaction);
        await c.SaveChangesAsync();

        QualityIndicatorService indicators = new(new DiscardReader(c), Repo<TransfusionEvent>(c), Repo<Deviation>(c), Repo<ReactionInvestigation>(c),
            new UtilizationService(Repo<Crossmatch>(c), Repo<Issue>(c), Repo<TransfusionEvent>(c), Repo<Order>(c), Repo<OrderingLocation>(c), Repo<OrderingProvider>(c), _factory.Clock),
            new TurnaroundService(Repo<TestResult>(c), Repo<Order>(c), Repo<Specimen>(c), Repo<TestDefinition>(c), Policy(c)), Repo<QualityTarget>(c), c, _factory.Clock);
        Assert.True((await indicators.SaveTargetAsync(QualityIndicator.WastagePercent, 5)).Succeeded);
        var rows = (await indicators.GetAsync(3)).ToDictionary(i => i.Indicator);
        Assert.Equal(3, rows[QualityIndicator.WastedUnits].Points.Count);
        Assert.Equal(1, rows[QualityIndicator.WastedUnits].Points[^1].Value);
        Assert.Equal(50, rows[QualityIndicator.WastagePercent].Points[^1].Value);
        Assert.Null(rows[QualityIndicator.WastagePercent].Points[0].Value);
        Assert.Equal(1000, rows[QualityIndicator.ReactionsPerThousand].Points[^1].Value);
        Assert.Equal(5, rows[QualityIndicator.WastagePercent].Target);
        Assert.True((await indicators.SaveTargetAsync(QualityIndicator.WastagePercent, null)).Succeeded);
        Assert.Null((await indicators.GetAsync(1)).Single(i => i.Indicator == QualityIndicator.WastagePercent).Target);

        HemovigilanceService hemo = new(Repo<ReactionInvestigation>(c), Repo<HemovigilanceTerm>(c), Repo<BloodUnit>(c), Repo<ProductType>(c), Repo<TransfusionEvent>(c), Audit(c), c);
        var category = (await hemo.SaveTermAsync(null, new(HemovigilanceListKind.Category, "alg", "Allergic", 1, true))).Value!;
        var level = (await hemo.SaveTermAsync(null, new(HemovigilanceListKind.Imputability, "pos", "Possible", 1, true))).Value!;
        Assert.False((await hemo.ClassifyAsync(reaction.Id, new(level.Id, category.Id))).Succeeded);
        Assert.Equal(1, (await hemo.SummaryAsync(Today, Today)).NotClassified);
        Assert.True((await hemo.ClassifyAsync(reaction.Id, new(category.Id, level.Id))).Succeeded);
        var summary = await hemo.SummaryAsync(Today, Today);
        Assert.Equal((0, 1), (summary.NotClassified, summary.TransfusedByComponent["RedBloodCells"]));
        Assert.Equal("Allergic", Assert.Single(summary.Counts).Category);
        var csv = System.Text.Encoding.UTF8.GetString(await hemo.ExportAsync(Today, Today, cases: true));
        Assert.Contains("Allergic", csv);
        Assert.DoesNotContain("Secretname", csv);
        Assert.DoesNotContain("QI-1", csv);
    }
}
