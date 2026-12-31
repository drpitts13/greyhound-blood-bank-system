using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace BloodBankLIS.E2E.Tests;

/// <summary>The paths that only break in a real browser: sign-in, carrying the session to the API, and live pages.</summary>
public class BrowserTests(AppFixture app) : IClassFixture<AppFixture>
{
    private static ILocator Button(IPage page, string name) => page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private static ILocator Field(IPage page, string label) =>
        page.Locator(".field", new() { Has = page.Locator("label", new() { HasTextRegex = new($"^{label}$") }) }).Locator("input, select, textarea").First;

    [BrowserFact]
    public async Task SignIn_CarriesTheSessionToEveryRequest()
    {
        var page = await app.SignInAsync("tech1", "/patients");
        await Expect(page).ToHaveURLAsync(app.Site + "/patients");
        await Expect(page.Locator("table.bb tbody tr").First).ToBeVisibleAsync();
        await Expect(page.GetByText("MRN0001", new() { Exact = true }).First).ToBeVisibleAsync();
    }

    [BrowserFact]
    public async Task SignIn_WrongPassword_ShowsAnErrorAndStays()
    {
        var page = await app.SignInAsync("viewer", "/patients", "not-the-password");
        await Expect(page.GetByText("Check the username and password.")).ToBeVisibleAsync();
        await Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/login"));
    }

    /// <summary>On a slow network the page shows before it can respond. The form must wait, not lose the click.</summary>
    [BrowserFact]
    public async Task SignIn_WaitsUntilThePageIsConnected()
    {
        var page = await app.OpenAsync("/login?returnUrl=%2Fpatients", async p =>
            await p.RouteAsync("**/_framework/blazor.web*.js", async route => { await Task.Delay(2500); await route.ContinueAsync(); }), WaitUntilState.Commit);
        await Expect(page.GetByPlaceholder("e.g. tech1")).ToBeDisabledAsync();
        await Expect(Button(page, "Connecting...")).ToBeDisabledAsync();
        await page.GetByPlaceholder("e.g. tech1").FillAsync("tech1");
        await page.GetByPlaceholder("Demo password is demo").FillAsync("demo");
        await Button(page, "Sign in").ClickAsync();
        await Expect(page).ToHaveURLAsync(app.Site + "/patients", new() { Timeout = 15000 });
    }

    [BrowserFact]
    public async Task PagesNeedASession()
    {
        var page = await app.OpenAsync("/patients");
        await Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/login"));
    }

    [BrowserFact]
    public async Task EveryMenuPage_OpensWithoutAnError()
    {
        var page = await app.SignInAsync("admin", "/patients");
        await Expect(page.Locator("table.bb tbody tr").First).ToBeVisibleAsync();
        var links = (await page.Locator("nav a[href]").EvaluateAllAsync<string[]>("all => all.map(a => a.getAttribute('href'))"))
            .Where(h => !h.StartsWith("http", StringComparison.Ordinal) && !h.Contains("download", StringComparison.Ordinal)).Distinct().ToList();
        Assert.True(links.Count > 30, $"Only {links.Count} menu links were found.");

        var broken = new List<string>();
        foreach (var href in links)
        {
            await page.Locator($"nav a[href='{href}']").First.EvaluateAsync("a => a.click()");
            await page.WaitForURLAsync(u => new Uri(u).AbsolutePath.Trim('/') == href.Trim('/').Split('?')[0]);
            await Expect(page.Locator("h1, h2").First).ToBeVisibleAsync();
            await page.WaitForTimeoutAsync(400);
            if (await page.Locator("#blazor-error-ui").IsVisibleAsync() || await page.GetByText("Sorry, there's nothing at this address").IsVisibleAsync())
            {
                broken.Add(href);
                break;
            }
        }

        Assert.Empty(broken);
    }

    [BrowserFact]
    public async Task List_SortsBothWaysAndBack_AndSavesWhatItShows()
    {
        var page = await app.SignInAsync("admin", "/patients");
        var rows = page.Locator(".bb-content table.bb tbody tr td:first-child");
        await Expect(rows.First).ToBeVisibleAsync();
        await Expect(page.Locator(".bb-content th.bb-sortable").First).ToBeVisibleAsync();
        var original = await rows.AllInnerTextsAsync();

        var heading = page.Locator(".bb-content th.bb-sortable").First;
        await heading.ClickAsync();
        Assert.Equal("ascending", await heading.GetAttributeAsync("aria-sort"));
        var up = await rows.AllInnerTextsAsync();
        Assert.Equal(original.Order(StringComparer.Ordinal), up.Order(StringComparer.Ordinal));
        await heading.ClickAsync();
        Assert.Equal(up.Reverse(), await rows.AllInnerTextsAsync());
        await heading.ClickAsync();
        Assert.Equal(original, await rows.AllInnerTextsAsync());

        var file = await page.RunAndWaitForDownloadAsync(() => page.Locator(".bb-content").GetByText("Save as CSV").First.ClickAsync());
        Assert.Equal("patients.csv", file.SuggestedFilename);
        var lines = await File.ReadAllLinesAsync((await file.PathAsync())!);
        Assert.Equal(original.Count + 1, lines.Length);
    }

    [BrowserFact]
    public async Task TemporaryPassword_IsReplacedAtSignIn()
    {
        const string chosen = "copper lantern river 42";
        var admin = await app.SignInAsync("admin", "/admin/users");
        await admin.Locator("tr", new() { HasText = "supervisor" }).GetByRole(AriaRole.Button, new() { Name = "Manage" }).First.ClickAsync();
        admin.Dialog += (_, dialog) => dialog.AcceptAsync();
        await Button(admin, "Set temporary password").ClickAsync();
        var temporary = (await admin.Locator("p.mono").First.InnerTextAsync()).Trim();

        var page = await app.SignInAsync("supervisor", "/patients", temporary);
        await Field(page, "New password").FillAsync(chosen);
        await Field(page, "New password again").FillAsync(chosen);
        await Button(page, "Sign in").ClickAsync();
        await Expect(page).ToHaveURLAsync(app.Site + "/patients");

        var again = await app.SignInAsync("supervisor", "/account/security", chosen);
        await Expect(again.GetByText("This session")).ToBeVisibleAsync();
        await Expect(again.Locator(".bb-content").GetByRole(AriaRole.Button, new() { Name = "Sign out", Exact = true }).First).ToBeVisibleAsync();
    }
}
