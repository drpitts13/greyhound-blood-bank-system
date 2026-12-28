using BloodBankLIS.Application.Patients;
using BloodBankLIS.Application.Workspace;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BloodBankLIS.Integration.Tests;

public sealed class TeamworkWorkflowTests : IDisposable
{
    private static readonly byte[] Pdf = "%PDF-1.7 made for a test"u8.ToArray();

    private readonly SqliteContextFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private DateOnly Today => FacilityTime.Day(_factory.Clock.UtcNow);

    private static EfRepository<T> Repo<T>(BloodBankDbContext c) where T : Domain.Common.BaseEntity => new(c);

    private RecordLinks Links(BloodBankDbContext c, params string[] permissions) => new(
        Repo<Patient>(c), Repo<BloodUnit>(c), Repo<Order>(c), Repo<ReferenceSendOut>(c), Repo<Deviation>(c), Repo<EquipmentItem>(c), new FixedPermissionEvaluator(1, permissions), _factory.CurrentUser);

    private RecordNoteService Notes(BloodBankDbContext c, params string[] p) => new(Repo<RecordNote>(c), Links(c, p), c, _factory.Clock, _factory.CurrentUser);

    private RecordFileService Files(BloodBankDbContext c, params string[] p) =>
        new(Repo<RecordFile>(c), Repo<RecordFileContent>(c), Links(c, p), new AuditWriter(c, _factory.Clock, _factory.CurrentUser), c, _factory.Clock, _factory.CurrentUser);

    private static async Task<Patient> PatientAsync(BloodBankDbContext c, string mrn)
    {
        var p = new Patient { MedicalRecordNumber = mrn, FirstName = "Test", LastName = "Person", DateOfBirth = new DateOnly(1970, 1, 1) };
        c.Add(p);
        await c.SaveChangesAsync();
        return p;
    }

    [Fact]
    public async Task Notes_StayUntilTheyEnd_AndNeedARecordAndPermission()
    {
        await using var c = _factory.Create();
        var patient = await PatientAsync(c, "NOTE-1");
        var service = Notes(c, PermissionCodes.PatientWrite);

        var added = await service.AddAsync(new(RecordKind.Patient, patient.Id, " Call the ward first ", Today));
        Assert.True(added.Succeeded, added.Error);
        Assert.Equal("Call the ward first", Assert.Single((await service.ListAsync(RecordKind.Patient, patient.Id)).Value!).Text);
        Assert.Single((await service.ListManyAsync(RecordKind.Patient, [patient.Id, 999])).Value!);
        Assert.False((await service.AddAsync(new(RecordKind.Patient, 999_999, "x", null))).Succeeded);
        Assert.False((await service.AddAsync(new(RecordKind.Patient, patient.Id, "x", Today.AddDays(-1)))).Succeeded);
        Assert.False((await Notes(c, "none").AddAsync(new(RecordKind.Patient, patient.Id, "x", null))).Succeeded);

        Assert.True((await service.EndAsync(added.Value!.Id)).Succeeded);
        Assert.Empty((await service.ListAsync(RecordKind.Patient, patient.Id)).Value!);
        Assert.Equal("tech-test", (await c.RecordNotes.AsNoTracking().SingleAsync()).EndedBy);
    }

    [Fact]
    public async Task DeviationNotesAndFiles_AreReadOnlyByThoseWhoManageDeviations()
    {
        await using var c = _factory.Create();
        var deviation = new Deviation { Title = "t", Description = "d" };
        c.Add(deviation);
        await c.SaveChangesAsync();
        var file = await Files(c, PermissionCodes.DeviationManage).AddAsync(RecordKind.Deviation, deviation.Id, "a.pdf", null, Pdf);
        Assert.True(file.Succeeded, file.Error);

        Assert.False((await Notes(c, PermissionCodes.PatientWrite).ListAsync(RecordKind.Deviation, deviation.Id)).Succeeded);
        Assert.False((await Files(c, PermissionCodes.PatientWrite).ListAsync(RecordKind.Deviation, deviation.Id)).Succeeded);
        Assert.False((await Files(c, PermissionCodes.PatientWrite).OpenAsync(file.Value!.Id)).Succeeded);
        Assert.True((await Files(c, PermissionCodes.DeviationManage).OpenAsync(file.Value.Id)).Succeeded);
    }

