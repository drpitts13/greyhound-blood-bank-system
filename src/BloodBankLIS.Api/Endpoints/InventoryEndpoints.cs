using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Billing;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.Issuing;
using BloodBankLIS.Application.PatientWorkspace;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Api.Endpoints;

public sealed record TransferUnitRequest(long ToLocationId, string? Reason);

public sealed record DiscardUnitRequest(string Reason, string? SecondVerifier = null);

public sealed record DiscardCodedUnitRequest(string ReasonCode, string? Comment = null, string? SecondVerifier = null);

public static class InventoryEndpoints
{
    public static void MapInventoryEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/inventory").WithTags("Inventory").RequireAuthenticatedUser();

        // Search with optional filters.
        group.MapGet("/units", async (
            string? unitNumber,
            UnitStatus? status,
            AboGroup? abo,
            RhType? rh,
            long? productTypeId,
            long? locationId,
            DateTime? expiringBeforeUtc,
            UnitStatus[]? statuses,
            bool? excludeIssuedAndTransfused,
            string[]? antigenNegative,
            InventoryService service,
            CancellationToken ct) =>
        {
            var criteria = new InventorySearchCriteria(
                unitNumber, status, abo, rh, productTypeId, locationId, expiringBeforeUtc, statuses,
                excludeIssuedAndTransfused == true, antigenNegative);
            var units = await service.SearchAsync(criteria, ct);
            // Pass 157: who each unit is reserved for, when an open reservation holds it.
            var reserved = await service.ReservedPatientsAsync(units.Select(u => u.Id).ToList(), ct);
            var thawed = await service.ThawedUnitIdsAsync(units, ct);
            return Results.Ok(units.Select(u => BloodUnitDto.From(u).WithReservation(
                reserved.TryGetValue(u.Id, out var who) ? who : null) with { Thawed = thawed.Contains(u.Id) }));
        });

        // The same search, one page at a time, for the inventory screen.
        group.MapGet("/units/page", async (
            string? unitNumber,
            UnitStatus? status,
            AboGroup? abo,
            RhType? rh,
            long? productTypeId,
            long? locationId,
            DateTime? expiringBeforeUtc,
            UnitStatus[]? statuses,
            bool? excludeIssuedAndTransfused,
            int? skip,
            int? take,
            InventoryService service,
            CancellationToken ct) =>
        {
            var criteria = new InventorySearchCriteria(
                unitNumber, status, abo, rh, productTypeId, locationId, expiringBeforeUtc, statuses,
                excludeIssuedAndTransfused == true);
            return Results.Ok(await service.SearchPageAsync(criteria, skip, take, ct));
        });

        group.MapGet("/units/expected", async (InventoryService service, CancellationToken ct) =>
            Results.Ok(await service.ListExpectedAsync(ct)))
            .RequirePermission(PermissionCodes.InventoryReceive);

        group.MapGet("/units/near-expiry", async (InventoryService service, CancellationToken ct) =>
            Results.Ok(await service.ListNearExpiryAsync(ct)));

        group.MapGet("/units/quarantine", async (InventoryService service, CancellationToken ct) =>
            Results.Ok(await service.ListQuarantineAsync(ct)));

        group.MapGet("/units/discrepancy", async (InventoryService service, CancellationToken ct) =>
            Results.Ok(await service.ListDiscrepancyAsync(ct)))
            .RequirePermission(PermissionCodes.InventoryRelease);

        group.MapGet("/units/on-hold", async (InventoryService service, CancellationToken ct) =>
            Results.Ok(await service.ListOnHoldAsync(ct)))
            .RequirePermission(PermissionCodes.InventoryRelease);

        // Cycle 688: recalled units not yet pulled.
        group.MapGet("/units/recalled", async (InventoryService service, CancellationToken ct) =>
            Results.Ok(await service.ListRecalledAsync(ct)));

        group.MapGet("/units/{id:long}", async (long id, InventoryService service, CancellationToken ct) =>
        {
            var unit = await service.GetChartAsync(id, ct);
            return unit is null ? Results.NotFound() : Results.Ok(unit);
        });

        group.MapGet("/units/{id:long}/allocatable-orders", async (
            long id,
            PatientAllocationService allocations,
            CancellationToken ct) =>
            Results.Ok(await allocations.ListAllocatableOrdersForUnitAsync(id, ct)))
            .RequirePermission(PermissionCodes.CompatibilityAllocate);

