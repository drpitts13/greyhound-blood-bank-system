using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Desk;
using BloodBankLIS.Application.Issuing;
using BloodBankLIS.Application.Modifications;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BloodBankLIS.Integration.Tests;

/// <summary>Downtime forms, holds, the preparation board, ward status, and override review.</summary>
public partial class Phase4IssuingTests
{
    /// <summary>These tests move the clock, so each has a database and clock of its own.</summary>
    private SqliteContextFactory Fresh() => _factory = new SqliteContextFactory();

    private DateTime Now => _factory.Clock.UtcNow;

    private static EfRepository<T> Repo<T>(BloodBankDbContext c) where T : Domain.Common.BaseEntity => new(c);

    private DowntimeEntryService Downtime(BloodBankDbContext c, string user = "tech-test") => new(Repo<DowntimeEpisode>(c), Repo<DowntimeEntry>(c), Repo<BloodUnit>(c), Repo<Issue>(c), Repo<Patient>(c), Issuing(c), c, _factory.Clock, new TestCurrentUser(user, null));

    private HoldService Holds(BloodBankDbContext c) => new(Repo<Allocation>(c), Repo<BloodUnit>(c), Repo<ProductType>(c), Repo<Patient>(c), new FacilityPolicyService(Repo<SystemSetting>(c)), Compatibility(c), c, _factory.Clock);

    private PreparationService Preparation(BloodBankDbContext c) => new(Repo<PreparationTask>(c), Repo<UnitModification>(c), Repo<UnitModificationUnit>(c), Repo<OrderAction>(c), Repo<ActionDefinition>(c), Repo<Order>(c),
        Repo<BloodUnit>(c), Repo<ProductType>(c), Repo<Allocation>(c), Repo<Patient>(c), Modify(c), c, _factory.Clock, _factory.CurrentUser);

    private BloodProductModificationService Modify(BloodBankDbContext c) => new(new InventoryRepository(c), Repo<ModificationRule>(c), Repo<ProductType>(c), Repo<ExpirationModificationCode>(c), Repo<UnitModification>(c), Repo<UnitModificationUnit>(c),
        c, _factory.Clock, _factory.CurrentUser, new AuditWriter(c, _factory.Clock, _factory.CurrentUser), locations: Repo<InventoryLocation>(c));

    private OverrideSignOffService Reviews(BloodBankDbContext c, string user) => new(Repo<Override>(c), Repo<OverrideReview>(c), Repo<Allocation>(c), Repo<BloodUnit>(c), Repo<Specimen>(c), Repo<TestResult>(c), Repo<Order>(c), Repo<Patient>(c),
        new DeviationService(Repo<Deviation>(c), c, _factory.Clock, new TestCurrentUser(user, null), new AuditWriter(c, _factory.Clock, _factory.CurrentUser)), c, _factory.Clock, new TestCurrentUser(user, null));

    private SaveDowntimeEntryRequest Paper(Scenario s, DowntimeEntryKind kind, double hoursAgo, string form = "F-1") => new(form, kind, Now.AddHours(-hoursAgo), s.UnitNumber, "RN Paper",
        Mrn: s.Mrn, DateOfBirth: s.DateOfBirth, ReturnReason: "Not needed", TemperatureAcceptable: true, SealAcceptable: true, AppearanceAcceptable: true);

    private async Task<long> OutageAsync(BloodBankDbContext c, double hoursAgo = 10)
    {
        var opened = await Downtime(c).SaveOutageAsync(null, new("Server room power", Now.AddHours(-hoursAgo)));
        Assert.True(opened.Succeeded, opened.Error);
        return opened.Value!.Id;
    }

