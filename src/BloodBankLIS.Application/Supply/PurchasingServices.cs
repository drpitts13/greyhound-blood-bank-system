using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Supply;

// ---- Delivery discrepancies ----

public sealed record DiscrepancyDto(
    long Id, long DeliveryId, string Delivery, string Supplier, DateTime DeliveredUtc, DiscrepancyKind Kind, int Quantity, string? UnitNumber, string Description, DateTime FoundUtc, string FoundBy,
    ClaimStatus Claim, decimal? AmountClaimed, string? ClaimReference, DateTime? ClaimedUtc, decimal? AmountCredited, DateTime? SettledUtc, string? SettleNote);

/// <summary>A closed delivery whose count differs and that nobody has explained yet.</summary>
public sealed record UnexplainedDeliveryDto(long DeliveryId, string Delivery, string Supplier, DateTime ReceivedUtc, int Expected, int Received);

public sealed record DeliveryChoiceDto(long Id, string Text);

public sealed record DiscrepancyBoardDto(IReadOnlyList<DiscrepancyDto> Rows, IReadOnlyList<UnexplainedDeliveryDto> Unexplained, IReadOnlyList<DeliveryChoiceDto> Deliveries);

public sealed record RecordDiscrepancyRequest(long DeliveryId, DiscrepancyKind Kind, int Quantity, string? UnitNumber, string Description);

public sealed record ClaimCreditRequest(decimal? Amount, string? Reference);

public sealed record SettleClaimRequest(bool Credited, decimal? Amount, string? Note);

public sealed record SupplierScoreDto(string Supplier, int Deliveries, int UnitsExpected, int UnitsReceived, int DeliveriesWithProblems, int Problems, double? AverageDaysToArrive, decimal Claimed, decimal Credited, int ClaimsOpen);

