using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Billing;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.Issuing;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>Massive transfusion, pickups, coolers, vital signs, batch unit actions, counts, forecasts, recall lists, and derivatives.</summary>
public static class OperationsEndpoints
{
    public static void MapOperationsEndpoints(this WebApplication app)
    {
        var mtp = app.MapGroup("/api/mtp").WithTags("Operations").RequireAuthenticatedUser();
        mtp.MapGet("/events", async (bool? ended, MassiveTransfusionService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ended ?? false, ct)));
        mtp.MapPost("/events", async (StartMtpRequest request, MassiveTransfusionService service, CancellationToken ct) =>
            EndpointResults.From(await service.StartAsync(request, ct), e => new { e.Id })).RequirePermission(PermissionCodes.IssueCreate);
        mtp.MapPost("/events/{id:long}/packs/{packId:long}", async (long id, long packId, MassiveTransfusionService service, CancellationToken ct) =>
            EndpointResults.From(await service.RequestPackAsync(id, packId, ct), r => new { r.Id })).RequirePermission(PermissionCodes.IssueCreate);
        mtp.MapPost("/events/{id:long}/end", async (long id, VoidRequest request, MassiveTransfusionService service, CancellationToken ct) =>
            EndpointResults.From(await service.EndAsync(id, request.Reason, ct), e => new { e.Id })).RequirePermission(PermissionCodes.IssueCreate);
        mtp.MapPost("/rounds/{id:long}/ready", async (long id, MassiveTransfusionService service, CancellationToken ct) =>
            EndpointResults.From(await service.AdvanceAsync(id, sent: false, ct), r => new { r.Id })).RequirePermission(PermissionCodes.IssueCreate);
        mtp.MapPost("/rounds/{id:long}/sent", async (long id, MassiveTransfusionService service, CancellationToken ct) =>
            EndpointResults.From(await service.AdvanceAsync(id, sent: true, ct), r => new { r.Id })).RequirePermission(PermissionCodes.IssueCreate);
        mtp.MapPost("/rounds/{id:long}/cancel", async (long id, VoidRequest request, MassiveTransfusionService service, CancellationToken ct) =>
            EndpointResults.From(await service.CancelPackAsync(id, request.Reason, ct), r => new { r.Id })).RequirePermission(PermissionCodes.IssueCreate);
        mtp.MapGet("/packs", async (MassiveTransfusionService service, CancellationToken ct) => Results.Ok(await service.ListPacksAsync(ct)));
        mtp.MapPost("/packs", async (SaveMtpRoundPackRequest request, MassiveTransfusionService service, CancellationToken ct) =>
            EndpointResults.From(await service.SavePackAsync(null, request, ct), p => new { p.Id })).RequirePermission(PermissionCodes.AdminProductsManage);
        mtp.MapPut("/packs/{id:long}", async (long id, SaveMtpRoundPackRequest request, MassiveTransfusionService service, CancellationToken ct) =>
            EndpointResults.From(await service.SavePackAsync(id, request, ct), p => new { p.Id })).RequirePermission(PermissionCodes.AdminProductsManage);

        var pickups = app.MapGroup("/api/pickups").WithTags("Operations").RequireAuthenticatedUser();
        pickups.MapGet("/", async (bool? closed, PickupRequestService service, CancellationToken ct) => Results.Ok(await service.ListAsync(closed ?? false, ct)));
        pickups.MapPost("/", async (CreatePickupRequest request, PickupRequestService service, CancellationToken ct) =>
            EndpointResults.From(await service.CreateAsync(request, ct), r => new { r.Id })).RequireAnyPermission(PermissionCodes.IssueCreate, PermissionCodes.TransfusionDocument, PermissionCodes.PatientWrite);
        pickups.MapPost("/{id:long}/{status}", async (long id, PickupStatus status, VoidRequest request, PickupRequestService service, CancellationToken ct) =>
            EndpointResults.From(await service.MoveAsync(id, status, request.Reason, ct), r => new { r.Id })).RequirePermission(PermissionCodes.IssueCreate);