    [Fact]
    public async Task Downtime_FilesAnIssueAndTransfusionAtThePaperTime_EvenAfterTheUnitExpired()
    {
        using var own = Fresh();
        var s = await SeedAsync("DOWN-1");
        await RecordCompatibleCrossmatchAsync(s);
        await AllocateAsync(s);
        _factory.Clock.UtcNow = Now.AddDays(20).AddHours(2);
        await using var c = _factory.Create();
        var outage = await OutageAsync(c);
        var service = Downtime(c);

        // The specimen and crossmatch lapsed long ago: the rules still say so for that time.
        var late = await service.SaveAsync(outage, null, Paper(s, DowntimeEntryKind.Issue, 4) with { OverrideReason = "Specimen and unit close to expiration", AuthorizedBy = "Dr. A" });
        Assert.True(late.Succeeded, late.Error);
        Assert.Equal(DowntimeEntryStatus.Waiting, late.Value!.Status);
        Assert.False(string.IsNullOrWhiteSpace(late.Value.Problem));
        Assert.Equal(UnitStatus.Assigned, (await c.BloodUnits.AsNoTracking().SingleAsync(u => u.Id == s.UnitId)).Status);

        foreach (var specimen in c.Specimens) specimen.ExpiresUtc = Now;
        foreach (var match in c.Crossmatches) match.ExpiresUtc = Now;
        await c.SaveChangesAsync();
        var filed = await service.FileAsync(late.Value.Id);
        Assert.Equal((DowntimeEntryStatus.Filed, (string?)null), (filed.Value!.Status, filed.Value.Problem));
        var issue = await c.Issues.SingleAsync(i => i.Id == filed.Value.IssueId);
        Assert.Equal(Now.AddHours(-4), issue.IssuedUtc);
        Assert.Contains("RN Paper", issue.Comment);

        var given = await service.SaveAsync(outage, null, Paper(s, DowntimeEntryKind.Transfusion, 3) with { StopUtc = Now.AddHours(-1) });
        Assert.True(given.Value!.Status == DowntimeEntryStatus.Filed, given.Value.Problem);
        Assert.Equal(UnitStatus.Transfused, (await c.BloodUnits.SingleAsync(u => u.Id == s.UnitId)).Status);
        Assert.False((await service.SaveAsync(outage, null, Paper(s, DowntimeEntryKind.Transfusion, 3))).Succeeded);
    }

    [Fact]
    public async Task Downtime_KeepsARefusedForm_AndAnUnsafeIssueIsNeverFiled()
    {
        using var own = Fresh();
        var s = await SeedAsync("DOWN-2", patientAbo: AboGroup.O, unitAbo: AboGroup.A);
        await using var c = _factory.Create();
        var outage = await OutageAsync(c);
        var service = Downtime(c);
        var entry = (await service.SaveAsync(outage, null, Paper(s, DowntimeEntryKind.Issue, 2))).Value!;
        Assert.Equal(DowntimeEntryStatus.Waiting, entry.Status);
        Assert.Empty(c.Issues);

        var back = (await service.SaveAsync(outage, null, Paper(s, DowntimeEntryKind.Return, 1, "F-2"))).Value!;
        Assert.Contains("not on record as issued", back.Problem);
        Assert.False((await service.SetAsideAsync(back.Id, " ")).Succeeded);
        Assert.True((await service.SetAsideAsync(back.Id, "Unit never left")).Succeeded);
        Assert.False((await service.FileAsync(back.Id)).Succeeded);
        Assert.False((await service.SaveAsync(outage, null, Paper(s, DowntimeEntryKind.Issue, 30, "F-3"))).Succeeded);
    }

    [Fact]
    public async Task Downtime_ClosesOnlyWhenFormsAreFiledCheckedByAnother_AndCounted()
    {
        using var own = Fresh();
        var s = await SeedAsync("DOWN-3");
        // Tested and reserved before the outage: a paper issue is judged at the time on the paper.
        var start = Now;
        _factory.Clock.UtcNow = start.AddHours(-0.9);
        await RecordCompatibleCrossmatchAsync(s);
        await AllocateAsync(s);
        _factory.Clock.UtcNow = start;
        await using var c = _factory.Create();
        var outage = await OutageAsync(c, 0.5);
        var service = Downtime(c);
        var entry = (await service.SaveAsync(outage, null, Paper(s, DowntimeEntryKind.Issue, 0.25))).Value!;
        Assert.True(entry.Status == DowntimeEntryStatus.Filed, entry.Problem);
        Assert.True((await service.SaveOutageAsync(outage, new("Server room power", Now.AddHours(-0.5), Now, 2))).Succeeded);

        Assert.False((await service.CheckAsync(entry.Id)).Succeeded);
        Assert.False((await service.CloseAsync(outage, "Form 2 was blank")).Succeeded);
        Assert.True((await Downtime(c, "second-tech").CheckAsync(entry.Id)).Succeeded);
        Assert.False((await service.CloseAsync(outage, null)).Succeeded);
        Assert.True((await service.CloseAsync(outage, "Form 2 was blank")).Succeeded);
        Assert.False((await service.SaveAsync(outage, null, Paper(s, DowntimeEntryKind.Return, 0.1, "F-2"))).Succeeded);
    }