public sealed class DeliveryDiscrepancyService(
    IRepository<DeliveryDiscrepancy> rows, IRepository<BloodDelivery> deliveries, IRepository<BloodDeliveryLine> lines, IRepository<BloodSupplier> suppliers, IRepository<BloodUnit> units, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    private const int LookBackDays = 90;

    private static string Label(BloodDelivery d) => d.PackingListNumber ?? $"Delivery {d.Id}";

    /// <summary>What was recorded in the last 90 days, every claim still open, and closed deliveries nobody explained.</summary>
    public async Task<DiscrepancyBoardDto> GetAsync(CancellationToken ct = default)
    {
        var since = clock.UtcNow.AddDays(-LookBackDays);
        var recorded = await rows.ListAsync(r => r.FoundUtc >= since || r.Claim == ClaimStatus.Claimed, ct);
        var ids = recorded.Select(r => r.BloodDeliveryId).Distinct().ToList();
        var all = await deliveries.ListAsync(d => d.ReceivedUtc >= since || ids.Contains(d.Id), ct);
        var byId = all.ToDictionary(d => d.Id);
        var names = (await suppliers.ListAsync(ct)).ToDictionary(s => s.Id, s => s.Name);
        var (expected, received) = await CountsAsync(all, ct);
        return new(
            recorded.OrderByDescending(r => r.Id).Select(r => (Row: r, Delivery: byId[r.BloodDeliveryId])).Select(x => new DiscrepancyDto(
                x.Row.Id, x.Delivery.Id, Label(x.Delivery), names.GetValueOrDefault(x.Delivery.BloodSupplierId, "Unknown"), x.Delivery.ReceivedUtc, x.Row.Kind, x.Row.Quantity, x.Row.UnitNumber, x.Row.Description, x.Row.FoundUtc, x.Row.FoundBy,
                x.Row.Claim, x.Row.AmountClaimed, x.Row.ClaimReference, x.Row.ClaimedUtc, x.Row.AmountCredited, x.Row.SettledUtc, x.Row.SettleNote)).ToList(),
            all.Where(d => d.Status == DeliveryStatus.Completed && !ids.Contains(d.Id) && expected.GetValueOrDefault(d.Id) != received.GetValueOrDefault(d.Id))
                .OrderByDescending(d => d.ReceivedUtc).Select(d => new UnexplainedDeliveryDto(d.Id, Label(d), names.GetValueOrDefault(d.BloodSupplierId, "Unknown"), d.ReceivedUtc, expected.GetValueOrDefault(d.Id), received.GetValueOrDefault(d.Id))).ToList(),
            all.OrderByDescending(d => d.ReceivedUtc).Select(d => new DeliveryChoiceDto(d.Id, $"{Label(d)}, {names.GetValueOrDefault(d.BloodSupplierId, "Unknown")}, {d.ReceivedUtc.FacilityDay()}")).ToList());
    }

    public async Task<OperationResult<DeliveryDiscrepancy>> RecordAsync(RecordDiscrepancyRequest request, CancellationToken ct = default)
    {
        if (await deliveries.GetByIdAsync(request.DeliveryId, ct) is null) return OperationResult<DeliveryDiscrepancy>.Fail("Choose the delivery.");
        if (string.IsNullOrWhiteSpace(request.Description)) return OperationResult<DeliveryDiscrepancy>.Fail("Say what was wrong.");
        if (request.Quantity is < 0 or > 999) return OperationResult<DeliveryDiscrepancy>.Fail("Enter how many units are affected.");
        var row = new DeliveryDiscrepancy
        {
            BloodDeliveryId = request.DeliveryId, Kind = request.Kind, Quantity = request.Quantity, UnitNumber = Optional.Text(request.UnitNumber), Description = request.Description.Trim(), FoundUtc = clock.UtcNow, FoundBy = user.UserName
        };
        await rows.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<DeliveryDiscrepancy>.Ok(row);
    }

    public async Task<OperationResult<DeliveryDiscrepancy>> ClaimAsync(long id, ClaimCreditRequest request, CancellationToken ct = default)
    {
        if (await rows.GetByIdAsync(id, ct) is not { Claim: ClaimStatus.None } row) return OperationResult<DeliveryDiscrepancy>.Fail("Credit was already asked for.");
        if (request.Amount is < 0) return OperationResult<DeliveryDiscrepancy>.Fail("The amount cannot be negative.");
        (row.Claim, row.AmountClaimed, row.ClaimReference, row.ClaimedUtc, row.ClaimedBy) = (ClaimStatus.Claimed, request.Amount, Optional.Text(request.Reference), clock.UtcNow, user.UserName);
        rows.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<DeliveryDiscrepancy>.Ok(row);
    }

    public async Task<OperationResult<DeliveryDiscrepancy>> SettleAsync(long id, SettleClaimRequest request, CancellationToken ct = default)
    {
        if (await rows.GetByIdAsync(id, ct) is not { Claim: ClaimStatus.Claimed } row) return OperationResult<DeliveryDiscrepancy>.Fail("There is no open claim to settle.");
        if (request.Credited && request.Amount is null or < 0) return OperationResult<DeliveryDiscrepancy>.Fail("Enter the amount credited.");
        if (!request.Credited && string.IsNullOrWhiteSpace(request.Note)) return OperationResult<DeliveryDiscrepancy>.Fail("Say why the supplier refused.");
        (row.Claim, row.AmountCredited, row.SettleNote, row.SettledUtc, row.SettledBy) = (request.Credited ? ClaimStatus.Credited : ClaimStatus.Refused, request.Credited ? request.Amount : null, Optional.Text(request.Note), clock.UtcNow, user.UserName);
        rows.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<DeliveryDiscrepancy>.Ok(row);
    }

    /// <summary>How each supplier did for deliveries received in a range of days.</summary>
    public async Task<IReadOnlyList<SupplierScoreDto>> ScorecardAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var (start, end) = (FacilityTime.StartOfDayUtc(from), FacilityTime.StartOfDayUtc(to.AddDays(1)));
        var all = await deliveries.ListAsync(d => d.ReceivedUtc >= start && d.ReceivedUtc < end, ct);
        var ids = all.Select(d => d.Id).ToList();
        var problems = (await rows.ListAsync(r => ids.Contains(r.BloodDeliveryId), ct)).ToLookup(r => r.BloodDeliveryId);
        var (expected, received) = await CountsAsync(all, ct);
        var names = (await suppliers.ListAsync(ct)).ToDictionary(s => s.Id, s => s.Name);
        return all.GroupBy(d => d.BloodSupplierId).Select(g =>
        {
            var found = g.SelectMany(d => problems[d.Id]).ToList();
            var waits = g.Where(d => d.ReceivedUtc >= d.OrderedUtc).Select(d => (d.ReceivedUtc - d.OrderedUtc).TotalDays).ToList();
            return new SupplierScoreDto(names.GetValueOrDefault(g.Key, "Unknown"), g.Count(), g.Sum(d => expected.GetValueOrDefault(d.Id)), g.Sum(d => received.GetValueOrDefault(d.Id)), g.Count(d => problems[d.Id].Any()), found.Count,
                waits.Count == 0 ? null : Math.Round(waits.Average(), 1), found.Sum(r => r.AmountClaimed ?? 0), found.Sum(r => r.AmountCredited ?? 0), found.Count(r => r.Claim == ClaimStatus.Claimed));
        }).OrderBy(s => s.Supplier).ToList();
    }

    private async Task<(Dictionary<long, int> Expected, Dictionary<long, int> Received)> CountsAsync(IReadOnlyList<BloodDelivery> all, CancellationToken ct)
    {
        var ids = all.Select(d => d.Id).ToList();
        return ((await lines.ListAsync(l => ids.Contains(l.BloodDeliveryId), ct)).GroupBy(l => l.BloodDeliveryId).ToDictionary(g => g.Key, g => g.Sum(l => l.ExpectedQuantity)),
            // A unit made here from a delivered one keeps the delivery but did not arrive in it.
            (await units.ListAsync(u => u.DeliveryId != null && ids.Contains(u.DeliveryId.Value) && u.DerivedFromModificationId == null, ct)).GroupBy(u => u.DeliveryId!.Value).ToDictionary(g => g.Key, g => g.Count()));
    }
}

