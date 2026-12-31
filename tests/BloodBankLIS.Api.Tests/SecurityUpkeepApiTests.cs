using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BloodBankLIS.Api.Tests;

/// <summary>Go-live checklist, chart access, access review, screen lock, access keys, and restore tests, through the real API.</summary>
public sealed class SecurityUpkeepApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private static async Task<JsonNode> JsonAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {text}");
        return JsonNode.Parse(text)!;
    }

    private static async Task<string> ErrorAsync(HttpResponseMessage response)
    {
        Assert.False(response.IsSuccessStatusCode);
        return JsonNode.Parse(await response.Content.ReadAsStringAsync())!["error"]!.GetValue<string>();
    }

    private Task<int> AddUserAsync(string name, bool admin = false) => api.WithDbAsync(async db =>
    {
        var like = await db.Users.Include(u => u.UserRoles).FirstAsync(u => u.UserName == (admin ? "admin" : "viewer"));
        var user = new User { UserName = name, DisplayName = name, PasswordHash = like.PasswordHash };
        foreach (var role in like.UserRoles) user.UserRoles.Add(new UserRole { RoleId = role.RoleId });
        db.Users.Add(user);
        return await db.SaveChangesAsync();
    });

    [Fact]
    public async Task SetupChecklist_ChecksWhatItCanSee_AndRecordsTheRest()
    {
        var admin = await api.SignedInAsync("admin");
        async Task<JsonNode> StepAsync(string key) => (await JsonAsync(await admin.GetAsync("/api/admin/setup"))).AsArray().Single(s => s!["key"]!.GetValue<string>() == key)!;

        var demo = await StepAsync(SetupChecklist.DemoAccounts);
        Assert.False(demo["isDone"]!.GetValue<bool>());
        Assert.Contains("admin", demo["found"]!.GetValue<string>());
        Assert.True((await StepAsync(SetupChecklist.Compatibility))["isDone"]!.GetValue<bool>());
        Assert.Contains("checks this step itself", await ErrorAsync(await admin.PutAsJsonAsync($"/api/admin/setup/{SetupChecklist.DemoAccounts}", new { answer = SetupAnswer.Done })));
        Assert.Contains("why", await ErrorAsync(await admin.PutAsJsonAsync("/api/admin/setup/interfaces", new { answer = SetupAnswer.NotNeeded })));
        await JsonAsync(await admin.PutAsJsonAsync("/api/admin/setup/validation", new { answer = SetupAnswer.Done, note = "Binder 4" }));
        var signed = await StepAsync("validation");
        Assert.True(signed["isDone"]!.GetValue<bool>());
        Assert.Equal(("admin", "Binder 4"), (signed["answeredBy"]!.GetValue<string>(), signed["note"]!.GetValue<string>()));
        await JsonAsync(await admin.PostAsync("/api/admin/setup/validation/clear", null));
        Assert.False((await StepAsync("validation"))["isDone"]!.GetValue<bool>());
        Assert.Equal(HttpStatusCode.Forbidden, (await (await api.SignedInAsync("viewer")).GetAsync("/api/admin/setup")).StatusCode);
    }

    [Fact]
    public async Task ChartAccess_NotesEachOpening_OncePerStretch_AndNotScreenRefreshes()
    {
        var patient = await api.WithDbAsync(async db =>
        {
            var p = new Patient { MedicalRecordNumber = "CHART-1", LastName = "Chart", FirstName = "Test", DateOfBirth = new DateOnly(1970, 1, 1) };
            db.Patients.Add(p);
            await db.SaveChangesAsync();
            return p.Id;
        });
        var tech = await api.SignedInAsync("tech1");
        Task<int> CountAsync() => api.WithDbAsync(db => db.ChartAccesses.CountAsync(a => a.PatientId == patient));
        var refresh = new HttpRequestMessage(HttpMethod.Get, $"/api/patients/{patient}");
        refresh.Headers.Add(Auth.AuthSessionMiddleware.BackgroundHeader, "1");
        await tech.SendAsync(refresh);
        Assert.Equal(0, await CountAsync());
        await JsonAsync(await tech.GetAsync($"/api/patients/{patient}"));
        await JsonAsync(await tech.GetAsync($"/api/patients/{patient}"));
        Assert.Equal(1, await CountAsync());

        var admin = await api.SignedInAsync("admin");
        var today = FacilityTime.Day(DateTime.UtcNow);
        var rows = (await JsonAsync(await admin.PostAsJsonAsync("/api/chart-access/search", new { from = today, through = today, mrn = "CHART-1" })))["rows"]!.AsArray();
        Assert.Equal("tech1", rows.Single()!["userName"]!.GetValue<string>());
        Assert.Empty((await JsonAsync(await admin.PostAsJsonAsync("/api/chart-access/search", new { from = today, through = today, mrn = "NOT-THERE" })))["rows"]!.AsArray());
        var pdf = await (await admin.PostAsJsonAsync("/api/chart-access/pdf", new { from = today, through = today, mrn = "CHART-1" })).Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF"u8.ToArray(), pdf[..4]);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/chart-access/search", new { from = today.AddDays(-400), through = today })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await tech.PostAsJsonAsync("/api/chart-access/search", new { from = today, through = today })).StatusCode);
    }

    [Fact]
    public async Task AccessReview_NeedsEveryDecision_AndTurnsOffWhatWasMarked()
    {
        await AddUserAsync("review-admin", admin: true);
        await AddUserAsync("review-leaver");
        var admin = await api.SignedInAsync("admin");
        var second = await api.SignedInAsync("review-admin");
        var leaver = await api.SignedInAsync("review-leaver");
        var id = (await JsonAsync(await admin.PostAsync("/api/admin/access-reviews", null)))["id"]!.GetValue<long>();
        Assert.Contains("already open", await ErrorAsync(await admin.PostAsync("/api/admin/access-reviews", null)));
        var items = (await JsonAsync(await admin.GetAsync("/api/admin/access-reviews")))["reviews"]!.AsArray().Single(r => r!["id"]!.GetValue<long>() == id)!["items"]!.AsArray();
        long ItemId(string user) => items.Single(i => i!["userName"]!.GetValue<string>() == user)!["id"]!.GetValue<long>();

        Assert.Contains("own account", await ErrorAsync(await admin.PutAsJsonAsync($"/api/admin/access-reviews/items/{ItemId("admin")}", new { decision = AccountDecision.Keep })));
        Assert.Contains("why", await ErrorAsync(await admin.PutAsJsonAsync($"/api/admin/access-reviews/items/{ItemId("review-leaver")}", new { decision = AccountDecision.TurnOff })));
        foreach (var item in items.Where(i => i!["userName"]!.GetValue<string>() is not ("admin" or "review-leaver")))
            await JsonAsync(await admin.PutAsJsonAsync($"/api/admin/access-reviews/items/{item!["id"]}", new { decision = AccountDecision.Keep }));
        await JsonAsync(await admin.PutAsJsonAsync($"/api/admin/access-reviews/items/{ItemId("review-leaver")}", new { decision = AccountDecision.TurnOff, note = "Left in May" }));
        Assert.Contains("no decision", await ErrorAsync(await admin.PostAsJsonAsync($"/api/admin/access-reviews/{id}/finish", new { password = "demo" })));
        await JsonAsync(await second.PutAsJsonAsync($"/api/admin/access-reviews/items/{ItemId("admin")}", new { decision = AccountDecision.Keep }));
        await ErrorAsync(await second.PostAsJsonAsync($"/api/admin/access-reviews/{id}/finish", new { password = "wrong" }));
        Assert.True(await api.WithDbAsync(db => db.Users.AnyAsync(u => u.UserName == "review-leaver" && u.IsActive)));

        await JsonAsync(await second.PostAsJsonAsync($"/api/admin/access-reviews/{id}/finish", new { password = "demo" }));
        Assert.False(await api.WithDbAsync(db => db.Users.AnyAsync(u => u.UserName == "review-leaver" && u.IsActive)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await leaver.GetAsync("/api/me")).StatusCode);
        Assert.Contains("closed", await ErrorAsync(await admin.PutAsJsonAsync($"/api/admin/access-reviews/items/{ItemId("review-admin")}", new { decision = AccountDecision.Keep })));
    }

    [Fact]
    public async Task LockedScreen_RefusesEverything_UntilTheSamePersonUnlocks()
    {
        await AddUserAsync("lock-user");
        var client = await api.SignedInAsync("lock-user");
        await JsonAsync(await client.PostAsync("/api/auth/lock", null));
        Assert.Equal(HttpStatusCode.Locked, (await client.GetAsync("/api/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Locked, (await client.GetAsync("/api/patients")).StatusCode);
        await ErrorAsync(await client.PostAsJsonAsync("/api/auth/unlock", new { password = "wrong" }));
        Assert.Equal(1, await api.WithDbAsync(async db => (await db.Users.FirstAsync(u => u.UserName == "lock-user")).FailedSignInCount));
        Assert.Equal(HttpStatusCode.Locked, (await client.GetAsync("/api/me")).StatusCode);
        await JsonAsync(await client.PostAsJsonAsync("/api/auth/unlock", new { password = "demo" }));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/me")).StatusCode);
    }

    [Fact]
    public async Task Environment_IsReadableBeforeSignIn_AndSaysOnlyHowScreensBehave()
    {
        var found = (await JsonAsync(await api.CreateClient().GetAsync("/api/environment"))).AsObject();
        Assert.Equal(["demoAccounts", "lockMinutes", "training"], found.Select(p => p.Key).Order());
        Assert.False(found["training"]!.GetValue<bool>());
    }

    [Fact]
    public async Task AccessKey_OpensOnlyItsOwnDoor_AndIsReplacedWithAnOverlap()
    {
        var admin = await api.SignedInAsync("admin");
        var today = FacilityTime.Day(DateTime.UtcNow);
        Assert.Contains("must end", await ErrorAsync(await admin.PostAsJsonAsync("/api/admin/access-keys", new { name = "Monitor", scope = AccessKeyRule.Status })));
        Assert.Contains("one year", await ErrorAsync(await admin.PostAsJsonAsync("/api/admin/access-keys", new { name = "Monitor", scope = AccessKeyRule.Status, lastDay = today.AddDays(400) })));
        async Task<(long Id, string Key)> MakeAsync(string scope)
        {
            var made = await JsonAsync(await admin.PostAsJsonAsync("/api/admin/access-keys", new { name = scope, scope, lastDay = today.AddDays(200) }));
            return (made["id"]!.GetValue<long>(), made["key"]!.GetValue<string>());
        }

        HttpClient With(string key)
        {
            var client = api.CreateClient();
            client.DefaultRequestHeaders.Add("X-Access-Key", key);
            return client;
        }

        const string message = "MSH|^~\\&|LIS|LAB|BB|LAB|20260530120000||ADT^A04|KEY-1|P|2.5.1\rPID|1||KEY-MRN^^^LAB^MR||Key^Pat||19700101|F";
        Task<HttpResponseMessage> SendAsync(HttpClient client) => client.PostAsync("/api/hl7/inbound", new StringContent(message));
        var (statusId, status) = await MakeAsync(AccessKeyRule.Status);
        var (_, hl7) = await MakeAsync(AccessKeyRule.Hl7Inbound);
        Assert.Equal(HttpStatusCode.OK, (await With(status).GetAsync("/api/status")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await With(hl7).GetAsync("/api/status")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await With(status).GetAsync("/api/patients")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(With(status))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(api.CreateClient())).StatusCode);
        Assert.NotEqual(HttpStatusCode.Unauthorized, (await SendAsync(With(hl7))).StatusCode);
        Assert.Contains(await api.WithDbAsync(db => db.Hl7Messages.Select(m => m.CreatedBy).ToListAsync()), by => by == $"key:{AccessKeyRule.Hl7Inbound}");

        var replaced = await JsonAsync(await admin.PostAsJsonAsync($"/api/admin/access-keys/{statusId}/replace", new { lastDay = today.AddDays(300), keepDays = 7 }));
        Assert.Equal(HttpStatusCode.OK, (await With(status).GetAsync("/api/status")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await With(replaced["key"]!.GetValue<string>()).GetAsync("/api/status")).StatusCode);
        Assert.Equal(today.AddDays(7), await api.WithDbAsync(async db => (await db.AccessKeys.FirstAsync(k => k.Id == statusId)).LastDay));
        Assert.Contains("already replaced", await ErrorAsync(await admin.PostAsJsonAsync($"/api/admin/access-keys/{statusId}/replace", new { lastDay = today.AddDays(300), keepDays = 7 })));
        var again = await JsonAsync(await admin.PostAsJsonAsync($"/api/admin/access-keys/{replaced["id"]}/replace", new { lastDay = today.AddDays(300), keepDays = 0 }));
        Assert.Equal(HttpStatusCode.Unauthorized, (await With(replaced["key"]!.GetValue<string>()).GetAsync("/api/status")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await With(again["key"]!.GetValue<string>()).GetAsync("/api/status")).StatusCode);
    }

    [Fact]
    public void Startup_NeedsADatabaseOfTheSameVersion()
    {
        Assert.Null(Hosting.DatabaseVersionGuard.Problem(["A", "B"], ["A", "B"]));
        Assert.Contains("needs 1 update", Hosting.DatabaseVersionGuard.Problem(["A"], ["A", "B"]));
        Assert.Contains("newer version", Hosting.DatabaseVersionGuard.Problem(["A", "B"], ["A"]));
    }

    [Fact]
    public async Task Hl7TestBench_SaysWhatWouldHappen_AndLeavesNothingBehind()
    {
        var admin = await api.SignedInAsync("admin");
        Task<(int, int, int, long)> CountAsync() => api.WithDbAsync(async db => (await db.Patients.CountAsync(), await db.Hl7Messages.CountAsync(), await db.InterfaceErrorQueue.CountAsync(), await db.AuditEvents.MaxAsync(a => a.Id)));
        async Task<JsonNode> TryAsync(string message) => await JsonAsync(await admin.PostAsJsonAsync("/api/hl7/test", new { message }));
        var before = await CountAsync();

        const string adt = "MSH|^~\\&|HIS|HOSP|BBLIS|LAB|20260530120000||ADT^A04|BENCH-1|T|2.5.1\nPID|1||BENCH-MRN^^^HOSP^MR||Bench^Test||19700101|F\nPV1|1|I|4W";
        var good = await TryAsync(adt);
        Assert.True(good["accepted"]!.GetValue<bool>());
        var patient = good["changes"]!.AsArray().First(c => c!["record"]!.GetValue<string>() == "Patient")!;
        Assert.Equal("Add", patient["action"]!.GetValue<string>());
        Assert.Contains(patient["differences"]!.AsArray(), d => d!["after"]?.GetValue<string>() == "BENCH-MRN");
        Assert.Contains(good["fields"]!.AsArray(), f => f!["path"]!.GetValue<string>() == "PID-3-1" && f["sent"]!.GetValue<string>() == "BENCH-MRN");

        var bad = await TryAsync(adt.Replace("BENCH-MRN^^^HOSP^MR", "", StringComparison.Ordinal));
        Assert.False(bad["accepted"]!.GetValue<bool>());
        Assert.Contains("PID-3", bad["problem"]!.GetValue<string>());
        Assert.Empty(bad["changes"]!.AsArray());
        Assert.False((await TryAsync("not a message"))["accepted"]!.GetValue<bool>());
        Assert.Equal(before, await CountAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await (await api.SignedInAsync("viewer")).PostAsJsonAsync("/api/hl7/test", new { message = adt })).StatusCode);
    }

    [Fact]
    public async Task RestoreTest_ReadsTheBackupBack_AndFailsLoudlyWhenItIsDamaged()
    {
        var admin = await api.SignedInAsync("admin");
        Assert.Contains("no good backup", await ErrorAsync(await admin.PostAsync("/api/admin/backups/restore-tests", null)));
        await JsonAsync(await admin.PostAsync("/api/admin/backups", null));
        var passed = await JsonAsync(await admin.PostAsync("/api/admin/backups/restore-tests", null));
        Assert.True(passed["passed"]!.GetValue<bool>(), passed["detail"]!.GetValue<string>());
        Assert.Contains("audit rows", passed["detail"]!.GetValue<string>());
        using (var scope = api.Services.CreateScope()) Assert.False(await scope.ServiceProvider.GetRequiredService<RestoreTestService>().IsDueAsync());

        var path = await api.WithDbAsync(async db => (await db.DatabaseBackups.OrderByDescending(b => b.Id).FirstAsync()).FilePath);
        await using (var file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite))
        {
            file.Position = 5000;
            file.WriteByte((byte)(file.ReadByte() ^ 0xFF));
        }

        var failed = await JsonAsync(await admin.PostAsync("/api/admin/backups/restore-tests", null));
        Assert.False(failed["passed"]!.GetValue<bool>());
        Assert.Contains("damaged", failed["detail"]!.GetValue<string>());
        using var scan = api.Services.CreateScope();
        await scan.ServiceProvider.GetRequiredService<AlertScanner>().ScanAsync();
        Assert.True(await api.WithDbAsync(db => db.Alerts.AnyAsync(a => a.Source == AlertRule.RestoreTestFailed && a.ResolvedUtc == null)));
    }
}

