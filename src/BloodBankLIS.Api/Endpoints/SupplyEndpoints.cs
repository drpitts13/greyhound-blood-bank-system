using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Supply;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>Shelves, short-dated units, purchasing, supplies, temperature files, and the run log.</summary>
public static class SupplyEndpoints
{
    public static void MapSupplyEndpoints(this WebApplication app)
    {
        var shelves = app.MapGroup("/api/shelves").WithTags("Supply").RequireAuthenticatedUser();
        shelves.MapGet("/", async (ShelfService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        shelves.MapPost("/", async (SaveShelfRequest request, ShelfService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(null, request, ct), x => new { x.Id })).RequireAnyPermission(PermissionCodes.AdminConfigEdit, PermissionCodes.InventoryTransfer);
        shelves.MapPut("/{id:long}", async (long id, SaveShelfRequest request, ShelfService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(id, request, ct), x => new { x.Id })).RequireAnyPermission(PermissionCodes.AdminConfigEdit, PermissionCodes.InventoryTransfer);
        shelves.MapPost("/{id:long}/units", async (long id, PutAwayRequest request, ShelfService service, CancellationToken ct) => EndpointResults.From(await service.PutAwayAsync(id, request.Unit, ct), x => x)).RequirePermission(PermissionCodes.InventoryTransfer);
        shelves.MapPost("/labels", async (long[] ids, ShelfService service, CancellationToken ct) => await service.LabelsAsync(ids, ct) is { } pdf ? Results.File(pdf, "application/pdf", "shelf-labels.pdf") : Results.NotFound()).RequirePermission(PermissionCodes.PrintLabel);

        var offers = app.MapGroup("/api/short-dated").WithTags("Supply").RequireAuthenticatedUser();
        offers.MapGet("/", async (int days, UnitOfferService service, CancellationToken ct) => Results.Ok(await service.ListAsync(days, ct)));
        offers.MapPost("/offers", async (OfferUnitsRequest request, UnitOfferService service, CancellationToken ct) => EndpointResults.From(await service.OfferAsync(request, ct), x => x)).RequirePermission(PermissionCodes.InventoryTransfer);
        offers.MapPost("/offers/{id:long}/answer", async (long id, AnswerOfferRequest request, UnitOfferService service, CancellationToken ct) => EndpointResults.From(await service.AnswerAsync(id, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.InventoryTransfer);
        offers.MapPost("/offers/{id:long}/ship", async (long id, ShipOfferRequest request, UnitOfferService service, CancellationToken ct) => EndpointResults.From(await service.ShipAsync(id, request.LocationId, ct), x => new { x.Id })).RequirePermission(PermissionCodes.InventoryTransfer);

        var discrepancies = app.MapGroup("/api/delivery-discrepancies").WithTags("Supply").RequireAuthenticatedUser().RequireAnyPermission(PermissionCodes.InventoryReceive, PermissionCodes.ReportRun);
        discrepancies.MapGet("/", async (DeliveryDiscrepancyService service, CancellationToken ct) => Results.Ok(await service.GetAsync(ct)));
        discrepancies.MapGet("/scorecard", async (DateOnly from, DateOnly to, DeliveryDiscrepancyService service, CancellationToken ct) => Results.Ok(await service.ScorecardAsync(from, to, ct)));
        discrepancies.MapPost("/", async (RecordDiscrepancyRequest request, DeliveryDiscrepancyService service, CancellationToken ct) => EndpointResults.From(await service.RecordAsync(request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.InventoryReceive);
        discrepancies.MapPost("/{id:long}/claim", async (long id, ClaimCreditRequest request, DeliveryDiscrepancyService service, CancellationToken ct) => EndpointResults.From(await service.ClaimAsync(id, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.InventoryReceive);
        discrepancies.MapPost("/{id:long}/settle", async (long id, SettleClaimRequest request, DeliveryDiscrepancyService service, CancellationToken ct) => EndpointResults.From(await service.SettleAsync(id, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.InventoryReceive);

        var standing = app.MapGroup("/api/standing-orders").WithTags("Supply").RequireAuthenticatedUser();
        standing.MapGet("/", async (StandingOrderService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        standing.MapPost("/", async (SaveStandingOrderRequest request, StandingOrderService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(null, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.InventoryReceive);
        standing.MapPut("/{id:long}", async (long id, SaveStandingOrderRequest request, StandingOrderService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(id, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.InventoryReceive);

        var costs = app.MapGroup("/api/product-costs").WithTags("Supply").RequireAuthenticatedUser().RequireAnyPermission(PermissionCodes.ReportRun, PermissionCodes.AdminProductsManage);
        costs.MapGet("/", async (ProductCostService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        costs.MapGet("/report", async (DateOnly from, DateOnly to, ProductCostService service, CancellationToken ct) => Results.Ok(await service.ReportAsync(from, to, ct)));
        costs.MapPost("/", async (SaveProductCostRequest request, ProductCostService service, CancellationToken ct) => EndpointResults.From(await service.AddAsync(request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.AdminProductsManage);
        costs.MapPost("/{id:long}/void", async (long id, ProductCostService service, CancellationToken ct) => EndpointResults.From(await service.VoidAsync(id, ct), x => new { x.Id })).RequirePermission(PermissionCodes.AdminProductsManage);

        var supplies = app.MapGroup("/api/supplies").WithTags("Supply").RequireAuthenticatedUser();
        supplies.MapGet("/", async (SupplyService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        supplies.MapGet("/lots/{id:long}/moves", async (long id, SupplyService service, CancellationToken ct) => Results.Ok(await service.MovesAsync(id, ct)));
        supplies.MapPost("/", async (SaveSupplyItemRequest request, SupplyService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(null, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.InventoryReceive);
        supplies.MapPut("/{id:long}", async (long id, SaveSupplyItemRequest request, SupplyService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(id, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.InventoryReceive);
        supplies.MapPost("/{id:long}/lots", async (long id, ReceiveSupplyRequest request, SupplyService service, CancellationToken ct) => EndpointResults.From(await service.ReceiveAsync(id, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.InventoryReceive);
        supplies.MapPost("/lots/{id:long}/moves", async (long id, MoveSupplyRequest request, SupplyService service, CancellationToken ct) => EndpointResults.From(await service.MoveAsync(id, request, ct), x => new { x.Id })).RequireAnyPermission(PermissionCodes.InventoryReceive, PermissionCodes.InventoryModify, PermissionCodes.ResultEnter);
        supplies.MapPost("/lots/{id:long}/hold", async (long id, ReasonBody body, SupplyService service, CancellationToken ct) => EndpointResults.From(await service.HoldAsync(id, body.Reason, ct), x => new { x.Id })).RequirePermission(PermissionCodes.InventoryRelease);

        var files = app.MapGroup("/api/temperature-files").WithTags("Supply").RequireAuthenticatedUser().RequirePermission(PermissionCodes.InventoryReceive);
        files.MapGet("/", async (TemperatureImportService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        files.MapPost("/preview", async (TemperatureFileRequest request, TemperatureImportService service, CancellationToken ct) => EndpointResults.From(await service.PreviewAsync(request, ct), x => x));
        files.MapPost("/", async (TemperatureFileRequest request, TemperatureImportService service, CancellationToken ct) => EndpointResults.From(await service.ImportAsync(request, ct), x => x));

        var runs = app.MapGroup("/api/modification-runs").WithTags("Supply").RequireAuthenticatedUser();
        runs.MapGet("/", async (DateOnly from, DateOnly to, ModificationRunService service, CancellationToken ct) => Results.Ok(await service.ListAsync(from, to, ct)));
        runs.MapPost("/", async (RecordRunRequest request, ModificationRunService service, CancellationToken ct) => EndpointResults.From(await service.RecordAsync(request, ct), x => x)).RequirePermission(PermissionCodes.InventoryModify);
    }
}