    [Fact]
    public async Task Files_KeepTheirBytes_RecordEachOpening_AndRemovalNeedsAReason()
    {
        await using var c = _factory.Create();
        var patient = await PatientAsync(c, "FILE-1");
        var service = Files(c, PermissionCodes.PatientWrite);
        var added = await service.AddAsync(RecordKind.Patient, patient.Id, "report.pdf", "Outside report", Pdf);
        Assert.True(added.Succeeded, added.Error);
        Assert.False((await service.AddAsync(RecordKind.Patient, patient.Id, "again.pdf", null, Pdf)).Succeeded);

        var opened = await service.OpenAsync(added.Value!.Id);
        Assert.Equal(Pdf, opened.Value.Content);
        Assert.True(await c.AuditEvents.AnyAsync(e => e.EntityType == nameof(RecordFile) && e.EventType == AuditEventType.Export && e.EntityId == added.Value.Id));

        Assert.False((await service.RemoveAsync(added.Value.Id, " ")).Succeeded);
        Assert.True((await service.RemoveAsync(added.Value.Id, "Wrong patient")).Succeeded);
        Assert.Empty((await service.ListAsync(RecordKind.Patient, patient.Id)).Value!);
        Assert.False((await service.OpenAsync(added.Value.Id)).Succeeded);
        Assert.Equal(1, await c.RecordFileContents.CountAsync());
    }

    [Fact]
    public async Task File_WhoseBytesChangedInTheDatabase_IsNotOpened()
    {
        await using var c = _factory.Create();
        var patient = await PatientAsync(c, "FILE-2");
        var service = Files(c, PermissionCodes.PatientWrite);
        var added = await service.AddAsync(RecordKind.Patient, patient.Id, "report.pdf", null, Pdf);
        await c.RecordFileContents.ExecuteUpdateAsync(u => u.SetProperty(f => f.Content, "%PDF-other"u8.ToArray()));
        c.ChangeTracker.Clear();
        Assert.False((await service.OpenAsync(added.Value!.Id)).Succeeded);
    }

    [Fact]
    public async Task Merge_MovesThePatientsNotesAndFiles_ButNotAUnitsWithTheSameNumber()
    {
        await using var c = _factory.Create();
        var from = await PatientAsync(c, "MV-1");
        var to = await PatientAsync(c, "MV-2");
        RecordNote Note(RecordKind kind, long id) => new() { Kind = kind, RecordId = id, Text = "n", WrittenBy = "t", WrittenUtc = _factory.Clock.UtcNow };
        var own = Note(RecordKind.Patient, from.Id);
        var unit = Note(RecordKind.Unit, from.Id);
        var file = new RecordFile { Kind = RecordKind.Patient, RecordId = from.Id, FileName = "a.pdf", ContentType = "application/pdf", Sha256 = "x", AddedUtc = _factory.Clock.UtcNow };
        c.AddRange(own, unit, file);
        await c.SaveChangesAsync();
        var tables = new PatientLinkedTables(Repo<AntibodyTiter>(c), Repo<ReferenceSendOut>(c), Repo<CriticalResultNotice>(c), Repo<SurgicalCase>(c),
            Repo<MassiveTransfusionEvent>(c), Repo<BloodPickupRequest>(c), Repo<TransfusionVital>(c), Repo<DerivativeDispense>(c), Repo<RecordNote>(c), Repo<RecordFile>(c));

        Assert.Equal(2, (await tables.MoveAllAsync(from.Id, to.Id, default)).Count);
        await c.SaveChangesAsync();
        Assert.Equal((to.Id, from.Id, to.Id), (own.RecordId, unit.RecordId, file.RecordId));
        Assert.True(tables.Handles(nameof(RecordNote)) && tables.Handles(nameof(RecordFile)));
    }

