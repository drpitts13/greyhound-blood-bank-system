using BloodBankLIS.Api.Approval;
using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Governance;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Configuration;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>Approval of clinical settings, and moving settings between systems.</summary>
public static class GovernanceEndpoints
{
    public static void MapGovernanceEndpoints(this WebApplication app)
    {
        var held = app.MapGroup("/api/admin/held-changes").WithTags("Admin: Change Approvals").RequireAuthenticatedUser().RequirePermission(PermissionCodes.AdminConfigView);
        held.MapGet("/", async (bool? decided, HeldChangeService service, CancellationToken ct) => Results.Ok(new { isOn = await service.IsOnAsync(ct), changes = await service.ListAsync(decided ?? false, ct) }));
        // Carrying out the change checks the permission that the change itself needs.
        held.MapPost("/{id:long}/approve", async (long id, ApproveChangeRequest request, HeldChangeService service, CancellationToken ct) => EndpointResults.From(await service.ApproveAsync(id, request, ct), x => new { x.Id }));
        held.MapPost("/{id:long}/close", async (long id, ReasonBody request, HeldChangeService service, CancellationToken ct) => EndpointResults.From(await service.CloseAsync(id, request.Reason, ct), x => new { x.Id }));

        var transfer = app.MapGroup("/api/admin/config-transfer").WithTags("Admin: Move Settings").RequireAuthenticatedUser().RequirePermission(PermissionCodes.AdminConfigView);
        transfer.MapGet("/export", async (ConfigurationTransferService service, CancellationToken ct) =>
        {
            var (name, bytes) = await service.ExportAsync(ct);
            return Results.File(bytes, "application/json", name);
        });
        transfer.MapPost("/compare", async (ImportConfigurationRequest request, ConfigurationTransferService service, CancellationToken ct) => EndpointResults.From(await service.CompareAsync(request.File, ct), x => x));
        // An import can touch every kind of setting, so it needs the permission for each of them.
        transfer.MapPost("/import", async (ImportConfigurationRequest request, ConfigurationTransferService service, CancellationToken ct) => EndpointResults.From(await service.ImportAsync(request, ct), x => new
            {
                x.From, x.ExportedBy, x.ExportedUtc, Count = x.Items.Count,
                Items = x.Items.Select(i => $"{i.Type} {i.Key}: " + (i.Kind == TransferKind.New ? "new" : string.Join("; ", i.Differences.Select(d => $"{d.Field} from {d.Before ?? "nothing"} to {d.After ?? "nothing"}"))))
            }))
            .WithMetadata(new HoldForApproval("Move settings"))
            .RequirePermission(PermissionCodes.AdminConfigEdit).RequirePermission(PermissionCodes.AdminConfigActivate).RequirePermission(PermissionCodes.AdminTestsManage).RequirePermission(PermissionCodes.AdminProductsManage);

        var setup = app.MapGroup("/api/admin/setup").WithTags("Admin: Setup").RequireAuthenticatedUser().RequirePermission(PermissionCodes.AdminConfigView);
        setup.MapGet("/", async (SetupService service, CancellationToken ct) => Results.Ok(await service.GetAsync(ct)));
        setup.MapPut("/{key}", async (string key, AnswerSetupRequest request, SetupService service, CancellationToken ct) => EndpointResults.From(await service.AnswerAsync(key, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.AdminConfigEdit);
        setup.MapPost("/{key}/clear", async (string key, SetupService service, CancellationToken ct) => EndpointResults.From(await service.ClearAsync(key, ct), x => new { cleared = x })).RequirePermission(PermissionCodes.AdminConfigEdit);

        var charts = app.MapGroup("/api/chart-access").WithTags("Audit").RequireAuthenticatedUser().RequirePermission(PermissionCodes.AdminAuditReview);
        charts.MapPost("/search", async (ChartAccessQuery q, ChartAccessService service, CancellationToken ct) => BadPeriod(q) ?? Results.Ok(await service.ListAsync(q.From, q.Through, q.Mrn, q.UserName, ct)));
        charts.MapPost("/pdf", async (ChartAccessQuery q, ChartAccessService service, CancellationToken ct) => BadPeriod(q) ?? Results.File(await service.PrintAsync(q.From, q.Through, q.Mrn, q.UserName, ct), "application/pdf", "chart-access.pdf"));

        var access = app.MapGroup("/api/admin/access-reviews").WithTags("Admin: Access Review").RequireAuthenticatedUser().RequirePermission(PermissionCodes.AdminUsersManage);
        access.MapGet("/", async (AccessReviewService service, CancellationToken ct) => Results.Ok(await service.GetAsync(ct)));
        access.MapPost("/", async (AccessReviewService service, CancellationToken ct) => EndpointResults.From(await service.StartAsync(ct), x => new { x.Id }));
        access.MapPut("/items/{id:long}", async (long id, DecideAccessRequest request, AccessReviewService service, CancellationToken ct) => EndpointResults.From(await service.DecideAsync(id, request, ct), x => new { x.Id }));
        access.MapPost("/{id:long}/finish", async (long id, FinishAccessReviewRequest request, AccessReviewService service, CancellationToken ct) => EndpointResults.From(await service.FinishAsync(id, request, ct), x => new { x.Id }));
        access.MapPost("/{id:long}/cancel", async (long id, ReasonBody request, AccessReviewService service, CancellationToken ct) => EndpointResults.From(await service.CancelAsync(id, request.Reason, ct), x => new { x.Id }));

        // For a monitoring tool. It names no patient, unit, or person.
        app.MapGet("/api/status", async (Infrastructure.Persistence.BloodBankDbContext db, CancellationToken ct) =>
        {
            var open = await db.Alerts.Where(a => a.ResolvedUtc == null && a.AcknowledgedUtc == null).GroupBy(a => a.Source).Select(g => new { source = g.Key, count = g.Count() }).ToListAsync(ct);
            var backup = DatabaseBackupRule.LastGoodUtc(await db.DatabaseBackups.AsNoTracking().ToListAsync(ct));
            return Results.Ok(new { version = typeof(GovernanceEndpoints).Assembly.GetName().Version?.ToString(3), databaseAnswers = true, lastGoodBackupUtc = backup, openAlerts = open });
        }).WithTags("Admin").RequireKeyOrPermission(AccessKeyRule.Status, PermissionCodes.AdminConfigView);
    }

    private static IResult? BadPeriod(ChartAccessQuery q) =>
        q.Through < q.From ? Results.BadRequest(new { error = "The last day is before the first day." })
        : q.Through.DayNumber - q.From.DayNumber > 366 ? Results.BadRequest(new { error = "Choose one year at most." }) : null;
}

/// <summary>Sent in the body, so a record number is never part of an address.</summary>
public sealed record ChartAccessQuery(DateOnly From, DateOnly Through, string? Mrn, string? UserName);
