using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Playwright;

namespace BloodBankLIS.E2E.Tests;

/// <summary>Runs only when BLOODBANK_E2E=1, because it starts both programs and a browser.</summary>
public sealed class BrowserFactAttribute : FactAttribute
{
    public BrowserFactAttribute()
    {
        if (!AppFixture.Enabled)
        {
            Skip = "Set BLOODBANK_E2E=1 to run the browser tests.";
        }
    }
}

/// <summary>
/// The API and the site, started as they are in use, over a throwaway SQLite database with the
/// demo data. BLOODBANK_E2E_BROWSER names an installed browser, such as msedge; without it
/// Playwright's own Chromium is used.
/// </summary>
public sealed class AppFixture : IAsyncLifetime
{
    public static bool Enabled => Environment.GetEnvironmentVariable("BLOODBANK_E2E") == "1";

    private readonly string _folder = Directory.CreateTempSubdirectory("bblis-e2e-").FullName;
    private readonly List<Process> _programs = [];
    private readonly ConcurrentQueue<string> _output = new();
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public string Site { get; private set; } = "";

    public async Task InitializeAsync()
    {
        if (!Enabled)
        {
            return;
        }

        var api = $"http://127.0.0.1:{FreePort()}";
        Site = $"http://127.0.0.1:{FreePort()}";
        Start("BloodBankLIS.Api", api, new()
        {
            ["Database__Provider"] = "Sqlite",
            ["ConnectionStrings__BloodBankLIS"] = $"Data Source={Path.Combine(_folder, "e2e.db")}",
            ["Auth__DataProtectionKeysFolder"] = Path.Combine(_folder, "keys"),
            ["Backup__Folder"] = Path.Combine(_folder, "backups")
        });
        Start("BloodBankLIS.Web", Site, new() { ["Api__BaseUrl"] = api + "/" });

        // The site is ready only when the API and its database are.
        using var http = new HttpClient();
        var deadline = DateTime.UtcNow.AddMinutes(3);
        while (!await IsReadyAsync(http))
        {
            if (DateTime.UtcNow > deadline || _programs.Any(p => p.HasExited))
            {
                throw new InvalidOperationException("The app did not start." + Environment.NewLine + string.Join(Environment.NewLine, _output.TakeLast(40)));
            }

            await Task.Delay(500);
        }

        Assertions.SetDefaultExpectTimeout(15_000);
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new() { Channel = Environment.GetEnvironmentVariable("BLOODBANK_E2E_BROWSER") });
    }

    /// <summary>A new browser window with no earlier sign-in.</summary>
    public async Task<IPage> OpenAsync(string path, Func<IPage, Task>? before = null, WaitUntilState until = WaitUntilState.NetworkIdle)
    {
        var page = await (await _browser!.NewContextAsync(new() { ViewportSize = new() { Width = 1500, Height = 1000 } })).NewPageAsync();
        // A shared test machine is slower than a desk.
        page.SetDefaultTimeout(30_000);
        if (before is not null) await before(page);
        await page.GotoAsync(Site + path, new() { WaitUntil = until });
        return page;
    }

    public async Task<IPage> SignInAsync(string userName, string path, string password = "demo")
    {
        var page = await OpenAsync($"/login?returnUrl={Uri.EscapeDataString(path)}");
        await page.GetByPlaceholder("e.g. tech1").FillAsync(userName);
        await page.GetByPlaceholder("Demo password is demo").FillAsync(password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Sign in", Exact = true }).ClickAsync();
        return page;
    }

    private async Task<bool> IsReadyAsync(HttpClient http)
    {
        try
        {
            return (await http.GetAsync(Site + "/health/ready")).IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    private void Start(string project, string url, Dictionary<string, string> settings)
    {
        // tests/<this>/bin/<Configuration>/net10.0/ -> the same configuration of the program.
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        var root = here.Parent!.Parent!.Parent!.Parent!.Parent!.FullName;
        var folder = Path.Combine(root, "src", project);
        var start = new ProcessStartInfo("dotnet", $"\"{Path.Combine(folder, "bin", here.Parent!.Name, here.Name, project + ".dll")}\"")
        {
            WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true
        };
        settings["ASPNETCORE_ENVIRONMENT"] = "Development";
        settings["ASPNETCORE_URLS"] = url;
        settings["DevMode__Enabled"] = "false";
        foreach (var (key, value) in settings)
        {
            start.Environment[key] = value;
        }

        var program = Process.Start(start) ?? throw new InvalidOperationException($"{project} did not start.");
        program.OutputDataReceived += (_, e) => Keep(e.Data);
        program.ErrorDataReceived += (_, e) => Keep(e.Data);
        program.BeginOutputReadLine();
        program.BeginErrorReadLine();
        _programs.Add(program);

        void Keep(string? line)
        {
            if (line is not null) _output.Enqueue($"{project}: {line}");
        }
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    public async Task DisposeAsync()
    {
        if (_browser is not null) await _browser.DisposeAsync();
        _playwright?.Dispose();
        foreach (var program in _programs)
        {
            if (!program.HasExited) program.Kill(entireProcessTree: true);
            await program.WaitForExitAsync();
            program.Dispose();
        }

        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // A file can stay locked for a moment after its program ends; the temp folder is cleaned by the system.
        }
    }
}
