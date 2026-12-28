using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Quality;
using BloodBankLIS.Application.Reporting;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Persistence;
using BloodBankLIS.Infrastructure.Reporting;
using BloodBankLIS.Printing.Rendering;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BloodBankLIS.Integration.Tests;

/// <summary>Procedures, proficiency testing, inspections, quality alerts, transfusion use, and workload.</summary>
public sealed class QualitySystemTests : IDisposable
{
    private readonly SqliteContextFactory _factory = new();
    private readonly BloodBankDbContext _db;
    private readonly PasswordSignatures _signatures = new();

    public QualitySystemTests()
    {
        _db = _factory.Create();
        foreach (var name in new[] { "tech-test", "chief", "tech2" }) _db.Add(new User { UserName = name, DisplayName = name, IsActive = true });
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
        _factory.Dispose();
    }

    private DateTime Now => _factory.Clock.UtcNow;
    private DateOnly Today => FacilityTime.Day(Now);

    private EfRepository<T> Repo<T>() where T : Domain.Common.BaseEntity => new(_db);

    private FacilityPolicyService Policy => new(Repo<SystemSetting>());

    private ICurrentUser As(string? name) => name is null ? _factory.CurrentUser : new TestCurrentUser(name, null);

    private ProcedureService Procedures(string? user = null) => new(Repo<Procedure>(), Repo<ProcedureVersion>(), Repo<ProcedureReader>(), Repo<ProcedureReceipt>(), Repo<RecordFile>(), Repo<RecordFileContent>(), Repo<User>(), _signatures, Policy, _db, _factory.Clock, As(user));

    private ProficiencyService Proficiency => new(Repo<ProficiencySurvey>(), Repo<ProficiencyResult>(), Repo<Deviation>(), Policy, _db, _factory.Clock, _factory.CurrentUser);

    private InspectionService Inspections => new(Repo<InspectionForm>(), Repo<InspectionQuestion>(), Repo<Inspection>(), Repo<InspectionAnswer>(), Repo<Deviation>(), Policy, _db, _factory.Clock, _factory.CurrentUser);

    private QualityIndicatorService Indicators => new(new DiscardReader(_db), Repo<TransfusionEvent>(), Repo<Deviation>(), Repo<ReactionInvestigation>(),
        new UtilizationService(Repo<Crossmatch>(), Repo<Issue>(), Repo<TransfusionEvent>(), Repo<Order>(), Repo<OrderingLocation>(), Repo<OrderingProvider>(), _factory.Clock),
        new TurnaroundService(Repo<TestResult>(), Repo<Order>(), Repo<Specimen>(), Repo<TestDefinition>(), Policy), Repo<QualityTarget>(), _db, _factory.Clock);

    private QualityWatchService Watch => new(Procedures(), Proficiency, Inspections, Indicators, _factory.Clock);

    private async Task<(Procedure Procedure, ProcedureVersion Version)> DraftAsync(bool everyone = false, params string[] readers)
    {
        var p = await Procedures().SaveAsync(null, new("BB-001", "Issue of blood", null, 24, everyone, true, readers));
        Assert.True(p.Succeeded, p.Error);
        var v = await Procedures().AddVersionAsync(p.Value!.Id, "1.0", "First version", "bb001.pdf", "%PDF-1.4 one"u8.ToArray());
        Assert.True(v.Succeeded, v.Error);
        return (p.Value, v.Value!);
    }

    [Fact]
    public async Task Procedure_IsInForceOnlyAfterSomeoneElseApprovesIt()
    {
        var (_, v) = await DraftAsync(everyone: true);
        Assert.Empty(await Procedures().ListAsync(false));
        Assert.Contains("Someone else", (await Procedures().ApproveAsync(v.Id, new(Today, PasswordSignatures.Secret))).Error);
        Assert.False((await Procedures("chief").ApproveAsync(v.Id, new(Today, "wrong"))).Succeeded);
        Assert.False((await Procedures("chief").ApproveAsync(v.Id, new(Today.AddDays(-1), PasswordSignatures.Secret))).Succeeded);
        Assert.True((await Procedures("chief").ApproveAsync(v.Id, new(Today, PasswordSignatures.Secret))).Succeeded);
        var row = Assert.Single(await Procedures().ListAsync(false));
        Assert.Equal(("1.0", "chief", true), (row.InForce!.Label, row.InForce.ApprovedBy, row.IMustSign));
        Assert.Null(row.Versions);
        Assert.Null(row.Receipts);
        Assert.False((await Procedures("chief").ApproveAsync(v.Id, new(Today, PasswordSignatures.Secret))).Succeeded);
    }