    [Fact]
    public async Task Downtime_ReturnUsesTheTimeOutOnPaper()
    {
        using var own = Fresh();
        var s = await SeedAsync("DOWN-4");
        // Tested and reserved before the outage: a paper issue is judged at the time on the paper.
        var start = Now;
        _factory.Clock.UtcNow = start.AddHours(-0.9);
        await RecordCompatibleCrossmatchAsync(s);
        await AllocateAsync(s);
        _factory.Clock.UtcNow = start;
        await using var c = _factory.Create();
        var outage = await OutageAsync(c, 1);
        var service = Downtime(c);
        Assert.Equal(DowntimeEntryStatus.Filed, (await service.SaveAsync(outage, null, Paper(s, DowntimeEntryKind.Issue, 0.5))).Value!.Status);
        _factory.Clock.UtcNow = Now.AddHours(8);
        // Back after 15 minutes on paper, though it is entered hours later. The seal was broken, so it goes to quarantine, never to stock; the discard step disposes of it.
        var back = (await service.SaveAsync(outage, null, Paper(s, DowntimeEntryKind.Return, 8.25) with { SealAcceptable = false })).Value!;
        Assert.True(back.Status == DowntimeEntryStatus.Filed, back.Problem);
        Assert.Equal(UnitStatus.Quarantine, (await c.BloodUnits.SingleAsync(u => u.Id == s.UnitId)).Status);
        Assert.Equal(Now.AddHours(-8.25), (await c.Returns.SingleAsync()).ReturnedUtc);
    }

    [Fact]
    public async Task Holds_AreListedAndExtended_AndReleasedAloneOnlyWhenTurnedOn()
    {
        using var own = Fresh();
        var s = await SeedAsync("HOLD-1");
        await AllocateAsync(s);
        await using var c = _factory.Create();
        Assert.Equal(HoldState.Current, Assert.Single((await Holds(c).ListAsync()).Holds).State);
        _factory.Clock.UtcNow = Now.AddHours(73);
        var ended = Assert.Single((await Holds(c).ListAsync()).Holds);
        Assert.Equal(HoldState.Ended, ended.State);
        Assert.Equal(0, (await Holds(c).ReleaseEndedAsync()).Released);

        Assert.False((await Holds(c).ExtendAsync(ended.AllocationId, Now.AddHours(-1))).Succeeded);
        Assert.False((await Holds(c).ExtendAsync(ended.AllocationId, Now.AddDays(60))).Succeeded);
        Assert.True((await Holds(c).ExtendAsync(ended.AllocationId, Now.AddHours(6))).Succeeded);
        Assert.Equal(HoldState.EndsSoon, Assert.Single((await Holds(c).ListAsync()).Holds).State);

        c.Add(new SystemSetting { Key = FacilityPolicyKeys.HoldAutoRelease, Value = "true" });
        await c.SaveChangesAsync();
        Assert.Equal(0, (await Holds(c).ReleaseEndedAsync()).Released);
        _factory.Clock.UtcNow = Now.AddHours(7);
        Assert.Equal(1, (await Holds(c).ReleaseEndedAsync()).Released);
        Assert.Equal(UnitStatus.Available, (await c.BloodUnits.SingleAsync(u => u.Id == s.UnitId)).Status);
        Assert.Empty((await Holds(c).ListAsync()).Holds);
    }

    [Fact]
    public async Task Preparation_LeavesTheBoardOnlyWhenTheChangeIsRecorded()
    {
        using var own = Fresh();
        var s = await SeedAsync("PREP-1", componentClass: ComponentClass.Plasma);
        await using var c = _factory.Create();
        var service = Preparation(c);
        Assert.Contains("No active modification rule", (await service.RequestAsync(new(s.UnitId, ModificationType.Thaw, Now.AddHours(1), null))).Error);

        var thawed = new ProductType { ProductCode = "THAWED", Name = "Thawed plasma", ComponentClass = ComponentClass.Plasma };
        var code = new ExpirationModificationCode { Code = "PLUS24", OffsetAmount = 24, OffsetUnit = ExpirationOffsetUnit.Hours, IsActive = true };
        c.AddRange(thawed, code);
        await c.SaveChangesAsync();
        c.Add(new ModificationRule { ModificationCode = "THAW", ModificationType = ModificationType.Thaw, SourceProductTypeId = s.ProductTypeId, TargetProductTypeId = thawed.Id, ExpirationModificationCodeId = code.Id, IsActive = true });
        await c.SaveChangesAsync();

        var asked = await service.RequestAsync(new(s.UnitId, ModificationType.Thaw, Now.AddMinutes(20), "OR 3"));
        Assert.True(asked.Succeeded, asked.Error);
        Assert.False((await service.RequestAsync(new(s.UnitId, ModificationType.Thaw, Now.AddHours(1), null))).Succeeded);
        Assert.False((await service.StartAsync(asked.Value!.Id, 0)).Succeeded);
        Assert.True((await service.StartAsync(asked.Value.Id, 30)).Succeeded);
        var row = Assert.Single((await service.GetAsync()).Open);
        Assert.True(row.IsLate);
        Assert.Equal(Now.AddMinutes(30), row.ReadyUtc);
        _factory.Clock.UtcNow = Now.AddMinutes(40);
        Assert.Single((await service.GetAsync()).Open);

        var rule = Assert.Single(await Modify(c).GetEligibleModificationsAsync(s.UnitId));
        var done = await Modify(c).ApplySingleAsync(s.UnitId, new(rule.RuleId, null, "Thawed for OR 3"));
        Assert.True(done.Succeeded, done.Error);
        var board = await service.GetAsync();
        Assert.Empty(board.Open);
        Assert.Equal("U-PREP-1", Assert.Single(board.Done).UnitNumber);
        Assert.Equal(30, board.UsualMinutes[ModificationType.Thaw]);
    }

