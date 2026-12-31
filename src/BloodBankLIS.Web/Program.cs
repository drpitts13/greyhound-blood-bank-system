using BloodBankLIS.Help;
using BloodBankLIS.Web.Components;
using BloodBankLIS.Web.Hosting;
using BloodBankLIS.Web.Security;
using BloodBankLIS.Web.Services;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.Hosting.WindowsServices;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    // A Windows service starts in the system folder, not beside its files.
    ContentRootPath = WindowsServiceHelpers.IsWindowsService() ? AppContext.BaseDirectory : null
});
builder.Services.AddWindowsService();
// An installed copy keeps its settings outside the program folder, so an update does not touch them.
if (builder.Configuration["BLOODBANK_SETTINGS"] is { Length: > 0 } settingsFile) builder.Configuration.AddJsonFile(settingsFile, optional: false);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Dev mode (no-login). Hard-fail if enabled outside Development.
var devModeEnabled = builder.Configuration.GetValue("DevMode:Enabled", false);
if (devModeEnabled && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException(
        $"DevMode:Enabled is true in the '{builder.Environment.EnvironmentName}' environment. " +
        "No-login dev mode is permitted only in Development. Disable it before deploying.");
}

var devMode = new DevModeState
{
    Enabled = devModeEnabled && builder.Environment.IsDevelopment(),
    UserName = builder.Configuration["DevMode:UserName"] ?? "DEV_ADMIN"
};
builder.Services.AddSingleton(devMode);

var desktopHost = builder.Configuration.GetSection(DesktopHostOptions.SectionName).Get<DesktopHostOptions>()
    ?? new DesktopHostOptions();
builder.Services.AddSingleton(desktopHost);
builder.Services.AddSingleton<DesktopHostLifetime>();
if (!desktopHost.IsServer)
{
    // A shared server stays up regardless of how many browser sessions are open.
    builder.Services.AddSingleton<CircuitHandler, DesktopShutdownCircuitHandler>();
}

builder.Services.AddSingleton<SystemMode>();
builder.Services.AddHostedService<FacilityClockSync>();
builder.Services.AddScoped<UserSession>();
builder.Services.AddScoped<UserPreferences>();
builder.Services.AddScoped<IdentityHeaderHandler>();

// Typed client over the HTTP API. Default to the API's HTTP endpoint to avoid dev-cert
// friction for server-to-server calls; override with Api:BaseUrl in configuration.
var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? BloodBankApiClient.DefaultBaseUrl;
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ReportDownloadCache>();
builder.Services.AddDataProtection();
builder.Services.AddSingleton<SignInKeeper>();
builder.Services.AddScoped<ListMemory>();
builder.Services.AddScoped<UndoService>();
var manualDirectory = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "..", "docs", "user-manual"));
var helpCatalog = builder.Environment.IsDevelopment() && Directory.Exists(manualDirectory)
    ? HelpCatalog.LoadFromDirectory(manualDirectory)
    : HelpCatalog.LoadEmbedded();
builder.Services.AddSingleton(helpCatalog);
builder.Services.AddSingleton<ManualPdfCache>();

// The factory builds its handlers in a scope of its own, so AddHttpMessageHandler would give
// IdentityHeaderHandler an empty UserSession and every call after sign-in would be anonymous.
// Pool the connections with the factory, but attach the identity from this circuit's scope.
builder.Services.AddHttpClient(nameof(BloodBankApiClient));
builder.Services.AddScoped(services =>
{
    var identity = services.GetRequiredService<IdentityHeaderHandler>();
    identity.InnerHandler = services.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(nameof(BloodBankApiClient));
    return new BloodBankApiClient(new HttpClient(identity, disposeHandler: false)
    {
        BaseAddress = new Uri(apiBaseUrl),
        Timeout = TimeSpan.FromMinutes(2)
    });
});

builder.Services.AddHealthChecks().AddCheck<ApiHealthCheck>("api");

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseMiddleware<SecurityHeadersMiddleware>();

app.UseAntiforgery();
// "live": this process answers. "ready": the API behind it, and its database, answer too.
app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready");
app.MapGet("/help-figures/{name}", (string name, HelpCatalog catalog) =>
{
    if (!catalog.TryGetFigure(name, out var bytes))
        return Results.NotFound();
    return Results.File(bytes, "image/png");
});
app.MapGet("/downloads/manuals/{guide}", (string guide, ManualPdfCache cache) =>
{
    if (!HelpGuides.IsKnown(guide))
        return Results.NotFound();
    var canonical = HelpGuides.Canonical(guide);
    return Results.File(cache.Get(canonical), "application/pdf", HelpGuides.FileName(canonical));
});
app.MapGet("/downloads/reports/{token}", (string token, ReportDownloadCache cache) =>
{
    var file = cache.Take(token);
    return file is null
        ? Results.NotFound()
        : Results.File(file.Bytes, file.ContentType, file.FileName);
});

app.MapSignInKeeper();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