        var coolers = app.MapGroup("/api/coolers").WithTags("Operations").RequireAuthenticatedUser();
        coolers.MapGet("/", async (CoolerService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        coolers.MapGet("/trips", async (CoolerService service, CancellationToken ct) => Results.Ok(await service.HistoryAsync(ct)));
        coolers.MapPost("/", async (SaveCoolerRequest request, CoolerService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveAsync(null, request, ct), c => new { c.Id })).RequirePermission(PermissionCodes.AdminConfigEdit);
        coolers.MapPut("/{id:long}", async (long id, SaveCoolerRequest request, CoolerService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveAsync(id, request, ct), c => new { c.Id })).RequirePermission(PermissionCodes.AdminConfigEdit);
        coolers.MapPost("/{id:long}/send", async (long id, SendCoolerRequest request, CoolerService service, CancellationToken ct) =>
            EndpointResults.From(await service.SendAsync(id, request, ct), t => new { t.Id })).RequirePermission(PermissionCodes.IssueCreate);
        coolers.MapPost("/trips/{id:long}/return", async (long id, ReturnCoolerRequest request, CoolerService service, CancellationToken ct) =>
            EndpointResults.From(await service.ReturnAsync(id, request, ct), t => new { t.Id })).RequireAnyPermission(PermissionCodes.IssueCreate, PermissionCodes.IssueReturn);

        var vitals = app.MapGroup("/api/issues/{issueId:long}/vitals").WithTags("Operations").RequireAuthenticatedUser();
        vitals.MapGet("/", async (long issueId, TransfusionVitalsService service, CancellationToken ct) => Results.Ok(await service.ListAsync(issueId, ct)));
        vitals.MapPost("/", async (long issueId, RecordVitalsRequest request, TransfusionVitalsService service, CancellationToken ct) =>
            EndpointResults.From(await service.RecordAsync(issueId, request, ct), v => new { v.Id })).RequirePermission(PermissionCodes.TransfusionDocument);
        vitals.MapPost("/{id:long}/void", async (long issueId, long id, VoidRequest request, TransfusionVitalsService service, CancellationToken ct) =>
            EndpointResults.From(await service.VoidAsync(issueId, id, request.Reason, ct), v => new { v.Id })).RequirePermission(PermissionCodes.TransfusionDocument);

        // Each unit goes through the same issue gate as the single-unit form, in its own scope. A unit
        // that needs an override is refused here, because an override is signed for one unit at a time.
        app.MapPost("/api/issues/batch", async (IReadOnlyList<IssueUnitRequest> requests, IServiceScopeFactory scopes, CancellationToken ct) =>
        {
            if (requests is not { Count: > 0 and <= 20 }) return Results.BadRequest(new { error = "Issue between 1 and 20 units." });
            if (requests.Any(IssuingEndpoints.IsOverrideAttempt)) return Results.BadRequest(new { error = "Emergency, massive transfusion, and override issues are signed one unit at a time. Use the issue form." });
            if (requests.Select(r => r.PatientId).Distinct().Count() > 1) return Results.BadRequest(new { error = "Issue to one patient at a time." });
            if (requests.Select(r => r.BloodUnitId).Distinct().Count() != requests.Count) return Results.BadRequest(new { error = "A unit is listed twice." });
            var outcomes = new List<BatchItemResult>();
            foreach (var request in requests)
            {
                outcomes.Add(await BenchEndpoints.RunAsync(scopes, request.BloodUnitId, async services =>
                {
                    var issued = await services.GetRequiredService<IssuingService>().IssueUnitAsync(request, ct);
                    if (issued.Succeeded) await services.GetRequiredService<BillingService>().CaptureForIssueAsync(issued.Value!.Id, ct);
                    return BenchEndpoints.ToItem(request.BloodUnitId, issued, "Issued");
                }));
            }

            return Results.Ok(outcomes);
        }).WithTags("Operations").RequirePermission(PermissionCodes.IssueCreate);

        // One route for each action, so each needs the same permission as on the unit's own page.
        app.MapPost("/api/inventory/units/batch/transfer", (BatchTransferRequest request, IServiceScopeFactory scopes, CancellationToken ct) =>
            ForUnitsAsync(request.UnitIds, scopes, (inventory, id) => inventory.TransferAsync(id, request.LocationId, request.Reason, ct))).WithTags("Operations").RequirePermission(PermissionCodes.InventoryTransfer);
        app.MapPost("/api/inventory/units/batch/quarantine", (BatchQuarantineRequest request, IServiceScopeFactory scopes, CancellationToken ct) =>
            ForUnitsAsync(request.UnitIds, scopes, (inventory, id) => inventory.QuarantineAsync(id, request.ReasonCode, request.Notes, ct))).WithTags("Operations").RequirePermission(PermissionCodes.InventoryRelease);
        app.MapPost("/api/inventory/units/batch/discard", (BatchDiscardRequest request, IServiceScopeFactory scopes, CancellationToken ct) =>
            ForUnitsAsync(request.UnitIds, scopes, (inventory, id) => inventory.DiscardAsync(id, new DiscardUnitCommand(request.ReasonCode, request.Comment, request.SecondVerifier), ct))).WithTags("Operations").RequirePermission(PermissionCodes.InventoryDiscard);

        app.MapPost("/api/inventory/find", async (FindUnitsRequest request, UnitFinderService service, CancellationToken ct) =>
            EndpointResults.From(await service.FindAsync(request, ct), r => r)).WithTags("Operations").RequireAuthenticatedUser();
        app.MapGet("/api/inventory/find/choices", async (UnitFinderService service, CancellationToken ct) => Results.Ok(await service.ChoicesAsync(ct))).WithTags("Operations").RequireAuthenticatedUser();
        app.MapGet("/api/stock-par/forecast", async (int? days, int? cover, ParForecastService service, CancellationToken ct) =>
            EndpointResults.From(await service.ForecastAsync(days, cover, ct), r => r)).WithTags("Operations").RequireAuthenticatedUser();

        var counts = app.MapGroup("/api/inventory-counts").WithTags("Operations").RequireAuthenticatedUser();
        counts.MapGet("/", async (InventoryCountService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        counts.MapGet("/{id:long}", async (long id, InventoryCountService service, CancellationToken ct) => await service.GetAsync(id, ct) is { } count ? Results.Ok(count) : Results.NotFound());
        counts.MapPost("/", async (StartCountRequest request, InventoryCountService service, CancellationToken ct) =>
            EndpointResults.From(await service.StartAsync(request, ct), c => new CreatedId(c.Id))).RequirePermission(PermissionCodes.InventoryTransfer);
        counts.MapPost("/{id:long}/scans", async (long id, VoidRequest request, InventoryCountService service, CancellationToken ct) =>
            EndpointResults.From(await service.ScanAsync(id, request.Reason, ct), r => r)).RequirePermission(PermissionCodes.InventoryTransfer);
        counts.MapPost("/{id:long}/close", async (long id, VoidRequest request, InventoryCountService service, CancellationToken ct) =>
            EndpointResults.From(await service.CloseAsync(id, request.Reason, ct), c => new { c.Id })).RequirePermission(PermissionCodes.InventoryTransfer);

        app.MapPost("/api/lookback-list/check", async (DonationListRequest request, DonationListService service, CancellationToken ct) =>
            EndpointResults.From(await service.RunAsync(request, recall: false, ct), r => r)).WithTags("Operations").RequirePermission(PermissionCodes.LookbackManage);
        app.MapPost("/api/lookback-list/recall", async (DonationListRequest request, DonationListService service, CancellationToken ct) =>
            EndpointResults.From(await service.RunAsync(request, recall: true, ct), r => r)).WithTags("Operations").RequirePermission(PermissionCodes.LookbackManage);

        var derivatives = app.MapGroup("/api/derivatives").WithTags("Operations").RequireAuthenticatedUser();
        derivatives.MapGet("/", async (bool? includeInactive, DerivativeService service, CancellationToken ct) => Results.Ok(await service.ListAsync(includeInactive ?? false, ct)));
        derivatives.MapGet("/lots", async (string? number, DerivativeService service, CancellationToken ct) => Results.Ok(await service.FindLotsAsync(number, ct)));
        derivatives.MapGet("/lots/{id:long}", async (long id, DerivativeService service, CancellationToken ct) => await service.GetLotAsync(id, ct) is { } lot ? Results.Ok(lot) : Results.NotFound());
        derivatives.MapPost("/products", async (SaveDerivativeProductRequest request, DerivativeService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveProductAsync(null, request, ct), p => new { p.Id })).RequirePermission(PermissionCodes.AdminProductsManage);
        derivatives.MapPut("/products/{id:long}", async (long id, SaveDerivativeProductRequest request, DerivativeService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveProductAsync(id, request, ct), p => new { p.Id })).RequirePermission(PermissionCodes.AdminProductsManage);
        derivatives.MapPost("/receive", async (ReceiveDerivativeRequest request, DerivativeService service, CancellationToken ct) =>
            EndpointResults.From(await service.ReceiveAsync(request, ct), l => new { l.Id })).RequirePermission(PermissionCodes.InventoryReceive);
        derivatives.MapPost("/dispense", async (DispenseDerivativeRequest request, DerivativeService service, CancellationToken ct) =>
            EndpointResults.From(await service.DispenseAsync(request, ct), l => new { l.Id })).RequirePermission(PermissionCodes.IssueCreate);
        derivatives.MapPost("/dispenses/{id:long}/return", async (long id, ReturnDerivativeBody request, DerivativeService service, CancellationToken ct) =>
            EndpointResults.From(await service.ReturnAsync(id, request.Quantity, request.Reason, ct), l => new { l.Id })).RequirePermission(PermissionCodes.IssueReturn);
        derivatives.MapPost("/lots/{id:long}/stock", async (long id, DerivativeStockRequest request, DerivativeService service, CancellationToken ct) =>
            EndpointResults.From(await service.AdjustAsync(id, request, ct), l => new { l.Id })).RequirePermission(PermissionCodes.InventoryDiscard);
        derivatives.MapPost("/lots/{id:long}/hold", async (long id, VoidRequest request, DerivativeService service, CancellationToken ct) =>
            EndpointResults.From(await service.HoldAsync(id, request.Reason, ct), l => new { l.Id })).RequirePermission(PermissionCodes.InventoryRelease);
    }

    private static async Task<IResult> ForUnitsAsync(IReadOnlyList<long>? unitIds, IServiceScopeFactory scopes, Func<InventoryService, long, Task<InventoryActionResult>> act)
    {
        var ids = (unitIds ?? []).Distinct().ToList();
        if (ids.Count is 0 or > 200) return Results.BadRequest(new { error = "Choose between 1 and 200 units." });
        var outcomes = new List<BatchItemResult>();
        foreach (var id in ids)
        {
            outcomes.Add(await BenchEndpoints.RunAsync(scopes, id, async services =>
            {
                var done = await act(services.GetRequiredService<InventoryService>(), id);
                return new BatchItemResult(id, done.Succeeded, done.Succeeded
                    ? "Done"
                    : done.Error ?? string.Join(" ", done.Evaluation?.HardStops.Concat(done.Evaluation.Warnings).Select(r => r.Message) ?? ["Not done."]));
            }));
        }

        return Results.Ok(outcomes);
    }
}
