using System.Text.RegularExpressions;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace BloodBankLIS.E2E.Tests;

/// <summary>
/// Checks every page with axe for problems that keep someone from using it with a keyboard, a screen reader, or low
/// vision (WCAG 2.1 A and AA). A tool finds only part of what matters; it does not show that a page is accessible.
/// </summary>
public class AccessibilityTests(AppFixture app) : IClassFixture<AppFixture>
{
    private static readonly AxeRunOptions Options = new()
    {
        RunOnly = new RunOnlyOptions { Type = "tag", Values = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"] }
    };

    private static readonly AxeRunOptions Colors = new() { RunOnly = new RunOnlyOptions { Type = "rule", Values = ["color-contrast"] } };

    [BrowserFact]
    public async Task EveryPage_HasNoProblemThatAxeFinds()
    {
        var found = new Dictionary<string, (string Help, List<string> Where)>();
        var signIn = await app.OpenAsync("/login");
        await Expect(signIn.GetByPlaceholder("e.g. tech1")).ToBeEnabledAsync();
        await CheckAsync(signIn, "/login", found);

        var page = await app.SignInAsync("admin", "/patients");
        await Expect(page.Locator("table.bb tbody tr").First).ToBeVisibleAsync();
        var paths = (await page.Locator("nav a[href]").EvaluateAllAsync<string[]>("all => all.map(a => new URL(a.href).pathname)"))
            .Concat(["/patients/1", "/patients/1?tab=orders", "/patients/1?tab=results", "/patients/1?tab=products", "/patients/1?tab=history", "/inventory/units/1", "/hl7/test", "/account/security", "/account/preferences", "/chart-access"])
            .Where(p => !p.Contains("download", StringComparison.Ordinal)).Distinct().ToList();
        Assert.True(paths.Count > 60, $"Only {paths.Count} pages were found.");
        // Three windows share the pages, so the check of every page stays within a few minutes.
        IPage[] windows = [page, await app.SignInAsync("admin", "/patients"), await app.SignInAsync("admin", "/patients")];
        await Task.WhenAll(windows.Select((window, n) => CheckAllAsync(window, paths.Where((_, i) => i % windows.Length == n), found)));

        Assert.True(found.Count == 0, Environment.NewLine + string.Join(Environment.NewLine, found.OrderByDescending(f => f.Value.Where.Count)
            .Select(f => $"{f.Key} ({f.Value.Where.Count}): {f.Value.Help}{string.Concat(f.Value.Where.Take(400).Select(w => Environment.NewLine + "    " + w))}")));
    }

    private static async Task CheckAllAsync(IPage page, IEnumerable<string> paths, Dictionary<string, (string Help, List<string> Where)> found)
    {
        // Colors are read while they still fade from one theme to the other.
        await page.AddStyleTagAsync(new() { Content = "* { transition: none !important; animation: none !important; }" });
        foreach (var path in paths)
        {
            await page.EvaluateAsync("p => Blazor.navigateTo(p)", path);
            try
            {
                await page.WaitForFunctionAsync("p => location.pathname + location.search === p && !document.querySelector('.loading')", path);
            }
            catch (TimeoutException)
            {
                Assert.Fail($"{path} did not finish loading; the window shows {page.Url}: {await page.EvaluateAsync<string>("document.querySelector('.loading')?.parentElement.textContent.trim().slice(0, 200) || ''")}");
            }

            await Expect(page.Locator("h1").First).ToBeVisibleAsync();
            await page.WaitForTimeoutAsync(600);
            await CheckAsync(page, path, found);
            await page.EvaluateAsync("document.documentElement.setAttribute('data-bs-theme', 'dark')");
            await CheckAsync(page, path + " (dark)", found, Colors);
            await page.EvaluateAsync("document.documentElement.setAttribute('data-bs-theme', 'light')");
        }
    }

    private static async Task CheckAsync(IPage page, string path, Dictionary<string, (string Help, List<string> Where)> found, AxeRunOptions? options = null)
    {
        var violations = (await page.RunAxe(options ?? Options)).Violations;
        lock (found) foreach (var violation in violations)
        {
            if (!found.TryGetValue(violation.Id, out var entry)) found[violation.Id] = entry = (violation.Help, []);
            entry.Where.AddRange(violation.Nodes.Select(n => $"{path}  {Regex.Replace(n.Html, @"\s+", " ")[..Math.Min(170, Regex.Replace(n.Html, @"\s+", " ").Length)]}"));
        }
    }
}