        group.MapGet("/units/{id:long}/history", async (long id, InventoryService service, CancellationToken ct) =>
        {
            var history = await service.GetHistoryAsync(id, ct);
            return Results.Ok(history.Select(InventoryStatusHistoryDto.From));
        });

        group.MapGet("/units/{id:long}/activity", async (long id, UnitActivityService activity, CancellationToken ct) =>
            Results.Ok(await activity.ListAsync(id, ct)));

        group.MapPost("/units/{id:long}/change-status", async (
            long id,
            ReturnUnitRequest request,
            IssuingService issuing,
            BillingService billing,
            CancellationToken ct) =>
        {
            var result = await issuing.ReturnUnitForBloodUnitAsync(id, request, ct);
            result = await IssuingEndpoints.WithReturnChargesAsync(billing, result, request.Reason, ct);
            return EndpointResults.FromEvaluation(result, ReturnDto.From);
        }).RequirePermission(PermissionCodes.IssueReturn);

        group.MapGet("/units/{id:long}/blood-attributes", async (long id, InventoryService service, BloodBankDbContext context, CancellationToken ct) =>
        {
            var attrs = await service.GetBloodAttributesAsync(id, ct);
            var defs = await context.BloodAttributeDefinitions.AsNoTracking().ToDictionaryAsync(d => d.Id, ct);
            return Results.Ok(attrs
                .Where(a => defs.ContainsKey(a.BloodAttributeDefinitionId))
                .Select(a =>
                {
                    var d = defs[a.BloodAttributeDefinitionId];
                    return UnitBloodAttributeDto.From(a, d.Code, d.Name, d.AntibodyName);
                }));
        });

        group.MapPost("/units/{id:long}/blood-attributes", async (long id, SaveUnitBloodAttributeRequest request, InventoryService service, BloodBankDbContext context, CancellationToken ct) =>
        {
            var result = await service.SaveBloodAttributeAsync(id, request, ct);
            if (!result.Succeeded || result.Value is null)
            {
                return EndpointResults.From(result, a => a);
            }

            var def = await context.BloodAttributeDefinitions.AsNoTracking()
                .FirstAsync(d => d.Id == result.Value.BloodAttributeDefinitionId, ct);
            return EndpointResults.Created(result, a => ($"/api/inventory/units/{id}/blood-attributes/{a.Id}", (object)UnitBloodAttributeDto.From(a, def.Code, def.Name, def.AntibodyName)));
        }).RequirePermission(PermissionCodes.InventoryReceive);

        // Tests recorded on the unit after it arrived (CMV, HbS); the latest per test is the unit's result.
        group.MapGet("/units/{id:long}/special-tests", async (long id, UnitSpecialTestService service, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(id, ct)));

        group.MapPost("/units/{id:long}/special-tests", async (long id, RecordUnitSpecialTestRequest request, UnitSpecialTestService service, CancellationToken ct) =>
            EndpointResults.From(await service.RecordAsync(id, request, ct), t => t))
            .RequirePermission(PermissionCodes.InventoryReceive);

        group.MapGet("/deliveries/open", async (DeliveryService deliveries, CancellationToken ct) =>
            Results.Ok(await deliveries.ListOpenAsync(ct)));

        group.MapGet("/deliveries/{id:long}", async (long id, DeliveryService deliveries, CancellationToken ct) =>
        {
            var delivery = await deliveries.GetAsync(id, ct);
            return delivery is null ? Results.NotFound() : Results.Ok(delivery);
        });

        group.MapPost("/deliveries", async (CreateDeliveryRequest request, DeliveryService deliveries, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await deliveries.CreateAsync(request, ct), d => d))
            .RequirePermission(PermissionCodes.InventoryReceive);

        group.MapPut("/deliveries/{id:long}", async (long id, UpdateDeliveryRequest request, DeliveryService deliveries, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await deliveries.UpdateAsync(id, request, ct), d => d))
            .RequirePermission(PermissionCodes.InventoryReceive);

        group.MapPost("/deliveries/{id:long}/complete", async (long id, CompleteDeliveryRequest? request, DeliveryService deliveries, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await deliveries.CompleteAsync(id, request ?? new CompleteDeliveryRequest(), ct), d => d))
            .RequirePermission(PermissionCodes.InventoryReceive);