    [Fact]
    public async Task Announcement_ListsWhoHasNotReadIt_AndMarksEachPersonOnce()
    {
        await using var c = _factory.Create();
        c.AddRange(new User { UserName = "tech-test", DisplayName = "Tech", IsActive = true }, new User { UserName = "other", DisplayName = "Other", IsActive = true }, new User { UserName = "gone", DisplayName = "Gone", IsActive = false });
        await c.SaveChangesAsync();
        var service = new AnnouncementService(Repo<Announcement>(c), Repo<AnnouncementReceipt>(c), Repo<User>(c), c, _factory.Clock, _factory.CurrentUser);
        var posted = await service.PostAsync(new("New centrifuge", "Read the procedure.", true, Today));
        Assert.True((await service.MarkReadAsync(posted.Value!.Id)).Succeeded);
        Assert.True((await service.MarkReadAsync(posted.Value.Id)).Succeeded);

        var row = (await service.ListAsync(showingOnly: true, withReaders: true)).Single(a => a.Id == posted.Value.Id);
        Assert.Equal(1, row.ReadCount);
        Assert.Contains("Other", row.NotRead!);
        Assert.DoesNotContain("Tech", row.NotRead!);
        Assert.DoesNotContain("Gone", row.NotRead!);
        await service.WithdrawAsync(posted.Value.Id);
        Assert.Empty(await service.ListAsync(showingOnly: true, withReaders: false));
    }

    [Fact]
    public async Task StaffTask_IsLateAfterItsDay_AndCancellingNeedsAReason()
    {
        await using var c = _factory.Create();
        c.Add(new User { UserName = "other", DisplayName = "Other", IsActive = true });
        await c.SaveChangesAsync();
        var service = new StaffTaskService(Repo<StaffTask>(c), Repo<User>(c), c, _factory.Clock, _factory.CurrentUser);
        Assert.False((await service.SaveAsync(null, new("Call", null, "nobody", Today, null))).Succeeded);
        Assert.False((await service.SaveAsync(null, new("Call", null, "other", Today, "https://elsewhere.example"))).Succeeded);
        var late = await service.SaveAsync(null, new("Call", null, "other", Today.AddDays(-1), "/patients"));
        await service.SaveAsync(null, new("Later", null, "other", Today, null));
        Assert.Equal(["Call"], (await service.ListAsync(mine: true, closed: false)).Where(t => t.IsLate).Select(t => t.Title));

        Assert.False((await service.EndAsync(late.Value!.Id, new(true, null))).Succeeded);
        Assert.True((await service.EndAsync(late.Value.Id, new(false, null))).Succeeded);
        Assert.False((await service.EndAsync(late.Value.Id, new(false, null))).Succeeded);
        Assert.Single(await service.ListAsync(mine: false, closed: true));
    }

    [Fact]
    public async Task AccessKey_IsStoredOnlyAsAHash_AndStopsWhenRevoked()
    {
        await using var c = _factory.Create();
        var service = new AccessKeyService(Repo<AccessKey>(c), c, _factory.Clock, _factory.CurrentUser);
        var made = (await service.CreateAsync(new("Wall", AccessKeyRule.Wall, null))).Value!;
        Assert.DoesNotContain(made.Key, (await c.AccessKeys.AsNoTracking().SingleAsync()).KeyHash);
        Assert.False(await c.AuditEvents.AnyAsync(e => e.NewValueJson != null && e.NewValueJson.Contains(made.Key)));
        Assert.True(await service.AllowsAsync(made.Key, AccessKeyRule.Wall));
        Assert.False(await service.AllowsAsync(made.Key, "something-else"));
        Assert.False(await service.AllowsAsync(made.Key + "x", AccessKeyRule.Wall));
        Assert.True((await service.RevokeAsync(made.Id, "Screen retired")).Succeeded);
        Assert.False(await service.AllowsAsync(made.Key, AccessKeyRule.Wall));
    }
}
