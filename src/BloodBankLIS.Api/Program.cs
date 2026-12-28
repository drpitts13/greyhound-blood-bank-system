using BloodBankLIS.Api.Auth;
using BloodBankLIS.Api.Endpoints;
using BloodBankLIS.Api.ErrorHandling;
using BloodBankLIS.Api.Hosting;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Identity;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Astm;
using BloodBankLIS.HL7;
using BloodBankLIS.Infrastructure;
using BloodBankLIS.Infrastructure.Common;
using BloodBankLIS.Infrastructure.Isbt128;
using BloodBankLIS.Infrastructure.Persistence;
using BloodBankLIS.Api.Printing;
using BloodBankLIS.Printing;
using BloodBankLIS.Printing.Delivery;
using BloodBankLIS.Security;
using BloodBankLIS.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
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

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Encoder = ClinicalJson.WebOptions.Encoder;
});

// An unreadable body or a malformed route/query value reaches the exception handler in every environment, so the
// caller always gets a readable 400 instead of an empty response (Development) or a 500.
builder.Services.Configure<Microsoft.AspNetCore.Routing.RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

var dbProvider = DatabaseOptions.ResolveProvider(builder.Configuration, builder.Environment.IsDevelopment());
var connectionString = DatabaseOptions.ResolveConnectionString(builder.Configuration, builder.Environment.IsDevelopment());

// Dev mode (no-login). Hard-fail if it is ever enabled outside Development.
var devMode = builder.Configuration.GetSection(DevModeOptions.SectionName).Get<DevModeOptions>() ?? new DevModeOptions();
if (devMode.Enabled && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException(
        $"DevMode:Enabled is true in the '{builder.Environment.EnvironmentName}' environment. " +
        "No-login dev mode is permitted only in Development. Disable it before deploying.");
}

var effectiveDevMode = devMode.Enabled && builder.Environment.IsDevelopment();
devMode.Enabled = effectiveDevMode;
builder.Services.AddSingleton(devMode);

var authOptions = builder.Configuration.GetSection(AuthSessionOptions.SectionName).Get<AuthSessionOptions>()
    ?? new AuthSessionOptions();
if (!builder.Environment.IsDevelopment())
{
    authOptions.AllowLegacyIdentityHeader = false;
}

// A copy that people practice on. Its screens say so, and only it and a development copy accept the demonstration password.
var training = new TrainingMode(builder.Configuration.GetValue("Training:Enabled", false));
authOptions.AllowDemoPassword = training.IsOn || builder.Environment.IsDevelopment();
builder.Services.AddSingleton(training);
builder.Services.AddSingleton(authOptions);
// Authenticator keys are protected with keys kept beside the app (Auth:DataProtectionKeysFolder).
builder.Services.AddDataProtection()
    .SetApplicationName("BloodBankLIS")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(
        builder.Environment.ContentRootPath,
        builder.Configuration.GetValue("Auth:DataProtectionKeysFolder", "dataprotection-keys")!)));
builder.Services.AddSingleton<BloodBankLIS.Application.Abstractions.ISecretProtector, DataProtectionSecretProtector>();
builder.Services.AddInfrastructure(connectionString, dbProvider);
var backupSection = builder.Configuration.GetSection("Backup");
var backupFolder = backupSection.GetValue<string>("Folder");
builder.Services.AddSingleton(new DatabaseBackupOptions(
    Path.IsPathRooted(backupFolder ?? "") ? backupFolder! : Path.Combine(builder.Environment.ContentRootPath, backupFolder ?? "backups"),
    backupSection.GetValue("KeepCount", 14),
    backupSection.GetValue("IntervalHours", 24),
    backupSection.GetValue("OverdueHours", 48)));
builder.Services.AddSingleton(new BloodBankLIS.Application.Reporting.DowntimePacketOptions(
    builder.Configuration.GetValue<string>("Downtime:PacketFolder") is { } packetFolder && !string.IsNullOrWhiteSpace(packetFolder) ? packetFolder.Trim() : null));
builder.Services.AddSingleton<IIccbbaExtractDirectory>(
    IccbbaExtractDirectory.FromConfiguration(builder.Configuration, builder.Environment.ContentRootPath));