    [Fact]
    public async Task Procedure_IsSignedOncePerVersion_AndANewVersionMustBeSignedAgain()
    {
        var (p, v) = await DraftAsync(false, "tech-test", "nobody");
        await Procedures("chief").ApproveAsync(v.Id, new(Today, PasswordSignatures.Secret));
        Assert.False(Assert.Single(await Procedures("tech2").ListAsync(false)).IMustSign);
        Assert.False((await Procedures().SignAsync(v.Id, new("wrong"))).Succeeded);
        Assert.True((await Procedures().SignAsync(v.Id, new(PasswordSignatures.Secret))).Succeeded);
        Assert.Contains("already", (await Procedures().SignAsync(v.Id, new(PasswordSignatures.Secret))).Error);
        Assert.Empty((await Watch.ListAsync())[AlertRule.ProcedureUnread]);

        var next = (await Procedures().AddVersionAsync(p.Id, "2.0", "New form", "bb001.pdf", "%PDF-1.4 two"u8.ToArray())).Value!;
        Assert.False((await Procedures().AddVersionAsync(p.Id, "2.0", "Again", "bb001.pdf", "%PDF-1.4 x"u8.ToArray())).Succeeded);
        Assert.False((await Procedures().SignAsync(next.Id, new(PasswordSignatures.Secret))).Succeeded);
        await Procedures("chief").ApproveAsync(next.Id, new(Today.AddDays(3), PasswordSignatures.Secret));
        var row = Assert.Single(await Procedures().ListAsync(true));
        Assert.Equal(("1.0", "2.0", true), (row.InForce!.Label, row.ToRead!.Label, row.IMustSign));
        Assert.Empty((await Watch.ListAsync())[AlertRule.ProcedureUnread]);
        _factory.Clock.UtcNow = Now.AddDays(3);
        Assert.Contains("1 person", Assert.Single((await Watch.ListAsync())[AlertRule.ProcedureUnread]).Message);
        // Taking a reader off keeps what they signed.
        await Procedures().SaveAsync(p.Id, new("BB-001", "Issue of blood", null, 24, false, true, []));
        Assert.Empty((await Watch.ListAsync())[AlertRule.ProcedureUnread]);
        Assert.Equal(1, await _db.ProcedureReceipts.CountAsync());
    }

    [Fact]
    public async Task Procedure_ReviewOverdueAlerts_UntilItIsReviewedOrWithdrawn()
    {
        var (p, v) = await DraftAsync();
        await Procedures("chief").ApproveAsync(v.Id, new(Today, PasswordSignatures.Secret));
        _factory.Clock.UtcNow = Now.AddMonths(25);
        Assert.Single((await Watch.ListAsync())[AlertRule.ProcedureReview]);
        Assert.True((await Procedures("chief").ReviewAsync(v.Id)).Succeeded);
        Assert.Empty((await Watch.ListAsync())[AlertRule.ProcedureReview]);
        Assert.False((await Procedures().WithdrawAsync(v.Id, " ")).Succeeded);
        Assert.True((await Procedures().WithdrawAsync(v.Id, "Service ended")).Succeeded);
        Assert.False((await Procedures().ReviewAsync(v.Id)).Succeeded);
        Assert.Empty(await Procedures().ListAsync(false));
    }

    [Fact]
    public async Task Survey_KeepsWhatWasReported_AndAResultNotAcceptedOpensADeviation()
    {
        Assert.False((await Proficiency.SaveAsync(null, new("Program", "2026-A", Today, Today.AddDays(-1), null))).Succeeded);
        var survey = (await Proficiency.SaveAsync(null, new("Program", "2026-A", Today, Today.AddDays(5), null))).Value!;
        Assert.Single((await Watch.ListAsync())[AlertRule.ProficiencyDue]);
        Assert.False((await Proficiency.SubmitAsync(survey.Id)).Succeeded);
        var one = (await Proficiency.SaveResultAsync(survey.Id, null, new("S1", "ABO", "Tech Two", null, null))).Value!;
        Assert.False((await Proficiency.SaveResultAsync(survey.Id, null, new("S1", "ABO", "Tech Two", Today, "O"))).Succeeded);
        Assert.False((await Proficiency.SubmitAsync(survey.Id)).Succeeded);
        Assert.True((await Proficiency.SaveResultAsync(survey.Id, one.Id, new("S1", "ABO", "Tech Two", Today, "O"))).Succeeded);
        var two = (await Proficiency.SaveResultAsync(survey.Id, null, new("S2", "ABO", "Tech Two", Today, "A"))).Value!;
        Assert.True((await Proficiency.SubmitAsync(survey.Id)).Succeeded);
        Assert.False((await Proficiency.SaveResultAsync(survey.Id, one.Id, new("S1", "ABO", "Tech Two", Today, "B"))).Succeeded);
        Assert.Empty((await Watch.ListAsync())[AlertRule.ProficiencyDue]);

        Assert.False((await Proficiency.EvaluateAsync(survey.Id, new(Today, [new(one.Id, "O", true, null)]))).Succeeded);
        Assert.True((await Proficiency.EvaluateAsync(survey.Id, new(Today, [new(one.Id, "O", true, null), new(two.Id, "B", false, null)]))).Succeeded);
        var deviation = await _db.Deviations.SingleAsync();
        Assert.Contains("S2, ABO: we reported A, expected B", deviation.Description);
        Assert.DoesNotContain("S1", deviation.Description);
        Assert.Equal(deviation.Id, Assert.Single(await Proficiency.ListAsync()).DeviationId);
    }