/// <summary>Counts beside the menu links.</summary>
public sealed class MenuCountApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task MenuCounts_CountOnlyMyTasks_AndUnreadAnnouncements()
    {
        await api.WithDbAsync(async db =>
        {
            db.Set<StaffTask>().AddRange(
                new StaffTask { Title = "Mine", AssignedTo = "viewer", DueOn = new DateOnly(2027, 1, 1) },
                new StaffTask { Title = "Done", AssignedTo = "viewer", DueOn = new DateOnly(2027, 1, 1), DoneUtc = DateTime.UtcNow },
                new StaffTask { Title = "Someone else's", AssignedTo = "tech1", DueOn = new DateOnly(2027, 1, 1) });
            db.Set<Announcement>().Add(new Announcement { Title = "New lot", Text = "Use it.", PostedUtc = DateTime.UtcNow });
            return await db.SaveChangesAsync();
        });
        var counts = JsonNode.Parse(await (await api.SignedInAsync("viewer")).GetStringAsync("/api/workspace/menu-counts"))!;
        Assert.Equal(1, counts["tasks"]!.GetValue<int>());
        Assert.Equal(1, counts["announcements"]!.GetValue<int>());
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.CreateClient().GetAsync("/api/workspace/menu-counts")).StatusCode);
    }

    [Fact]
    public async Task Draft_IsSeenOnlyByItsAuthor_AndIsDeletedWhenDroppedOrADayOld()
    {
        var mine = await api.SignedInAsync("tech1");
        var body = new { address = "/deviations", title = "New deviation", fields = "{\"note\":1}" };
        Assert.True((await mine.PutAsJsonAsync("/api/workspace/drafts", body)).IsSuccessStatusCode);
        Assert.True((await mine.PutAsJsonAsync("/api/workspace/drafts", body with { fields = "{\"note\":2}" })).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await mine.PutAsJsonAsync("/api/workspace/drafts", body with { address = "/batch-results" })).StatusCode);
        var kept = Assert.Single(JsonNode.Parse(await mine.GetStringAsync("/api/workspace/drafts"))!.AsArray());
        Assert.Contains("2", kept!["fields"]!.GetValue<string>());
        Assert.Empty(JsonNode.Parse(await (await api.SignedInAsync("viewer")).GetStringAsync("/api/workspace/drafts"))!.AsArray());

        await mine.PostAsJsonAsync("/api/workspace/drafts/drop", new { address = "/deviations" });
        Assert.Equal(0, await api.WithDbAsync(db => db.EntryDrafts.CountAsync()));

        await mine.PutAsJsonAsync("/api/workspace/drafts", body);
        var gone = await api.WithDbAsync(async db =>
        {
            await db.EntryDrafts.ExecuteUpdateAsync(s => s.SetProperty(d => d.TypedUtc, DateTime.UtcNow.AddHours(-25)));
            return await new EntryDraftStore(db).DeleteOlderAsync(DateTime.UtcNow - EntryDraftRule.Life);
        });
        Assert.Equal(1, gone);
        Assert.Equal(0, await api.WithDbAsync(db => db.AuditEvents.CountAsync(a => a.EntityType == "EntryDraft")));
    }

    [Fact]
    public async Task Task_EndedByMistake_IsReopenedOnlyByThatPerson_AndOnlyForAWhile()
    {
        var id = await api.WithDbAsync(async db =>
        {
            var t = new StaffTask { Title = "Count racks", AssignedTo = "tech1", DueOn = new DateOnly(2027, 1, 1) };
            db.Add(t);
            await db.SaveChangesAsync();
            return t.Id;
        });
        var tech = await api.SignedInAsync("tech1");
        Assert.True((await tech.PostAsJsonAsync($"/api/tasks/{id}/end", new { cancel = false })).IsSuccessStatusCode);
        Assert.False((await (await api.SignedInAsync("admin")).PostAsync($"/api/tasks/{id}/reopen", null)).IsSuccessStatusCode);
        Assert.True((await tech.PostAsync($"/api/tasks/{id}/reopen", null)).IsSuccessStatusCode);
        Assert.Null(await api.WithDbAsync(db => db.Set<StaffTask>().Where(t => t.Id == id).Select(t => t.DoneUtc).SingleAsync()));
        await tech.PostAsJsonAsync($"/api/tasks/{id}/end", new { cancel = false });
        await api.WithDbAsync(db => db.Set<StaffTask>().Where(t => t.Id == id).ExecuteUpdateAsync(s => s.SetProperty(t => t.DoneUtc, DateTime.UtcNow.AddMinutes(-11))));
        Assert.False((await tech.PostAsync($"/api/tasks/{id}/reopen", null)).IsSuccessStatusCode);
    }

    [Fact]
    public async Task Glance_ShowsTypeAndAlerts_AndCountsAsChartAccess()
    {
        var id = await api.WithDbAsync(db => db.Patients.OrderBy(p => p.Id).Select(p => p.Id).FirstAsync());
        var before = await api.WithDbAsync(db => db.Set<ChartAccess>().CountAsync(a => a.PatientId == id && a.UserName == "tech1"));
        var tech = await api.SignedInAsync("tech1");
        var listed = JsonNode.Parse(await (await tech.PostAsJsonAsync("/api/patients/search", new { take = 200 })).Content.ReadAsStringAsync())!["items"]!.AsArray().Single(p => p!["id"]!.GetValue<long>() == id)!;
        var glance = JsonNode.Parse(await tech.GetStringAsync($"/api/patients/{id}/glance"))!;
        Assert.Equal(listed.ToJsonString(), glance.ToJsonString());
        Assert.InRange(await api.WithDbAsync(db => db.Set<ChartAccess>().CountAsync(a => a.PatientId == id && a.UserName == "tech1")), Math.Max(1, before), before + 1);
        Assert.Equal(HttpStatusCode.NotFound, (await tech.GetAsync("/api/patients/999999/glance")).StatusCode);
    }

    /// <summary>The stock grid counts available, unexpired units once each, and tells free from reserved.</summary>
    [Fact]
    public async Task StockGrid_CountsReadyUnits_AndSeparatesReserved()
    {
        var now = DateTime.UtcNow;
        var ready = await api.WithDbAsync(db => db.BloodUnits.Where(u => u.Status == UnitStatus.Available && u.ExpiresUtc > now).Select(u => new { u.Id, u.ProductTypeId, u.Abo, u.RhD }).ToListAsync());
        var held = await api.WithDbAsync(db => db.Allocations.Where(a => a.Status == AllocationStatus.Reserved).Select(a => a.BloodProductId).ToListAsync());
        var tech = await api.SignedInAsync("tech1");
        var rows = JsonNode.Parse(await tech.GetStringAsync("/api/inventory/stock-grid"))!["rows"]!.AsArray();
        var cells = rows.SelectMany(r => r!["cells"]!.AsArray()).ToList();
        Assert.NotEmpty(ready);
        Assert.Equal(ready.Count(u => !held.Contains(u.Id)), cells.Sum(c => c!["free"]!.GetValue<int>()));
        Assert.Equal(ready.Count(u => held.Contains(u.Id)), cells.Sum(c => c!["reserved"]!.GetValue<int>()));
        Assert.Equal(ready.Select(u => u.ProductTypeId).Distinct().Count(), rows.Count);
        Assert.Equal(ready.Select(u => (u.ProductTypeId, u.Abo, u.RhD)).Distinct().Count(), cells.Count);
    }
}