builder.Services.AddBloodBankHealth();
builder.Services.AddHl7Interfaces();
builder.Services.AddAstmInterfaces();
builder.Services.AddPrinting();
builder.Services.AddSingleton<IInstalledPrinterCatalog, WindowsInstalledPrinterCatalog>();
builder.Services.AddSingleton<IRawSpooler, WindowsRawSpooler>();
builder.Services.AddSingleton<IPdfDocumentPrinter, WindowsPdfDocumentPrinter>();
builder.Services.AddSecurity();
builder.Services.AddHostedService<MllpListenerService>();
builder.Services.AddHostedService<MllpSenderService>();
builder.Services.AddHostedService<Hl7FileDropService>();
builder.Services.AddHostedService<AstmListenerService>();
builder.Services.AddHostedService<AstmClientService>();
builder.Services.AddHostedService<ExpiredSpecimenOrderSweepService>();
builder.Services.AddHostedService<ExpiredUnitSweepService>();
builder.Services.AddHostedService<AlertScanService>();
builder.Services.AddHostedService<ScheduledWorkService>();
builder.Services.AddHostedService<DatabaseBackupScheduleService>();

// Real environment descriptor for audit stamping (overrides the infrastructure default).
builder.Services.AddSingleton<IEnvironmentInfo>(
    new StaticEnvironmentInfo(builder.Environment.EnvironmentName, effectiveDevMode));

// Replace the default identity with the request-scoped, header-based resolver so audit
// metadata and authorization reflect the calling user (registered after AddInfrastructure
// so this registration wins). Falls back to the system account outside an HTTP request.
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<BloodBankLIS.Api.Approval.EndpointReplay>();
builder.Services.AddScoped<BloodBankLIS.Api.Approval.HeldChangeService>();
builder.Services.AddScoped<BloodBankLIS.Api.Interfaces.Hl7TestBench>();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ConcurrencyConflictExceptionHandler>();

var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
var allowAnyCors = builder.Configuration.GetValue("Cors:AllowAnyOrigin", false);
var corsGate = HttpSecurityHeaderPolicy.EvaluateCorsAllowAny(allowAnyCors, builder.Environment.IsDevelopment());
if (corsGate.Severity == RuleSeverity.HardStop)
{
    throw new InvalidOperationException(corsGate.Message);
}

if (allowAnyCors)
{
    builder.Services.AddCors(o => o.AddPolicy("BloodBank", p =>
        p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
}
else if (corsOrigins.Length > 0)
{
    builder.Services.AddCors(o => o.AddPolicy("BloodBank", p =>
        p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));
}

var app = builder.Build();

// First, so it also sees failures that the handlers below turn into responses.
app.UseMiddleware<RequestLogMiddleware>();

if (effectiveDevMode)
{
    app.Logger.LogWarning(
        "DEV MODE ENABLED: unauthenticated requests run as '{DevUser}' with full permissions. " +
        "This must never be used in a production environment.", devMode.UserName);
}

app.UseExceptionHandler(exceptionHandlerApp =>
{
    exceptionHandlerApp.Run(async context =>
    {
        var ex = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
        if (ex is BadHttpRequestException bad)
        {
            // The caller's request is at fault: say which field, never echo the value or internals.
            context.Response.StatusCode = bad.StatusCode;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new
            {
                title = BloodBankLIS.Application.Common.RequestReadError.Title,
                detail = BloodBankLIS.Application.Common.RequestReadError.Describe(bad),
                status = bad.StatusCode
            });
            return;
        }

        if (!app.Environment.IsDevelopment())
        {
            // Production: no exception detail leaves the server.
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new { title = "An unexpected error occurred.", status = 500 });
            return;
        }

        if (ex is Microsoft.Data.SqlClient.SqlException or Microsoft.Data.Sqlite.SqliteException)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new
            {
                title = "Database unavailable",
                detail = "The application could not use the database. In Development, SQLite is stored under %LOCALAPPDATA%\\BloodBankLIS\\bloodbank.dev.db. Stop the API and restart it so migrations can recreate an out-of-date file, or delete bloodbank.dev.db (and -wal/-shm) manually if the problem persists.",
                status = 503
            });
            return;
        }

        // Surface the deepest message — EF wraps SQLite/SQL errors as DbUpdateException
        // with the actionable detail on InnerException.
        var detail = ex?.InnerException?.Message ?? ex?.Message;
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(new
        {
            title = "An unexpected error occurred.",
            detail,
            status = 500
        });
    });
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.Logger.LogInformation(
        "Database provider: {Provider}. Connection: {Connection}",
        dbProvider,
        connectionString.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)
            ? connectionString
            : "(SQL Server — connection string hidden)");

    // Convenience for local development: apply migrations and seed demo data.
    if (app.Configuration.GetValue("Database:AutoMigrate", true))
    {
        await ApplyMigrationsAndSeedAsync(app, effectiveDevMode, dbProvider);
    }
}