    [Fact]
    public async Task WardStatus_ShowsAUnitReadyOnlyWhenNothingHoldsItBack()
    {
        using var own = Fresh();
        var s = await SeedAsync("WARD-1");
        await using var c = _factory.Create();
        c.Add(new Encounter { PatientId = s.PatientId, VisitNumber = "V-WARD", CurrentLocation = "4 West", AdmitUtc = Now });
        await c.SaveChangesAsync();
        var service = new WardStatusService(Repo<Encounter>(c), Repo<Patient>(c), Repo<Specimen>(c), Repo<Order>(c), Repo<PatientBloodTypeHistory>(c), Repo<Issue>(c), Repo<BloodUnit>(c), Repo<ProductType>(c), Issuing(c), _factory.Clock);
        Assert.Empty((await service.GetAsync(null, null)).Patients);
        Assert.Equal("4 West", Assert.Single((await service.GetAsync(null, null)).Locations));
        Assert.Empty(Assert.Single((await service.GetAsync("4 west", null)).Patients).Units);

        await AllocateAsync(s);
        Assert.False(Assert.Single(Assert.Single((await service.GetAsync("4 West", null)).Patients).Units).IsReady);
        await RecordCompatibleCrossmatchAsync(s);
        var patient = Assert.Single((await service.GetAsync(null, s.Mrn)).Patients);
        Assert.Equal("ACC-WARD-1", patient.Specimen);
        Assert.True(Assert.Single(patient.Units).IsReady);
        Assert.True((await Issuing(c).IssueUnitAsync(IssueReq(s))).Succeeded);
        Assert.Equal("Issued, not back", Assert.Single(Assert.Single((await service.GetAsync("4 West", null)).Patients).Units).Status);
    }

    [Fact]
    public async Task OverrideReview_NeedsSomeoneElse_AndFollowUpOpensADeviation()
    {
        using var own = Fresh();
        var s = await SeedAsync("REVIEW-1");
        await AllocateAsync(s);
        await using var c = _factory.Create();
        Assert.True((await Issuing(c).IssueUnitAsync(IssueReq(s, IssueType.EmergencyRelease, "Bleeding", "dr-authorizer"))).Succeeded);
        var row = Assert.Single(await Reviews(c, "lead").ListAsync(false, Now.AddDays(-1), Now.AddDays(1)));
        Assert.Equal((OverrideAction.EmergencyRelease, "Issue of unit U-REVIEW-1"), (row.Action, row.What));

        Assert.False((await Reviews(c, "dr-authorizer").ReviewAsync(new([row.Id], OverrideReviewOutcome.Acceptable, null))).Succeeded);
        Assert.False((await Reviews(c, row.EnteredBy).ReviewAsync(new([row.Id], OverrideReviewOutcome.Acceptable, null))).Succeeded);
        Assert.False((await Reviews(c, "lead").ReviewAsync(new([row.Id], OverrideReviewOutcome.FollowUpRequired, " "))).Succeeded);
        Assert.Equal(1, await Reviews(c, "lead").CountWaitingAsync());
        Assert.True((await Reviews(c, "lead").ReviewAsync(new([row.Id], OverrideReviewOutcome.FollowUpRequired, "No physician signature"))).Succeeded);
        Assert.False((await Reviews(c, "lead").ReviewAsync(new([row.Id], OverrideReviewOutcome.Acceptable, null))).Succeeded);
        var reviewed = Assert.Single(await Reviews(c, "lead").ListAsync(true, Now.AddDays(-1), Now.AddDays(1)));
        Assert.Equal(reviewed.DeviationId, (await c.Deviations.SingleAsync()).Id);
        Assert.Equal(0, await Reviews(c, "lead").CountWaitingAsync());
    }
}
