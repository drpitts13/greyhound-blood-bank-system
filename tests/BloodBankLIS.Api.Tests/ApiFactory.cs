using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BloodBankLIS.Api.Tests;

/// <summary>The real API over a throwaway SQLite database with the demo data. Background services are off.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _folder = Directory.CreateTempSubdirectory("bblis-api-").FullName;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("DevMode:Enabled", "false");
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("ConnectionStrings:BloodBankLIS", $"Data Source={Path.Combine(_folder, "api.db")}");
        builder.UseSetting("Auth:DataProtectionKeysFolder", Path.Combine(_folder, "keys"));
        builder.UseSetting("Backup:Folder", Path.Combine(_folder, "backups"));
        builder.ConfigureServices(services =>
        {
            foreach (var background in services
                .Where(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType?.Namespace?.StartsWith("BloodBankLIS", StringComparison.Ordinal) == true)
                .ToList())
            {
                services.Remove(background);
            }
        });
    }

    public async Task<HttpClient> SignedInAsync(string userName, string password = "demo")
    {
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { userName, password, workstation = "TEST" });
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("sessionToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public async Task<T> WithDbAsync<T>(Func<BloodBankDbContext, Task<T>> work)
    {
        using var scope = Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<BloodBankDbContext>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // Windows can hold the file a moment longer; the temp folder is cleaned by the system.
        }
    }
}