// ---- Standing orders ----

public sealed record StandingOrderDto(long Id, string Name, long SupplierId, string Supplier, int Weekdays, bool IsActive, DateOnly? LastDraftedOn, IReadOnlyList<SupplierOrderLineDto> Lines);

public sealed record SaveStandingOrderRequest(string Name, long SupplierId, int Weekdays, bool IsActive, IReadOnlyList<SupplierOrderLineInput> Lines);

public sealed class StandingOrderService(
    IRepository<StandingOrder> standing, IRepository<StandingOrderLine> lines, IRepository<BloodSupplier> suppliers, IRepository<ProductType> products, IRepository<SupplierOrder> orders,
    SupplierOrderService supplierOrders, IUnitOfWork unitOfWork, IClock clock)
{
    public async Task<IReadOnlyList<StandingOrderDto>> ListAsync(CancellationToken ct = default)
    {
        var names = (await suppliers.ListAsync(ct)).ToDictionary(s => s.Id, s => s.Name);
        var productById = (await products.ListAsync(ct)).ToDictionary(p => p.Id);
        var byOrder = (await lines.ListAsync(l => l.Quantity > 0, ct)).ToLookup(l => l.StandingOrderId);
        return (await standing.ListAsync(ct)).OrderBy(s => s.Name).Select(s => new StandingOrderDto(s.Id, s.Name, s.BloodSupplierId, names.GetValueOrDefault(s.BloodSupplierId, "Unknown"), s.Weekdays, s.IsActive, s.LastDraftedOn,
            byOrder[s.Id].Select(l => new SupplierOrderLineDto(l.Id, l.ProductTypeId, productById[l.ProductTypeId].ProductCode, productById[l.ProductTypeId].Name, l.Abo, l.Quantity)).OrderBy(l => l.ProductName).ThenBy(l => l.Abo).ToList())).ToList();
    }

    public async Task<OperationResult<StandingOrder>> SaveAsync(long? id, SaveStandingOrderRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return OperationResult<StandingOrder>.Fail("Enter a name.");
        if (request.Weekdays is < 1 or > 127) return OperationResult<StandingOrder>.Fail("Choose at least one weekday.");
        if (await suppliers.GetByIdAsync(request.SupplierId, ct) is not { IsActive: true }) return OperationResult<StandingOrder>.Fail("Choose a supplier that is in use.");
        var wanted = (request.Lines ?? []).Where(l => l.Quantity != 0).GroupBy(l => (l.ProductTypeId, l.Abo)).Select(g => g.First() with { Quantity = g.Sum(l => l.Quantity) }).ToList();
        if (wanted.Count == 0) return OperationResult<StandingOrder>.Fail("Add at least one product.");
        if (wanted.Any(l => l.Quantity is < 1 or > SupplierOrderRule.MaxLineQuantity)) return OperationResult<StandingOrder>.Fail($"Each quantity is from 1 to {SupplierOrderRule.MaxLineQuantity}.");
        var known = (await products.ListAsync(p => p.IsActive, ct)).Select(p => p.Id).ToHashSet();
        if (wanted.Any(l => !known.Contains(l.ProductTypeId))) return OperationResult<StandingOrder>.Fail("One of the products is not in use.");
        var row = id is null ? new StandingOrder() : await standing.GetByIdAsync(id.Value, ct);
        if (row is null) return OperationResult<StandingOrder>.Fail("Standing order not found.");
        (row.Name, row.BloodSupplierId, row.Weekdays, row.IsActive) = (request.Name.Trim(), request.SupplierId, request.Weekdays, request.IsActive);
        if (id is null) await standing.AddAsync(row, ct);
        else standing.Update(row);
        foreach (var line in id is null ? [] : await lines.ListAsync(l => l.StandingOrderId == id, ct))
        {
            var tracked = (await lines.GetByIdAsync(line.Id, ct))!;
            var match = wanted.FirstOrDefault(w => w.ProductTypeId == line.ProductTypeId && w.Abo == line.Abo);
            tracked.Quantity = match?.Quantity ?? 0;
            lines.Update(tracked);
            if (match is not null) wanted.Remove(match);
        }

        foreach (var w in wanted) await lines.AddAsync(new StandingOrderLine { StandingOrder = row, ProductTypeId = w.ProductTypeId, Abo = w.Abo, Quantity = w.Quantity }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<StandingOrder>.Ok(row);
    }

    /// <summary>Drafts today's standing orders, once each. Nothing is sent: a person still checks and signs the draft.</summary>
    public async Task<int> DraftDueAsync(CancellationToken ct = default)
    {
        var today = FacilityTime.Day(clock.UtcNow);
        var made = 0;
        foreach (var due in (await standing.ListAsync(s => s.IsActive, ct)).Where(s => WeekdayRule.IsDue(s, today)))
        {
            var row = (await standing.GetByIdAsync(due.Id, ct))!;
            var wanted = (await lines.ListAsync(l => l.StandingOrderId == due.Id && l.Quantity > 0, ct)).Select(l => new SupplierOrderLineInput(l.ProductTypeId, l.Abo, l.Quantity)).ToList();
            row.LastDraftedOn = today;
            standing.Update(row);
            if ((await supplierOrders.CreateFromStandingAsync(row, wanted, ct)).Succeeded) made++;
        }

        return made;
    }

    /// <summary>Drafts from a standing order that nobody has submitted or cancelled.</summary>
    public async Task<IReadOnlyList<SupplierOrder>> ListWaitingDraftsAsync(CancellationToken ct = default) => await orders.ListAsync(o => o.StandingOrderId != null && o.Status == SupplierOrderStatus.Draft, ct);
}

// ---- Costs ----

public sealed record ProductCostDto(long Id, long ProductTypeId, string Product, string? Supplier, decimal UnitCost, DateOnly EffectiveFrom, bool IsVoided);

public sealed record SaveProductCostRequest(long ProductTypeId, long? SupplierId, decimal UnitCost, DateOnly EffectiveFrom);

public sealed record CostLineDto(string Product, string? Reason, int Units, int WithoutCost, decimal Total);

public sealed record CostReportDto(IReadOnlyList<CostLineDto> Stock, IReadOnlyList<CostLineDto> Waste);

/// <summary>What stock is worth and what waste cost, from the unit costs the facility entered.</summary>
public sealed class ProductCostService(
    IRepository<ProductCost> costs, IRepository<ProductType> products, IRepository<BloodSupplier> suppliers, IRepository<BloodUnit> units, IRepository<BloodDelivery> deliveries, IInventoryRepository inventory,
    IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    private static readonly UnitStatus[] InStock = [.. StorageTemperatureRule.StoredStatuses, UnitStatus.OnHold];

    public async Task<IReadOnlyList<ProductCostDto>> ListAsync(CancellationToken ct = default)
    {
        var productById = (await products.ListAsync(ct)).ToDictionary(p => p.Id, p => p.Name);
        var names = (await suppliers.ListAsync(ct)).ToDictionary(s => s.Id, s => s.Name);
        return (await costs.ListAsync(ct)).Select(c => new ProductCostDto(c.Id, c.ProductTypeId, productById.GetValueOrDefault(c.ProductTypeId, "Unknown"), c.BloodSupplierId is long s ? names.GetValueOrDefault(s) : null, c.UnitCost, c.EffectiveFrom, c.VoidedUtc is not null))
            .OrderBy(c => c.IsVoided).ThenBy(c => c.Product).ThenBy(c => c.Supplier).ThenByDescending(c => c.EffectiveFrom).ToList();
    }

    public async Task<OperationResult<ProductCost>> AddAsync(SaveProductCostRequest request, CancellationToken ct = default)
    {
        if (await products.GetByIdAsync(request.ProductTypeId, ct) is null) return OperationResult<ProductCost>.Fail("Choose a product.");
        if (request.SupplierId is long s && await suppliers.GetByIdAsync(s, ct) is null) return OperationResult<ProductCost>.Fail("That supplier was not found.");
        if (request.UnitCost is <= 0 or > 1_000_000) return OperationResult<ProductCost>.Fail("Enter the cost of one unit.");
        if (await costs.AnyAsync(c => c.VoidedUtc == null && c.ProductTypeId == request.ProductTypeId && c.BloodSupplierId == request.SupplierId && c.EffectiveFrom == request.EffectiveFrom, ct))
            return OperationResult<ProductCost>.Fail("There is already a cost from that day. Remove it first.");
        var row = new ProductCost { ProductTypeId = request.ProductTypeId, BloodSupplierId = request.SupplierId, UnitCost = request.UnitCost, EffectiveFrom = request.EffectiveFrom };
        await costs.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ProductCost>.Ok(row);
    }

    public async Task<OperationResult<ProductCost>> VoidAsync(long id, CancellationToken ct = default)
    {
        if (await costs.GetByIdAsync(id, ct) is not { VoidedUtc: null } row) return OperationResult<ProductCost>.Fail("That cost was already removed.");
        (row.VoidedUtc, row.VoidedBy) = (clock.UtcNow, user.UserName);
        costs.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ProductCost>.Ok(row);
    }

    /// <summary>Stock now, and units first discarded or expired in the days asked for. A unit counts once.</summary>
    public async Task<CostReportDto> ReportAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var (start, end) = (FacilityTime.StartOfDayUtc(from), FacilityTime.StartOfDayUtc(to.AddDays(1)));
        var ended = (await inventory.ListStatusChangesAsync([UnitStatus.Discarded, UnitStatus.Expired], end, ct))
            .GroupBy(h => h.BloodProductId).Select(g => g.MinBy(h => h.ChangedUtc)!).Where(h => h.ChangedUtc >= start).ToDictionary(h => h.BloodProductId);
        var wastedIds = ended.Keys.ToList();
        var stock = await units.ListAsync(u => InStock.Contains(u.Status), ct);
        // An expired unit that was put back in use is not waste.
        var wasted = await units.ListAsync(u => wastedIds.Contains(u.Id) && (u.Status == UnitStatus.Discarded || u.Status == UnitStatus.Expired), ct);
        var all = await costs.ListAsync(c => c.VoidedUtc == null, ct);
        var productById = (await products.ListAsync(ct)).ToDictionary(p => p.Id, p => p.Name);
        var supplierOf = (await deliveries.ListAsync(ct)).ToDictionary(d => d.Id, d => d.BloodSupplierId);
        return new(Lines(stock, _ => null), Lines(wasted, u => ended[u.Id].ToStatus == UnitStatus.Expired ? "Expired" : u.DiscardReason ?? "Discarded"));

        List<CostLineDto> Lines(IEnumerable<BloodUnit> rows, Func<BloodUnit, string?> reason) => rows
            .Select(u => (Product: productById.GetValueOrDefault(u.ProductTypeId, "Unknown"), Reason: reason(u),
                Cost: ProductCostRule.For(all, u.ProductTypeId, u.DeliveryId is long d && supplierOf.TryGetValue(d, out var s) ? s : null, FacilityTime.Day(u.CreatedUtc))))
            .GroupBy(x => (x.Product, x.Reason)).OrderBy(g => g.Key.Product).ThenBy(g => g.Key.Reason)
            .Select(g => new CostLineDto(g.Key.Product, g.Key.Reason, g.Count(), g.Count(x => x.Cost is null), g.Sum(x => x.Cost ?? 0))).ToList();
    }
}
