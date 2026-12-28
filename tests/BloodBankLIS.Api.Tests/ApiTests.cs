using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BloodBankLIS.Api.Auth;
using BloodBankLIS.Api.Hosting;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Api.Tests;

public class ApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Health_AnswersWithoutSignIn_AndSaysNothingElse()
    {
        using var client = api.CreateClient();
        Assert.Equal("Healthy", await client.GetStringAsync("/health/live"));
        var ready = await client.GetAsync("/health/ready");
        Assert.Equal("Healthy", await ready.Content.ReadAsStringAsync());
        Assert.NotEmpty(ready.Headers.GetValues(RequestLogMiddleware.RequestIdHeader).Single());
    }

    [Theory]
    [InlineData("/api/patients")]
    [InlineData("/api/hl7/messages")]
    [InlineData("/api/inventory/units/page")]
    [InlineData("/api/admin/sessions")]
    [InlineData("/api/account/sessions")]
    public async Task Requests_WithoutASession_AreRefused(string path)
    {
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Add(AuthSessionMiddleware.UserHeader, "admin");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Wall_NeedsItsKey_AndNamesNoPatient()
    {
        using var admin = await api.SignedInAsync("admin");
        using var screen = api.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await screen.GetAsync("/api/wall")).StatusCode);
        // A person's session is not a key.
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync("/api/wall")).StatusCode);

        var made = await JsonAsync(await admin.PostAsJsonAsync("/api/admin/access-keys", new { name = "Lab screen", scope = "wall" }));
        screen.DefaultRequestHeaders.Add("X-Access-Key", made.GetProperty("key").GetString());
        var answer = await screen.GetAsync("/api/wall");
        var text = await answer.Content.ReadAsStringAsync();
        Assert.True(answer.IsSuccessStatusCode, text);
        foreach (var (last, mrn) in await api.WithDbAsync(async db => (await db.Patients.Select(x => new { x.LastName, x.MedicalRecordNumber }).ToListAsync()).Select(x => (x.LastName, x.MedicalRecordNumber)).ToList()))
        {
            Assert.DoesNotContain(mrn, text);
            // An unidentified patient is registered as "Trauma"; the wall may name a trauma bay.
            Assert.DoesNotContain(last == "Trauma" ? "\"Trauma," : $"\"{last}", text);
        }

        // The key opens the wall and nothing else.
        Assert.Equal(HttpStatusCode.Unauthorized, (await screen.GetAsync("/api/patients")).StatusCode);
        (await admin.PostAsJsonAsync($"/api/admin/access-keys/{made.GetProperty("id").GetInt64()}/revoke", new { reason = "Done" })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await screen.GetAsync("/api/wall")).StatusCode);
    }

    [Fact]
    public async Task Files_AreSentAsTheyAre_AndTableExportsNeedPermission()
    {
        using var admin = await api.SignedInAsync("admin");
        var patient = await api.WithDbAsync(db => db.Patients.Select(p => p.Id).FirstAsync());
        var bytes = "%PDF-1.7 sent"u8.ToArray();
        var added = await JsonAsync(await admin.PostAsync($"/api/files?kind=0&recordId={patient}&fileName=a%20b.pdf", new ByteArrayContent(bytes)));
        Assert.Equal(bytes, await admin.GetByteArrayAsync($"/api/files/{added.GetProperty("id").GetInt64()}/content"));

        using var viewer = await api.SignedInAsync("viewer");
        Assert.Equal(HttpStatusCode.BadRequest, (await viewer.PostAsync($"/api/files?kind=0&recordId={patient}&fileName=c.pdf", new ByteArrayContent(bytes))).StatusCode);
        (await admin.PostAsJsonAsync("/api/table-exports", new { page = "/patients", columns = "MRN", rows = 3 })).EnsureSuccessStatusCode();
        Assert.True(await api.WithDbAsync(db => db.AuditEvents.AnyAsync(e => e.EntityType == "Table" && e.EventType == AuditEventType.Export)));
    }

    [Fact]
    public async Task AdminSessions_NeedPermission()
    {
        using var viewer = await api.SignedInAsync("viewer");
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/api/admin/sessions")).StatusCode);
        Assert.Contains((await JsonAsync(await viewer.GetAsync("/api/account/sessions"))).EnumerateArray(), s => s.GetProperty("current").GetBoolean());
    }

    [Fact]
    public async Task BackgroundRefresh_DoesNotKeepASessionAwake()
    {
        using var client = await api.SignedInAsync("supervisor");
        var id = (await JsonAsync(await client.GetAsync("/api/account/sessions"))).EnumerateArray().Single(s => s.GetProperty("current").GetBoolean()).GetProperty("id").GetInt64();
        var idle = DateTime.UtcNow.AddMinutes(-10);
        await api.WithDbAsync(db => db.AuthSessions.Where(s => s.Id == id).ExecuteUpdateAsync(u => u.SetProperty(s => s.LastActivityUtc, idle)));
        Task<DateTime> LastUsed() => api.WithDbAsync(db => db.AuthSessions.AsNoTracking().Where(s => s.Id == id).Select(s => s.LastActivityUtc).SingleAsync());

        var background = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        background.Headers.Add(AuthSessionMiddleware.BackgroundHeader, "1");
        (await client.SendAsync(background)).EnsureSuccessStatusCode();
        Assert.Equal(idle, await LastUsed(), TimeSpan.FromSeconds(1));

        (await client.GetAsync("/api/me")).EnsureSuccessStatusCode();
        Assert.True(await LastUsed() > idle.AddMinutes(5));
    }

    [Fact]
    public async Task IssueBatch_RefusesOverridesSeveralPatientsAndRepeats_AndReportsEachUnit()
    {
        using var client = await api.SignedInAsync("supervisor");
        async Task<HttpStatusCode> Post(params object[] units) => (await client.PostAsJsonAsync("/api/issues/batch", units)).StatusCode;

        Assert.Equal(HttpStatusCode.BadRequest, await Post());
        Assert.Equal(HttpStatusCode.BadRequest, await Post(new { bloodUnitId = 1, patientId = 1 }, new { bloodUnitId = 2, patientId = 2 }));
        Assert.Equal(HttpStatusCode.BadRequest, await Post(new { bloodUnitId = 1, patientId = 1 }, new { bloodUnitId = 1, patientId = 1 }));
        Assert.Equal(HttpStatusCode.BadRequest, await Post(new { bloodUnitId = 1, patientId = 1, issueType = (int)IssueType.EmergencyRelease }));
        Assert.Equal(HttpStatusCode.BadRequest, await Post(new { bloodUnitId = "not a number", patientId = 1 }));

        // Neither unit is reserved with valid identifiers, so each is refused on its own and none is issued.
        var before = await api.WithDbAsync(db => db.Issues.CountAsync());
        var answer = await client.PostAsJsonAsync("/api/issues/batch", new[] { new { bloodUnitId = 1, patientId = 1 }, new { bloodUnitId = 2, patientId = 1 } });
        Assert.True(answer.IsSuccessStatusCode, await answer.Content.ReadAsStringAsync());
        Assert.Equal(before, await api.WithDbAsync(db => db.Issues.CountAsync()));
    }

    [Fact]
    public async Task Hl7Log_PagesFilters_AndMarksAnAppliedControlIdFromAnotherPage()
    {
        await api.WithDbAsync(async db =>
        {
            var start = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            db.AddRange(Enumerable.Range(0, 60).Select(i => new Hl7MessageLog
            {
                Direction = Hl7Direction.Inbound, MessageType = "ADT", MessageControlId = i is 0 or 59 ? "PAGE-SAME" : $"PAGE-{i}",
                RawMessage = $"MSH|^~\\&|X|Y|A|B|2030||ADT^A08|PAGETEST-{i}|P|2.5\rPID|1||PAGEMRN{i}", ReceivedUtc = start.AddMinutes(i),
                Status = i == 0 ? Hl7MessageStatus.Processed : Hl7MessageStatus.Errored
            }));
            return await db.SaveChangesAsync();
        });
        using var client = await api.SignedInAsync("admin");

        var first = await JsonAsync(await client.GetAsync("/api/hl7/messages?search=PAGETEST&skip=0&take=50"));
        Assert.Equal(60, first.GetProperty("total").GetInt32());
        Assert.Equal(50, first.GetProperty("items").GetArrayLength());
        var newest = first.GetProperty("items")[0];
        Assert.Equal("PAGE-SAME", newest.GetProperty("messageControlId").GetString());
        Assert.True(newest.GetProperty("controlAlreadyApplied").GetBoolean());

        Assert.Equal(10, (await JsonAsync(await client.GetAsync("/api/hl7/messages?search=PAGETEST&skip=50&take=50"))).GetProperty("items").GetArrayLength());
        Assert.Equal(1, (await JsonAsync(await client.GetAsync("/api/hl7/messages?search=PAGETEST&status=Processed"))).GetProperty("total").GetInt32());
        Assert.Equal(1, (await JsonAsync(await client.GetAsync("/api/hl7/messages?search=PAGEMRN42"))).GetProperty("total").GetInt32());
        Assert.Equal(0, (await JsonAsync(await client.GetAsync("/api/hl7/messages?search=PAGETEST&direction=Outbound"))).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task UnitPages_CoverTheSameUnitsAsTheFullSearch()
    {
        using var client = await api.SignedInAsync("tech1");
        var all = (await JsonAsync(await client.GetAsync("/api/inventory/units"))).EnumerateArray().Select(u => u.GetProperty("id").GetInt64()).ToHashSet();
        var paged = new List<long>();
        for (var skip = 0; skip < all.Count + 7; skip += 7)
        {
            var page = await JsonAsync(await client.GetAsync($"/api/inventory/units/page?skip={skip}&take=7"));
            Assert.Equal(all.Count, page.GetProperty("total").GetInt32());
            paged.AddRange(page.GetProperty("items").EnumerateArray().Select(u => u.GetProperty("id").GetInt64()));
        }

        Assert.Equal(all.Count, paged.Count);
        Assert.True(all.SetEquals(paged));
    }

    [Fact]
    public async Task PrintJobsAndInstrumentMessages_AnswerInPages()
    {
        using var client = await api.SignedInAsync("admin");
        foreach (var path in new[] { "/api/print/jobs?take=1", "/api/instruments/messages?take=1" })
        {
            var page = await JsonAsync(await client.GetAsync(path));
            Assert.True(page.GetProperty("items").GetArrayLength() <= 1);
            Assert.Equal(1, page.GetProperty("take").GetInt32());
        }
    }
}
