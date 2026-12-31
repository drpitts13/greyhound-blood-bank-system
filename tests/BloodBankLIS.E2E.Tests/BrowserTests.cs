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

    /// <summary>A reload and a second tab stay signed in; a locked screen stays locked; signing out ends both.</summary>
    [BrowserFact]
    public async Task Reload_StaysSignedIn_LockedStaysLocked_AndSignOutEndsIt()
    {
        var page = await app.SignInAsync("tech1", "/patients");
        await Expect(page.Locator(".bb-content table.bb tbody tr").First).ToBeVisibleAsync();
        await WaitForCookieAsync(page, there: true);
        await page.ReloadAsync();
        await Expect(page.Locator(".bb-content table.bb tbody tr").First).ToBeVisibleAsync();
        var second = await page.Context.NewPageAsync();
        await second.GotoAsync(app.Site + "/inventory");
        await Expect(second.Locator(".bb-content h1").First).ToContainTextAsync("Inventory");
        // Page scripts cannot read the cookie.
        Assert.DoesNotContain("hemocore-session", await page.EvaluateAsync<string>("document.cookie"));

        await Button(page, "Lock").ClickAsync();
        await Expect(page.GetByText("Screen locked")).ToBeVisibleAsync();
        await page.WaitForTimeoutAsync(500);
        await page.ReloadAsync();
        await Expect(page.GetByText("Screen locked")).ToBeVisibleAsync();
        await Expect(page.Locator(".bb-content table.bb")).ToHaveCountAsync(0);
        await page.Locator("#bb-lock-password").FillAsync("demo");
        await Button(page, "Unlock").ClickAsync();
        await Expect(page.Locator(".bb-content table.bb tbody tr").First).ToBeVisibleAsync();

        await page.Locator(".bb-user > summary").ClickAsync();
        await page.Locator("[data-sign-out]").ClickAsync();
        await Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/login"));
        await WaitForCookieAsync(page, there: false);
        await page.GotoAsync(app.Site + "/patients");
        await Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/login"));
    }

    private static async Task WaitForCookieAsync(IPage page, bool there)
    {
        for (var i = 0; i < 50 && (await page.Context.CookiesAsync()).Any(c => c.Name == "hemocore-session") != there; i++) await Task.Delay(100);
    }

    /// <summary>Ctrl+K opens a screen by name, and Back returns to the filter that was showing.</summary>
    [BrowserFact]
    public async Task CommandBox_OpensAScreen_AndBackPutsTheFilterBack()
    {
        var page = await app.SignInAsync("admin", "/audit");
        var user = page.Locator(".bb-content input[type=number]").First;
        await Expect(page.Locator(".bb-content table.bb tbody tr").First).ToBeVisibleAsync();
        await user.FillAsync("1");
        await Button(page, "Search").ClickAsync();
        await page.Keyboard.PressAsync("Control+k");
        await page.Locator("#bb-command-text").FillAsync("storage temps");
        await page.Keyboard.PressAsync("Enter");
        await Expect(page).ToHaveURLAsync(app.Site + "/storage-temps");
        await page.GoBackAsync();
        await Expect(page).ToHaveURLAsync(app.Site + "/audit");
        await Expect(user).ToHaveValueAsync("1");
    }

    /// <summary>Entries typed and not saved come back after the window closes; the save button says what is missing; leaving asks first.</summary>
    [BrowserFact]
    public async Task UnsavedEntries_ComeBack_AndLeavingAsksFirst()
    {
        var page = await app.SignInAsync("admin", "/patients");
        await Button(page, "Register patient").ClickAsync();
        await Field(page, "MRN").PressSequentiallyAsync("DRAFT-1");
        await Field(page, "Last name").PressSequentiallyAsync("Kept");
        await page.WaitForTimeoutAsync(3500);

        // A new window, as after a crash: nothing carried over in the browser.
        var again = await app.SignInAsync("admin", "/patients");
        await Expect(again.Locator(".bb-draft")).ToContainTextAsync("did not save them");
        await Button(again, "Put them back").ClickAsync();
        await Expect(again.Locator(".bb-draft")).ToContainTextAsync("Open that form first");
        await Button(again, "Register patient").ClickAsync();
        await Button(again, "Put them back").ClickAsync();
        await Expect(Field(again, "MRN")).ToHaveValueAsync("DRAFT-1");
        await Expect(Field(again, "Last name")).ToHaveValueAsync("Kept");

        await again.Locator(".bb-nav a[href=alerts]").ClickAsync();
        await Expect(again.Locator(".bb-confirm")).ToContainTextAsync("not saved");
        await Button(again, "Stay here").ClickAsync();
        await Expect(again).ToHaveURLAsync(app.Site + "/patients");
        await again.Locator(".bb-nav a[href=alerts]").ClickAsync();
        await Button(again, "Leave and lose them").ClickAsync();
        await Expect(again).ToHaveURLAsync(app.Site + "/alerts");
    }

    /// <summary>A hidden or moved column takes its heading along, also in rows that arrive later; a preview opens beside the list; a phone shows cards.</summary>
    [BrowserFact]
    public async Task Lists_ColumnsStayUnderTheirHeadings_PreviewOpens_AndPhonesShowCards()
    {
        var page = await app.SignInAsync("admin", "/patients");
        var table = page.Locator(".bb-content table.bb").First;
        await Expect(table.Locator("tbody tr").First).ToBeVisibleAsync();
        await Button(page, "Columns").ClickAsync();
        await Expect(page.GetByLabel("ABO/Rh", new() { Exact = true })).ToBeDisabledAsync();
        await page.GetByLabel("Sex", new() { Exact = true }).UncheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Move DOB up" }).ClickAsync();
        await Button(page, "Done").ClickAsync();
        await Expect(Button(page, "Columns (1 hidden)")).ToBeVisibleAsync();

        async Task CheckAsync()
        {
            Assert.Equal(["MRN", "DOB", "Name", "Sex", "Location", "ABO/Rh", "Alerts"], await table.Locator("thead th").EvaluateAllAsync<string[]>("all => all.map(c => c.textContent.trim())"));
            foreach (var row in await table.Locator("tbody tr").AllAsync())
            {
                Assert.Matches(@"^\d{4}-\d\d-\d\d$", (await row.Locator("td").Nth(1).InnerTextAsync()).Trim());
                Assert.Equal(1, await row.Locator("td:nth-child(6)[data-blood-type]").CountAsync());
            }
        }

        await CheckAsync();
        var search = page.GetByLabel("Search by name, MRN or date of birth");
        var all = await table.Locator("tbody tr").CountAsync();
        await search.FillAsync((await table.Locator("tbody tr td").First.InnerTextAsync()).Trim());
        await Expect(table.Locator("tbody tr")).ToHaveCountAsync(1);
        await CheckAsync();
        await search.FillAsync("");
        await Expect(table.Locator("tbody tr")).ToHaveCountAsync(all);
        await CheckAsync();

        // The choice is this person's own and is there after a reload.
        await page.ReloadAsync();
        await Expect(Button(page, "Columns (1 hidden)")).ToBeVisibleAsync();
        await CheckAsync();

        await table.Locator("tbody tr").First.HoverAsync();
        await table.Locator("[data-preview]").First.ClickAsync();
        await Expect(page.Locator(".bb-preview")).ToContainTextAsync("Antibodies");
        await page.Keyboard.PressAsync("Escape");
        await Expect(page.Locator(".bb-preview")).ToHaveCountAsync(0);

        await page.SetViewportSizeAsync(390, 800);
        await Expect(page.Locator("table[data-cards]").First).ToBeVisibleAsync();
        Assert.Equal("DOB", await table.Locator("tbody tr").First.Locator("td").Nth(1).GetAttributeAsync("data-label"));
        await page.WaitForTimeoutAsync(500);
        Assert.Equal("", await page.EvaluateAsync<string>("document.documentElement.scrollWidth <= innerWidth + 1 ? '' : [...document.querySelectorAll('.bb-main, .bb-main *')].filter(e => e.getBoundingClientRect().right > innerWidth + 1).slice(0, 12).map(e => e.tagName + '.' + e.className + ' ' + Math.round(e.getBoundingClientRect().right)).join('; ')"));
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
        await Button(admin, "Set temporary password").ClickAsync();
        await Button(admin, "Replace password").ClickAsync();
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