if (!app.Environment.IsDevelopment()) await DatabaseVersionGuard.CheckAsync(app);

// The site calls this program over the server's own loopback address, which never leaves the computer.
app.UseWhen(http => http.Connection.RemoteIpAddress is not { } from || !System.Net.IPAddress.IsLoopback(from), outside => outside.UseHttpsRedirection());
app.UseMiddleware<SecurityHeadersMiddleware>();
if (allowAnyCors || corsOrigins.Length > 0)
    app.UseCors("BloodBank");
app.UseMiddleware<AuthSessionMiddleware>();
app.UseMiddleware<BloodBankLIS.Api.Approval.HeldChangeMiddleware>();
app.UseMiddleware<ChartAccessMiddleware>();

app.MapBloodBankHealth();
app.MapPatientEndpoints();
app.MapPatientWorkspaceEndpoints();
app.MapInventoryEndpoints();
app.MapModificationEndpoints();
app.MapReagentEndpoints();
app.MapEquipmentEndpoints();
app.MapStorageTemperatureEndpoints();
app.MapMinimumStockEndpoints();
app.MapUtilizationEndpoints();
app.MapAlertEndpoints();
app.MapWorkspaceEndpoints();
app.MapSupplierOrderEndpoints();
app.MapBackupEndpoints();
app.MapQualityEndpoints();
app.MapTeamworkEndpoints();
app.MapPatientCareEndpoints();
app.MapDeskEndpoints();
app.MapSupplyEndpoints();
app.MapQualitySystemEndpoints();
app.MapGovernanceEndpoints();
app.MapMfaEndpoints();
app.MapPbmEndpoints();
app.MapLookupEndpoints();
app.MapBloodOrderEndpoints();
app.MapFhirEndpoints();
app.MapIsbtEndpoints();
app.MapSpecimenEndpoints();
app.MapResultEndpoints();
app.MapTestWorklistEndpoints();
app.MapBenchEndpoints();
app.MapOperationsEndpoints();
app.MapImmunohematologyEndpoints();
app.MapAntibodyIdentificationEndpoints();
app.MapCompatibilityEndpoints();
app.MapIssuingEndpoints();
app.MapHl7Endpoints();
app.MapInstrumentEndpoints();
app.MapPrintEndpoints();
app.MapBillingEndpoints();
app.MapSignatureEndpoints();
app.MapReferenceEndpoints();
app.MapMeEndpoints();
app.MapAdminEndpoints();
app.MapAuditEndpoints();
app.MapComplianceEndpoints();
app.MapReportEndpoints();
app.MapFacilityClock();

app.Run();

static async Task ApplyMigrationsAndSeedAsync(WebApplication app, bool seedDevAdmin, string dbProvider)
{
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var context = scope.ServiceProvider.GetRequiredService<BloodBankDbContext>();

        if (string.Equals(dbProvider, DatabaseOptions.Sqlite, StringComparison.OrdinalIgnoreCase)
            && app.Environment.IsDevelopment())
        {
            await DevelopmentSqliteBootstrap.InitializeAsync(context, logger);
            logger.LogInformation(
                "SQLite path: {Path}",
                DatabaseOptions.ResolveConnectionString(app.Configuration, isDevelopment: true));
        }
        else
        {
            await context.Database.MigrateAsync();
            logger.LogInformation("Database migrated.");
        }

        await DatabaseSeeder.SeedAsync(context, seedDevAdmin);
        logger.LogInformation("Database seeded.");
        await FacilityClock.LoadAsync(context);
    }
    catch (Exception ex)
    {
        logger.LogError(
            ex,
            "Database migrate/seed failed. For SQLite dev, stop the API, delete %LOCALAPPDATA%\\BloodBankLIS\\bloodbank.dev.db (and -wal/-shm if present), then restart.");
        throw;
    }
}

// Exposed for integration/functional testing.
public partial class Program;