        // Intake: new units land in Quarantine.
        group.MapPost("/units", async (ReceiveUnitRequest request, InventoryService service, CancellationToken ct) =>
        {
            var result = await service.ReceiveUnitAsync(request, ct);
            return result.Succeeded
                ? Results.Created($"/api/inventory/units/{result.Unit!.Id}", BloodUnitDto.From(result.Unit))
                : ToFailure(result);
        }).RequirePermission(PermissionCodes.InventoryReceive);

        group.MapPost("/units/expected", async (ReceiveUnitRequest request, InventoryService service, CancellationToken ct) =>
        {
            var result = await service.ExpectUnitAsync(request, ct);
            return result.Succeeded
                ? Results.Created($"/api/inventory/units/{result.Unit!.Id}", BloodUnitDto.From(result.Unit))
                : ToFailure(result);
        }).RequirePermission(PermissionCodes.InventoryReceive);

        group.MapPost("/units/{id:long}/receive-expected", async (long id, ReceiveExpectedUnitRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.ReceiveExpectedUnitAsync(id, request, ct)))
            .RequirePermission(PermissionCodes.InventoryReceive);

        group.MapPost("/units/{id:long}/cancel-expected", async (long id, CancelExpectedUnitRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.CancelExpectedUnitAsync(id, request.Reason, ct)))
            .RequirePermission(PermissionCodes.InventoryReceive);

        group.MapPost("/units/{id:long}/release", async (long id, ReleaseFromQuarantineRequest? request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.ReleaseFromQuarantineAsync(id, request?.SecondVerifier, request?.ScannedUnitNumber, ct)))
            .RequirePermission(PermissionCodes.InventoryRelease);

        group.MapPost("/units/{id:long}/quarantine", async (long id, QuarantineUnitRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.QuarantineAsync(id, request.ReasonCode, request.Notes, ct)))
            .RequirePermission(PermissionCodes.InventoryRelease);

        group.MapPost("/units/{id:long}/hold", async (long id, DiscardUnitRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.HoldAsync(id, request.Reason, ct)))
            .RequirePermission(PermissionCodes.InventoryRelease);

        group.MapPost("/units/{id:long}/release-hold", async (long id, DiscardUnitRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.ReleaseFromHoldAsync(id, request.Reason, ct)))
            .RequirePermission(PermissionCodes.InventoryRelease);

        group.MapPost("/units/{id:long}/missing", async (long id, DiscardUnitRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.MarkMissingAsync(id, request.Reason, ct)))
            .RequirePermission(PermissionCodes.InventoryRelease);

        group.MapPost("/units/{id:long}/locate", async (long id, DiscardUnitRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.LocateMissingAsync(id, request.Reason, ct)))
            .RequirePermission(PermissionCodes.InventoryRelease);

        group.MapPost("/units/{id:long}/damaged", async (long id, DiscardUnitRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.MarkDamagedAsync(id, request.Reason, ct)))
            .RequirePermission(PermissionCodes.InventoryRelease);

        group.MapPost("/units/{id:long}/inspect-damaged", async (long id, DiscardUnitRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.InspectDamagedAsync(id, request.Reason, ct)))
            .RequirePermission(PermissionCodes.InventoryRelease);

        group.MapGet("/shipments", async (int? days, InventoryService service, CancellationToken ct) =>
            Results.Ok(await service.ListShipmentsAsync(days ?? 30, ct)));

        // Cycle 686: recent returns to the supplier, for the list and its printed return list.
        group.MapGet("/supplier-returns", async (int? days, InventoryService service, CancellationToken ct) =>
            Results.Ok(await service.ListSupplierReturnsAsync(days ?? 30, ct)));

        group.MapGet("/ship-facilities", async (InventoryService service, CancellationToken ct) =>
            Results.Ok(await service.KnownShipFacilitiesAsync(ct)));

        // Ship units to another facility by scan (receiving facility kept for recall and lookback).
        group.MapPost("/units/ship-out-by-scan", async (ShipOutByScanRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.ShipOutByScanAsync(request, ct)))
            .RequirePermission(PermissionCodes.InventoryReceive);

        // Cycle 690: a recalled unit found and scanned is quarantined for the recall.
        group.MapPost("/units/pull-recalled-by-scan", async (PullRecalledByScanRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.PullRecalledByScanAsync(request, ct)))
            .RequirePermission(PermissionCodes.InventoryRelease);