    [Fact]
    public async Task Inspection_KeepsItsQuestions_AndEachFindingOpensADeviation()
    {
        var form = (await Inspections.SaveFormAsync(null, new("Monthly", 30, Today.AddDays(-1), true, "Logs signed\nAlarms tested\nLabels current"))).Value!;
        Assert.Single((await Watch.ListAsync())[AlertRule.InspectionDue]);
        var run = (await Inspections.StartAsync(form.Id, new(null))).Value!;
        Assert.False((await Inspections.StartAsync(form.Id, new(" "))).Succeeded);
        await Inspections.SaveFormAsync(form.Id, new("Monthly", 30, Today.AddDays(-1), true, "Alarms tested\nLogs signed\nNew question"));
        var open = (await Inspections.GetAsync()).Inspections.Single();
        Assert.Equal(["Logs signed", "Alarms tested", "Labels current"], open.Answers.Select(a => a.Question));
        Assert.False((await Inspections.FinishAsync(run.Id)).Succeeded);
        await Inspections.AnswerAsync(open.Answers[0].Id, new(InspectionResult.Finding, "Two days missing"));
        await Inspections.AnswerAsync(open.Answers[1].Id, new(InspectionResult.Meets, null));
        await Inspections.AnswerAsync(open.Answers[2].Id, new(InspectionResult.NotApplicable, null));
        Assert.True((await Inspections.FinishAsync(run.Id)).Succeeded);
        Assert.False((await Inspections.AnswerAsync(open.Answers[1].Id, new(InspectionResult.Finding, "x"))).Succeeded);

        var board = await Inspections.GetAsync();
        var deviation = await _db.Deviations.SingleAsync();
        Assert.Contains("Two days missing", deviation.Description);
        Assert.Equal(deviation.Id, board.Inspections.Single().Answers[0].DeviationId);
        Assert.Equal(["Alarms tested", "Logs signed", "New question"], board.Forms.Single().Questions);
        Assert.Equal(Today.AddDays(30), board.Forms.Single().NextDueOn);
        Assert.Empty((await Watch.ListAsync())[AlertRule.InspectionDue]);
    }

    [Fact]
    public async Task QualityTarget_AlertsForTheLastFullMonthOnly()
    {
        _db.Deviations.Add(new Deviation { Title = "x", Description = "x", ReportedUtc = Now.AddMonths(-1) });
        await _db.SaveChangesAsync();
        Assert.Empty((await Watch.ListAsync())[AlertRule.QualityTargetMissed]);
        await Indicators.SaveTargetAsync(QualityIndicator.DeviationsReported, 0);
        var alert = Assert.Single((await Watch.ListAsync())[AlertRule.QualityTargetMissed]);
        Assert.EndsWith("202604", alert.Key);
        await Indicators.SaveTargetAsync(QualityIndicator.DeviationsReported, 1);
        Assert.Empty((await Watch.ListAsync())[AlertRule.QualityTargetMissed]);
    }

