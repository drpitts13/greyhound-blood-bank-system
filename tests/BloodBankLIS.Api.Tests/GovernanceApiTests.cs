using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BloodBankLIS.Api.Tests;

/// <summary>Second-person approval and moving settings, through the real API.</summary>
public sealed class GovernanceApiTests(ApiFactory api) : IClassFixture<ApiFactory>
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

    /// <summary>A second administrator, since nobody approves their own change.</summary>
    private async Task<HttpClient> SecondAdminAsync()
    {
        await api.WithDbAsync(async db =>
        {
            if (await db.Users.AnyAsync(u => u.UserName == "admin2")) return 0;
            var admin = await db.Users.Include(u => u.UserRoles).FirstAsync(u => u.UserName == "admin");
            var second = new User { UserName = "admin2", DisplayName = "Second Admin", PasswordHash = admin.PasswordHash };
            foreach (var role in admin.UserRoles) second.UserRoles.Add(new UserRole { RoleId = role.RoleId });
            db.Users.Add(second);
            return await db.SaveChangesAsync();
        });
        return await api.SignedInAsync("admin2");
    }

    private static async Task<JsonNode> PolicyAsync(HttpClient client, string key) =>
        (await JsonAsync(await client.GetAsync("/api/admin/facility-policies"))).AsArray().First(p => p!["key"]!.GetValue<string>() == key)!;

    private static async Task<HttpResponseMessage> SetPolicyAsync(HttpClient client, string key, string value) =>
        await client.PutAsJsonAsync($"/api/admin/facility-policies/{(await PolicyAsync(client, key))["id"]}", new { value, reason = "Test of approval" });

    [Fact]
    public async Task WithApprovalOn_AChangeWaits_UntilSomeoneElseApproves()
    {
        var admin = await api.SignedInAsync("admin");
        var second = await SecondAdminAsync();
        await JsonAsync(await SetPolicyAsync(admin, FacilityPolicyKeys.SecondApproval, "true"));
        try
        {
            var before = (await PolicyAsync(admin, FacilityPolicyKeys.RoutineTurnaroundMinutes))["value"]!.GetValue<string>();
            var file = await (await admin.GetAsync("/api/admin/config-transfer/export")).Content.ReadAsStringAsync();
            // A value that is not allowed is refused at once, and nothing waits.
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await SetPolicyAsync(admin, FacilityPolicyKeys.RoutineTurnaroundMinutes, "99999999")).StatusCode);
            var held = await SetPolicyAsync(admin, FacilityPolicyKeys.RoutineTurnaroundMinutes, "300");
            Assert.Equal(HttpStatusCode.Conflict, held.StatusCode);
            var id = (await held.Content.ReadFromJsonAsync<JsonObject>())!["heldChangeId"]!.GetValue<long>();
            Assert.Equal(before, (await PolicyAsync(admin, FacilityPolicyKeys.RoutineTurnaroundMinutes))["value"]!.GetValue<string>());
            Assert.Contains("already waits", await ErrorAsync(await SetPolicyAsync(second, FacilityPolicyKeys.RoutineTurnaroundMinutes, "301")));

            var row = (await JsonAsync(await second.GetAsync("/api/admin/held-changes")))["changes"]!.AsArray().Single(c => c!["id"]!.GetValue<long>() == id)!;
            var difference = row["differences"]!.AsArray().Single()!;
            Assert.Equal((before, "300"), (difference["before"]!.GetValue<string>(), difference["after"]!.GetValue<string>()));

            Assert.Contains("Someone else", await ErrorAsync(await admin.PostAsJsonAsync($"/api/admin/held-changes/{id}/approve", new { password = "demo" })));
            await ErrorAsync(await second.PostAsJsonAsync($"/api/admin/held-changes/{id}/approve", new { password = "wrong" }));
            Assert.Equal(before, (await PolicyAsync(admin, FacilityPolicyKeys.RoutineTurnaroundMinutes))["value"]!.GetValue<string>());
            await JsonAsync(await second.PostAsJsonAsync($"/api/admin/held-changes/{id}/approve", new { password = "demo" }));
            Assert.Equal("300", (await PolicyAsync(admin, FacilityPolicyKeys.RoutineTurnaroundMinutes))["value"]!.GetValue<string>());
            var (state, reason) = await api.WithDbAsync(async db => ((await db.HeldChanges.FirstAsync(c => c.Id == id)).State,
                (await db.ConfigurationChangeHistory.OrderByDescending(h => h.Id).FirstAsync()).ChangeReason));
            Assert.Equal(HeldChangeState.Applied, state);
            Assert.Contains("asked for by admin", reason);

            // Settings brought in from a file wait in the same way.
            var item = $"SystemSetting|{FacilityPolicyKeys.RoutineTurnaroundMinutes}";
            var import = await admin.PostAsJsonAsync("/api/admin/config-transfer/import", new { file, reason = "Put back", only = new[] { item } });
            Assert.Equal(HttpStatusCode.Conflict, import.StatusCode);
            Assert.Equal("300", (await PolicyAsync(admin, FacilityPolicyKeys.RoutineTurnaroundMinutes))["value"]!.GetValue<string>());
            await JsonAsync(await second.PostAsJsonAsync($"/api/admin/held-changes/{(await import.Content.ReadFromJsonAsync<JsonObject>())!["heldChangeId"]}/approve", new { password = "demo" }));
            Assert.Equal(before, (await PolicyAsync(admin, FacilityPolicyKeys.RoutineTurnaroundMinutes))["value"]!.GetValue<string>());
            Assert.Empty((await JsonAsync(await second.GetAsync("/api/admin/held-changes")))["changes"]!.AsArray());
        }
        finally
        {
            await TurnOffAsync(admin, second);
        }
    }

    [Fact]
    public async Task WithApprovalOn_DraftsAreFree_AndMakingOneActiveWaits()
    {
        var admin = await api.SignedInAsync("admin");
        var second = await SecondAdminAsync();
        await JsonAsync(await SetPolicyAsync(admin, FacilityPolicyKeys.SecondApproval, "true"));
        try
        {
            var draft = await JsonAsync(await admin.PostAsJsonAsync("/api/admin/phases", new { code = "HELD1", name = "Held phase", sortOrder = 90 }));
            var id = draft["id"]!.GetValue<long>();
            await JsonAsync(await admin.PutAsJsonAsync($"/api/admin/phases/{id}", new { code = "HELD1", name = "Held phase two", sortOrder = 91 }));
            var held = await admin.PostAsJsonAsync($"/api/admin/phases/{id}/activate", new { reason = "Ready" });
            Assert.Equal(HttpStatusCode.Conflict, held.StatusCode);
            Assert.False(await api.WithDbAsync(db => db.PhaseDefinitions.AnyAsync(p => p.Id == id && p.IsActive)));
            var change = (await held.Content.ReadFromJsonAsync<JsonObject>())!["heldChangeId"]!.GetValue<long>();

            // Someone without the permission the change needs cannot approve it.
            var viewer = await api.SignedInAsync("viewer");
            Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync($"/api/admin/held-changes/{change}/approve", new { password = "demo" })).StatusCode);

            // The draft moves on while the change waits, so approving it is refused.
            await api.WithDbAsync(db => db.PhaseDefinitions.Where(p => p.Id == id).ExecuteUpdateAsync(s => s.SetProperty(p => p.Name, "Moved on")));
            Assert.Contains("has changed since", await ErrorAsync(await second.PostAsJsonAsync($"/api/admin/held-changes/{change}/approve", new { password = "demo" })));
            Assert.Contains("reason", await ErrorAsync(await second.PostAsJsonAsync($"/api/admin/held-changes/{change}/close", new { reason = "" })));
            await JsonAsync(await second.PostAsJsonAsync($"/api/admin/held-changes/{change}/close", new { reason = "Ask again" }));
            Assert.Equal(HeldChangeState.Rejected, await api.WithDbAsync(async db => (await db.HeldChanges.FirstAsync(c => c.Id == change)).State));
        }
        finally
        {
            await TurnOffAsync(admin, second);
        }
    }

    [Fact]
    public async Task SettingsFile_ComparesEqualToItself_AndBringsInOnlyWhatIsChosen()
    {
        var admin = await api.SignedInAsync("admin");
        var file = await (await admin.GetAsync("/api/admin/config-transfer/export")).Content.ReadAsStringAsync();
        var same = await JsonAsync(await admin.PostAsJsonAsync("/api/admin/config-transfer/compare", new { file }));
        Assert.Empty(same["items"]!.AsArray());
        Assert.True(same["same"]!.GetValue<int>() > 50);
        Assert.Contains("changed after it was saved", await ErrorAsync(await admin.PostAsJsonAsync("/api/admin/config-transfer/compare", new { file = file.Replace("\"Name\": \"", "\"Name\": \"X") })));
        Assert.Contains("not a settings file", await ErrorAsync(await admin.PostAsJsonAsync("/api/admin/config-transfer/compare", new { file = "{}" })));

        // This system drifts from the file: one product renamed, one of its match rules flipped, one reason gone to another code, one phase added.
        var product = await api.WithDbAsync(async db =>
        {
            var p = await db.ProductTypes.OrderBy(x => x.Id).FirstAsync(x => x.IsActive);
            var name = p.Name;
            p.Name = "Renamed";
            var reason = await db.UnitDiscardReasons.FirstAsync();
            reason.Code = "ZZMOVED";
            db.PhaseDefinitions.Add(new() { Code = "ONLYHERE", Name = "Only here" });
            await db.SaveChangesAsync();
            return (p.Id, Name: name);
        });
        var found = (await JsonAsync(await admin.PostAsJsonAsync("/api/admin/config-transfer/compare", new { file })))["items"]!.AsArray();
        Assert.Equal(4, found.Count);
        var changed = found.Single(i => i!["kind"]!.GetValue<int>() == 1)!;
        Assert.Equal("Renamed", changed["differences"]![0]!["before"]!.GetValue<string>());
        Assert.Contains(found, i => i!["key"]!.GetValue<string>() == "ONLYHERE" && i["kind"]!.GetValue<int>() == 2);

        Assert.Contains("reason", await ErrorAsync(await admin.PostAsJsonAsync("/api/admin/config-transfer/import", new { file, reason = " " })));
        await JsonAsync(await admin.PostAsJsonAsync("/api/admin/config-transfer/import", new { file, reason = "Go-live", only = new[] { changed["id"]!.GetValue<string>() } }));
        var after = await api.WithDbAsync(async db => (await db.ProductTypes.AsNoTracking().FirstAsync(p => p.Id == product.Id), await db.UnitDiscardReasons.CountAsync(r => r.Code == "ZZMOVED"), await db.PhaseDefinitions.CountAsync(p => p.Code == "ONLYHERE")));
        Assert.Equal((product.Name, 1, 1), (after.Item1.Name, after.Item2, after.Item3));
        Assert.Contains("Go-live", await api.WithDbAsync(async db => (await db.ConfigurationChangeHistory.OrderByDescending(h => h.Id).FirstAsync()).ChangeReason));
        await JsonAsync(await admin.PostAsJsonAsync("/api/admin/config-transfer/import", new { file, reason = "The rest" }));
        Assert.Equal([2, 2], (await JsonAsync(await admin.PostAsJsonAsync("/api/admin/config-transfer/compare", new { file })))["items"]!.AsArray().Select(i => i!["kind"]!.GetValue<int>()));

        var tech = await api.SignedInAsync("tech1");
        Assert.Equal(HttpStatusCode.Forbidden, (await tech.PostAsJsonAsync("/api/admin/config-transfer/import", new { file, reason = "x" })).StatusCode);
    }

    [Fact]
    public async Task SettingsFile_FillsANewSystem_WithItsLinks()
    {
        using var other = new ApiFactory();
        var from = await other.SignedInAsync("admin");
        await other.WithDbAsync(async db =>
        {
            var test = await db.TestDefinitions.FirstAsync(t => t.IsActive);
            db.ProductTypes.Add(new ProductType { ProductCode = "NEWP", Name = "New product", IsActive = true, RhPositiveRetypeTestId = test.Id, AboCompatibilities = [new ProductAboCompatibility { PatientAbo = AboGroup.A, UnitAbo = AboGroup.O, IsAllowed = true }] });
            return await db.SaveChangesAsync();
        });
        var file = await (await from.GetAsync("/api/admin/config-transfer/export")).Content.ReadAsStringAsync();
        var admin = await api.SignedInAsync("admin");
        var match = (await JsonAsync(await admin.PostAsJsonAsync("/api/admin/config-transfer/compare", new { file })))["items"]!.AsArray().Single(i => i!["key"]!.GetValue<string>().StartsWith("NEWP |"))!["id"]!.GetValue<string>();
        Assert.Contains("needs product NEWP", await ErrorAsync(await admin.PostAsJsonAsync("/api/admin/config-transfer/import", new { file, reason = "x", only = new[] { match } })));
        await JsonAsync(await admin.PostAsJsonAsync("/api/admin/config-transfer/import", new { file, reason = "Load", only = new[] { match, "ProductType|NEWP" } }));
        var product = await api.WithDbAsync(db => db.ProductTypes.Include(p => p.AboCompatibilities).Include(p => p.RhPositiveRetypeTest).FirstAsync(p => p.ProductCode == "NEWP"));
        Assert.NotNull(product.RhPositiveRetypeTest);
        Assert.True(Assert.Single(product.AboCompatibilities).IsAllowed);
    }

    private static async Task TurnOffAsync(HttpClient admin, HttpClient second)
    {
        // Turning it off needs approval too.
        var off = await SetPolicyAsync(admin, FacilityPolicyKeys.SecondApproval, "false");
        Assert.Equal(HttpStatusCode.Conflict, off.StatusCode);
        var id = (await off.Content.ReadFromJsonAsync<JsonObject>())!["heldChangeId"]!.GetValue<long>();
        await JsonAsync(await second.PostAsJsonAsync($"/api/admin/held-changes/{id}/approve", new { password = "demo" }));
    }
}