        group.MapPost("/units/return-to-supplier-by-scan", async (ReturnToSupplierByScanRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.ReturnToSupplierByScanAsync(request, ct)))
            .RequirePermission(PermissionCodes.InventoryReceive);

        group.MapPost("/units/{id:long}/return-to-supplier", async (long id, DiscardUnitRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.ReturnToSupplierAsync(id, request.Reason, ct)))
            .RequirePermission(PermissionCodes.InventoryReceive);

        group.MapPost("/units/{id:long}/convert-directed", async (long id, ConvertDirectedToAllogeneicRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.ConvertDirectedToAllogeneicAsync(id, request.Reason, request.SecondVerifier, ct)))
            .RequirePermission(PermissionCodes.InventoryRelease);

        group.MapPost("/units/{id:long}/transfer", async (long id, TransferUnitRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.TransferAsync(id, request.ToLocationId, request.Reason, ct)))
            .RequirePermission(PermissionCodes.InventoryTransfer);

        group.MapPost("/units/transfer-by-scan", async (TransferByScanRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.TransferByScanAsync(request, ct)))
            .RequirePermission(PermissionCodes.InventoryTransfer);

        group.MapGet("/expired", async (InventoryService service, CancellationToken ct) =>
            EndpointResults.From(await service.ListExpiredOnShelfAsync(ct), d => d))
            .RequirePermission(PermissionCodes.InventoryDiscard);

        group.MapPost("/units/discard-expired-by-scan", async (DiscardExpiredByScanRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.DiscardExpiredByScanAsync(request, ct)))
            .RequirePermission(PermissionCodes.InventoryDiscard);

        group.MapPost("/units/{id:long}/discard", async (long id, DiscardCodedUnitRequest request, InventoryService service, CancellationToken ct) =>
            ToHttpResult(await service.DiscardAsync(id, new DiscardUnitCommand(request.ReasonCode, request.Comment, request.SecondVerifier), ct)))
            .RequirePermission(PermissionCodes.InventoryDiscard);

        // Operational sweep that expires units past their expiration date/time.
        group.MapPost("/expire-due", async (InventoryService service, CancellationToken ct) =>
        {
            var result = await service.ExpireDueUnitsAsync(ct);
            return result.Succeeded
                ? Results.Ok(new { expired = result.AffectedCount })
                : ToFailure(result);
        }).RequirePermission(PermissionCodes.InventoryDiscard);

        group.MapGet("/retypes/pending", async (ProductRetypeService service, CancellationToken ct) =>
            Results.Ok(await service.ListPendingAsync(ct)));

        group.MapGet("/units/{id:long}/retype", async (long id, ProductRetypeService service, CancellationToken ct) =>
        {
            var detail = await service.GetForUnitAsync(id, ct);
            return detail is null ? Results.NotFound() : Results.Ok(detail);
        });

        group.MapPost("/units/{id:long}/retype", async (long id, RecordProductRetypeRequest request, ProductRetypeService service, CancellationToken ct) =>
        {
            var result = await service.RecordAsync(id, request, ct);
            return EndpointResults.FromEvaluation(result, d => d);
        }).RequirePermission(PermissionCodes.ResultEnter);

        group.MapPost("/units/{id:long}/retype/{resultId:long}/verify", async (
            long id,
            long resultId,
            ProductRetypeService service,
            CancellationToken ct) =>
        {
            var result = await service.VerifyAsync(id, resultId, ct);
            return EndpointResults.FromEvaluation(result, d => d);
        }).RequirePermission(PermissionCodes.ResultVerify);
    }

    private static IResult ToHttpResult(InventoryActionResult result) =>
        result.Succeeded ? Results.Ok(BloodUnitDto.From(result.Unit!)) : ToFailure(result);

    private static IResult ToFailure(InventoryActionResult result)
    {
        if (result.Evaluation is not null)
        {
            return Results.UnprocessableEntity(new
            {
                blocked = true,
                hardStops = result.Evaluation.HardStops.Select(r => new { r.Code, r.Message }),
                warnings = result.Evaluation.Warnings.Select(r => new { r.Code, r.Message })
            });
        }

        return string.Equals(result.Error, "Unit not found.", StringComparison.Ordinal)
            ? Results.NotFound(new { error = result.Error })
            : Results.BadRequest(new { error = result.Error });
    }
}