    [Fact]
    public async Task TransfusionUse_CountsByProviderAndLocation_AndShowsOnlyRecentValuesBefore()
    {
        var product = new ProductType { ProductCode = "RBC", Name = "Red cells", ComponentClass = ComponentClass.RedBloodCells };
        var location = new OrderingLocation { Code = "ICU", Name = "Intensive care" };
        var patient = new Patient { MedicalRecordNumber = "M1", LastName = "Doe", FirstName = "Ann" };
        _db.AddRange(product, location, patient);
        await _db.SaveChangesAsync();
        var visit = new Encounter { PatientId = patient.Id, VisitNumber = "V1" };
        _db.Add(visit);
        await _db.SaveChangesAsync();
        var order = new Order { OrderNumber = "O1", PatientId = patient.Id, EncounterId = visit.Id, OrderingLocationId = location.Id, OrderingProvider = "Dr. Lee", OrderName = "RBC" };
        _db.Add(order);
        await _db.SaveChangesAsync();
        async Task GiveAsync(string number, DateTime at, TransfusionDisposition outcome, long? orderId)
        {
            var unit = new BloodUnit { UnitNumber = number, ProductTypeId = product.Id, ExpiresUtc = Now.AddDays(9), Status = UnitStatus.Transfused };
            _db.Add(unit);
            await _db.SaveChangesAsync();
            var issue = new Issue { BloodProductId = unit.Id, PatientId = patient.Id, OrderId = orderId, IssuedUtc = at, IssueType = IssueType.EmergencyRelease };
            _db.Add(issue);
            await _db.SaveChangesAsync();
            _db.Add(new TransfusionEvent { IssueId = issue.Id, BloodProductId = unit.Id, PatientId = patient.Id, StartUtc = at, FinalDisposition = outcome });
            await _db.SaveChangesAsync();
        }

        await GiveAsync("U1", Now, TransfusionDisposition.Completed, order.Id);
        await GiveAsync("U2", Now, TransfusionDisposition.Wasted, order.Id);
        await GiveAsync("U3", Now, TransfusionDisposition.Completed, null);
        void Value(string code, decimal value, double hours) => _db.Add(new PatientLabValue { PatientId = patient.Id, Code = code, Name = code, Value = value, CollectedUtc = Now.AddHours(hours) });
        Value("HGB", 9, -20);
        Value("HGB", 6.5m, -2);
        Value("HGB", 8, 1);
        Value("PLT", 50, -80);
        await _db.SaveChangesAsync();

        var service = new TransfusionUseService(Repo<TransfusionEvent>(), Repo<Issue>(), Repo<Order>(), Repo<OrderingLocation>(), Repo<OrderingProvider>(), Repo<Patient>(), Repo<BloodUnit>(), Repo<ProductType>(), Repo<PatientLabValue>(),
            new TabularReportRenderer(), new AuditWriter(_db, _factory.Clock, _factory.CurrentUser), _db);
        var rows = await service.GetAsync(Today, Today, TransfusionGrouping.Provider);
        Assert.Equal([UtilizationService.NoOrder, "Dr. Lee"], rows.Select(r => r.Name));
        var lee = rows[1];
        Assert.Equal((1, 1, 1, 1), (lee.Patients, lee.Units, lee.RedCells, lee.Emergency));
        Assert.StartsWith("HGB 6.5", Assert.Single(lee.Rows[0].LastValues));
        Assert.Equal("Intensive care", lee.Rows[0].OtherGroup);
        Assert.Contains(await service.GetAsync(Today, Today, TransfusionGrouping.Location), g => g.Name == "Intensive care");
        Assert.Empty(await service.GetAsync(Today.AddDays(1), Today.AddDays(1), TransfusionGrouping.Provider));
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString((await service.PrintAsync(Today, Today, TransfusionGrouping.Provider, "Dr. Lee"))!, 0, 4));
        Assert.Null(await service.PrintAsync(Today, Today, TransfusionGrouping.Provider, "Nobody"));
    }

    [Fact]
    public async Task Workload_CountsEachHourOnTheFacilityClock_AndEachShift()
    {
        var patient = new Patient { MedicalRecordNumber = "M2", LastName = "Doe", FirstName = "Bo" };
        _db.Add(patient);
        await _db.SaveChangesAsync();
        foreach (var hour in new[] { 3, 8, 8, 16 })
            _db.Add(new Specimen { AccessionNumber = $"A{Guid.NewGuid():N}"[..12], PatientId = patient.Id, CollectedUtc = Now, ReceivedUtc = FacilityTime.StartOfDayUtc(Today).AddHours(hour) });
        await _db.SaveChangesAsync();
        var service = new WorkloadService(Repo<TestResult>(), Repo<Specimen>(), Repo<Crossmatch>(), Repo<Issue>(), Repo<UnitModification>(), Repo<TestDefinition>(), Policy);
        var load = await service.GetAsync(Today, Today);
        var received = load.Work[0];
        Assert.Equal((4, 2, 1), (received.Total, received.ByHour[8], received.ByHour[3]));
        Assert.Equal([2, 1, 1], received.ByShift);
        Assert.Equal(4, received.ByWeekday[(int)Today.DayOfWeek]);
        Assert.Equal(0, (await service.GetAsync(Today.AddDays(1), Today.AddDays(1))).Work[0].Total);
    }

    private sealed class PasswordSignatures : ISignatureService
    {
        public const string Secret = "right";
        private long _next;

        public Task<OperationResult<long>> RecordAsync(string action, string meaningOfSignature, string? contextType = null, long? contextId = null, string? reauthenticationSecret = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(reauthenticationSecret == Secret ? OperationResult<long>.Ok(++_next) : OperationResult<long>.Fail("Wrong password."));

        public Task<bool> IsValidForCurrentUserAsync(long signatureId, string? expectedAction = null, CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task<bool> ConsumeAsync(long signatureId, CancellationToken cancellationToken = default) => Task.FromResult(true);
    }
}
