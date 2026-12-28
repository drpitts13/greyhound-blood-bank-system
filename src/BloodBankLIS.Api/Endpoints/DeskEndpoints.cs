using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Desk;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>Downtime forms, holds, the preparation board, ward status, and override review.</summary>
public static class DeskEndpoints
{
    public static void MapDeskEndpoints(this WebApplication app)
    {
        var downtime = app.MapGroup("/api/downtime").WithTags("Desk").RequireAuthenticatedUser().RequireAnyPermission(PermissionCodes.IssueCreate, PermissionCodes.IssueReturn, PermissionCodes.TransfusionDocument, PermissionCodes.AuditRead);
        downtime.MapGet("/outages", async (DowntimeEntryService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        downtime.MapPost("/outages", async (OpenOutageRequest request, DowntimeEntryService service, CancellationToken ct) => EndpointResults.From(await service.SaveOutageAsync(null, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.IssueCreate);
        downtime.MapPut("/outages/{id:long}", async (long id, OpenOutageRequest request, DowntimeEntryService service, CancellationToken ct) => EndpointResults.From(await service.SaveOutageAsync(id, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.IssueCreate);
        downtime.MapPost("/outages/{id:long}/close", async (long id, CloseOutageRequest request, DowntimeEntryService service, CancellationToken ct) => EndpointResults.From(await service.CloseAsync(id, request.Comment, ct), x => new { x.Id })).RequirePermission(PermissionCodes.IssueCreate);
        downtime.MapGet("/outages/{id:long}/entries", async (long id, DowntimeEntryService service, CancellationToken ct) => Results.Ok(await service.EntriesAsync(id, ct)));
        // Saving needs only the right to work with downtime forms: filing asks for the right to issue, return, or document.
        downtime.MapPost("/outages/{id:long}/entries", async (long id, SaveDowntimeEntryRequest request, DowntimeEntryService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(id, null, request, ct), Map)).RequireAnyPermission(PermissionCodes.IssueCreate, PermissionCodes.IssueReturn, PermissionCodes.TransfusionDocument);
        downtime.MapPut("/outages/{id:long}/entries/{entryId:long}", async (long id, long entryId, SaveDowntimeEntryRequest request, DowntimeEntryService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(id, entryId, request, ct), Map)).RequireAnyPermission(PermissionCodes.IssueCreate, PermissionCodes.IssueReturn, PermissionCodes.TransfusionDocument);
        downtime.MapPost("/entries/{id:long}/file", async (long id, DowntimeEntryService service, CancellationToken ct) => EndpointResults.From(await service.FileAsync(id, ct), Map)).RequireAnyPermission(PermissionCodes.IssueCreate, PermissionCodes.IssueReturn, PermissionCodes.TransfusionDocument);
        downtime.MapPost("/entries/{id:long}/check", async (long id, DowntimeEntryService service, CancellationToken ct) => EndpointResults.From(await service.CheckAsync(id, ct), Map)).RequireAnyPermission(PermissionCodes.IssueCreate, PermissionCodes.AuditRead);
        downtime.MapPost("/entries/{id:long}/set-aside", async (long id, ReasonBody body, DowntimeEntryService service, CancellationToken ct) => EndpointResults.From(await service.SetAsideAsync(id, body.Reason, ct), Map)).RequirePermission(PermissionCodes.IssueCreate);

        var holds = app.MapGroup("/api/holds").WithTags("Desk").RequireAuthenticatedUser();
        holds.MapGet("/", async (HoldService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        holds.MapPost("/{id:long}/extend", async (long id, ExtendHoldRequest request, HoldService service, CancellationToken ct) => EndpointResults.From(await service.ExtendAsync(id, request.UntilUtc, ct), x => new { x.Id })).RequirePermission(PermissionCodes.CompatibilityAllocate);

        var board = app.MapGroup("/api/preparation").WithTags("Desk").RequireAuthenticatedUser();
        board.MapGet("/", async (PreparationService service, CancellationToken ct) => Results.Ok(await service.GetAsync(ct)));
        board.MapPost("/", async (RequestPreparationRequest request, PreparationService service, CancellationToken ct) => EndpointResults.From(await service.RequestAsync(request, ct), x => new { x.Id })).RequireAnyPermission(PermissionCodes.InventoryModify, PermissionCodes.CompatibilityAllocate, PermissionCodes.IssueCreate);
        board.MapPost("/{id:long}/start", async (long id, StartPreparationRequest request, PreparationService service, CancellationToken ct) => EndpointResults.From(await service.StartAsync(id, request.Minutes, ct), x => new { x.Id })).RequirePermission(PermissionCodes.InventoryModify);
        board.MapPost("/{id:long}/cancel", async (long id, ReasonBody body, PreparationService service, CancellationToken ct) => EndpointResults.From(await service.CancelAsync(id, body.Reason, ct), x => new { x.Id })).RequireAnyPermission(PermissionCodes.InventoryModify, PermissionCodes.CompatibilityAllocate, PermissionCodes.IssueCreate);

        app.MapGet("/api/ward-status", async (string? location, string? mrn, WardStatusService service, CancellationToken ct) => Results.Ok(await service.GetAsync(location, mrn, ct))).WithTags("Desk").RequireAuthenticatedUser();

        var reviews = app.MapGroup("/api/override-reviews").WithTags("Desk").RequireAuthenticatedUser().RequirePermission(PermissionCodes.OverrideApprove);
        reviews.MapGet("/", async (bool reviewed, DateTime from, DateTime to, OverrideSignOffService service, CancellationToken ct) => Results.Ok(await service.ListAsync(reviewed, from.ToUniversalTime(), to.ToUniversalTime(), ct)));
        reviews.MapPost("/", async (ReviewOverridesRequest request, OverrideSignOffService service, CancellationToken ct) => EndpointResults.From(await service.ReviewAsync(request, ct), x => x));
    }

    private static object Map(Domain.Entities.DowntimeEntry e) => new { e.Id, e.Status, e.Problem };
}
