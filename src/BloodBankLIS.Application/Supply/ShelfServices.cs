using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Supply;

// ---- Shelves ----

public sealed record ShelfDto(long Id, long LocationId, string Location, string Name, bool IsActive, int Units);

public sealed record SaveShelfRequest(long LocationId, string Name, bool IsActive);

public sealed record PutAwayRequest(string Unit);

public sealed record PutAwayDto(long UnitId, string UnitNumber, string Shelf, string Message);

public sealed record ShelfLabel(string Location, string Shelf, string Barcode);

public interface IShelfLabelRenderer
{
    byte[] ToPdf(IReadOnlyList<ShelfLabel> labels);
}

/// <summary>Shelves inside each storage location, and which shelf a unit was put on.</summary>
public sealed class ShelfService(
    IRepository<StorageShelf> shelves, IRepository<InventoryLocation> locations, IRepository<BloodUnit> units, InventoryService inventory, IShelfLabelRenderer labels, IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyList<ShelfDto>> ListAsync(CancellationToken ct = default)
    {
        var names = (await locations.ListAsync(ct)).ToDictionary(l => l.Id, l => l.Name);
        var counts = (await units.ListAsync(u => u.StorageShelfId != null, ct)).Where(u => StorageTemperatureRule.StoredStatuses.Contains(u.Status) || u.Status == UnitStatus.OnHold)
            .GroupBy(u => u.StorageShelfId!.Value).ToDictionary(g => g.Key, g => g.Count());
        return (await shelves.ListAsync(ct)).Select(s => new ShelfDto(s.Id, s.InventoryLocationId, names.GetValueOrDefault(s.InventoryLocationId, "Unknown"), s.Name, s.IsActive, counts.GetValueOrDefault(s.Id)))
            .OrderBy(s => s.Location).ThenBy(s => s.Name).ToList();
    }

    public async Task<OperationResult<StorageShelf>> SaveAsync(long? id, SaveShelfRequest request, CancellationToken ct = default)
    {
        var name = request.Name?.Trim() ?? "";
        if (name.Length == 0) return OperationResult<StorageShelf>.Fail("Enter a name for the shelf.");
        if (await shelves.AnyAsync(s => s.InventoryLocationId == request.LocationId && s.Name == name && s.Id != (id ?? 0), ct)) return OperationResult<StorageShelf>.Fail("This location already has a shelf with that name.");
        var row = id is null ? new StorageShelf { InventoryLocationId = request.LocationId } : await shelves.GetByIdAsync(id.Value, ct);
        if (row is null || await locations.GetByIdAsync(request.LocationId, ct) is not { IsActive: true }) return OperationResult<StorageShelf>.Fail("Choose a location that is in use.");
        if (row.InventoryLocationId != request.LocationId) return OperationResult<StorageShelf>.Fail("A shelf stays in its location. Add a new one there.");
        (row.Name, row.IsActive) = (name, request.IsActive);
        if (id is null) await shelves.AddAsync(row, ct);
        else shelves.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<StorageShelf>.Ok(row);
    }

    /// <summary>Puts one scanned unit on a shelf. A unit recorded in another location is moved first, with the usual storage checks.</summary>
    public async Task<OperationResult<PutAwayDto>> PutAwayAsync(long shelfId, string? text, CancellationToken ct = default)
    {
        if (await shelves.GetByIdAsync(shelfId, ct) is not { IsActive: true } shelf) return OperationResult<PutAwayDto>.Fail("That shelf is not in use.");
        var typed = ScanTextRule.Clean(text);
        if (typed.Length is 0 or > 100) return OperationResult<PutAwayDto>.Fail("Scan or type a unit number.");
        var (found, several) = await UnitTextLookup.FindAsync(units, typed, u => u.CurrentLocationId == shelf.InventoryLocationId && StorageTemperatureRule.StoredStatuses.Contains(u.Status), ct);
        if (several.Count > 0) return OperationResult<PutAwayDto>.Fail($"Several products share that donation number. Type the one you have: {string.Join(", ", several)}");
        if (found is null) return OperationResult<PutAwayDto>.Fail($"{typed} matches no unit on file.");
        if (!StorageTemperatureRule.StoredStatuses.Contains(found.Status) && found.Status != UnitStatus.OnHold) return OperationResult<PutAwayDto>.Fail($"{found.UnitNumber} is recorded as {found.Status}. Find out why before you put it away.");
        var moved = found.CurrentLocationId != shelf.InventoryLocationId;
        if (moved)
        {
            var transfer = await inventory.TransferAsync(found.Id, shelf.InventoryLocationId, $"Put away on {shelf.Name}", ct);
            if (!transfer.Succeeded) return OperationResult<PutAwayDto>.Fail(transfer.Error ?? string.Join(" ", transfer.Evaluation!.HardStops.Select(r => r.Message)));
        }

        var unit = (await units.GetByIdAsync(found.Id, ct))!;
        unit.StorageShelfId = shelf.Id;
        units.Update(unit);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<PutAwayDto>.Ok(new(unit.Id, unit.UnitNumber, shelf.Name, moved ? $"{unit.UnitNumber} moved here and put on {shelf.Name}." : $"{unit.UnitNumber} is on {shelf.Name}."));
    }

    /// <summary>One label for each shelf asked for.</summary>
    public async Task<byte[]?> LabelsAsync(IReadOnlyCollection<long> ids, CancellationToken ct = default)
    {
        var wanted = (await ListAsync(ct)).Where(s => ids.Contains(s.Id)).ToList();
        return wanted.Count == 0 ? null : labels.ToPdf(wanted.Select(s => new ShelfLabel(s.Location, s.Name, ShelfRule.Barcode(s.Id))).ToList());
    }
}

/// <summary>Finds the unit a person scanned or typed.</summary>
public static class UnitTextLookup
{
    private static readonly UnitStatus[] Gone = [UnitStatus.Transfused, UnitStatus.Discarded, UnitStatus.Modified, UnitStatus.ReturnedToSupplier, UnitStatus.Issued, UnitStatus.Transferred];

    /// <returns>The unit, or the numbers to choose from when a donation number covers several products.</returns>
    public static async Task<(BloodUnit? Unit, IReadOnlyList<string> Several)> FindAsync(IRepository<BloodUnit> units, string typed, Func<BloodUnit, bool> isHere, CancellationToken ct)
    {
        var din = ScanTextRule.DonationNumber(typed) ?? typed.ToUpperInvariant();
        var matches = await units.ListAsync(u => u.UnitNumber == typed || u.UnitNumber == din || u.Din == din, ct);
        if (matches.FirstOrDefault(u => string.Equals(u.UnitNumber, typed, StringComparison.OrdinalIgnoreCase)) is { } exact) return (exact, []);
        if (matches.Count <= 1) return (matches.FirstOrDefault(), []);
        // One of them here is the one in hand. Otherwise the person must say which.
        var here = matches.Where(isHere).ToList();
        return here.Count == 1 && matches.Count(u => !Gone.Contains(u.Status)) == 1 ? (here[0], []) : (null, matches.Select(u => u.UnitNumber).Order().ToList());
    }
}

// ---- Short-dated units ----

public sealed record UnitOfferDto(long Id, UnitOfferKind Kind, UnitOfferStatus Status, string OfferedTo, string? Contact, DateTime OfferedUtc, string OfferedBy, DateTime? AnsweredUtc, string? AnsweredBy, string? Note);

public sealed record ShortDatedUnitDto(long UnitId, string UnitNumber, string Product, string BloodType, DateTime ExpiresUtc, string? Location, string? Supplier, UnitOfferDto? Offer);

public sealed record OfferUnitsRequest(IReadOnlyList<long> UnitIds, UnitOfferKind Kind, string OfferedTo, string? Contact, string? Note);

public sealed record AnswerOfferRequest(UnitOfferStatus Answer, string? Note);

public sealed record ShipOfferRequest(long? LocationId);

/// <summary>Units close to their expiration that another hospital or the supplier may still use.</summary>
public sealed class UnitOfferService(
    IRepository<UnitOffer> offers, IRepository<BloodUnit> units, IRepository<ProductType> products, IRepository<InventoryLocation> locations, InventoryService inventory, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    private static bool IsRunning(UnitOffer o) => o.Status is UnitOfferStatus.Open or UnitOfferStatus.Accepted;

    /// <summary>Free units that expire within the days asked for, and any unit with an offer still running.</summary>
    public async Task<IReadOnlyList<ShortDatedUnitDto>> ListAsync(int days, CancellationToken ct = default)
    {
        var (now, until) = (clock.UtcNow, clock.UtcNow.AddDays(Math.Clamp(days, 1, 60)));
        var running = (await offers.ListAsync(o => o.Status == UnitOfferStatus.Open || o.Status == UnitOfferStatus.Accepted, ct)).GroupBy(o => o.BloodUnitId).ToDictionary(g => g.Key, g => g.MaxBy(o => o.Id)!);
        var offered = running.Keys.ToList();
        var rows = await units.ListAsync(u => u.Status == UnitStatus.Available && u.ReservedPatientId == null && u.ExpiresUtc > now && u.ExpiresUtc <= until || offered.Contains(u.Id), ct);
        var productById = (await products.ListAsync(ct)).ToDictionary(p => p.Id, p => p.Name);
        var places = (await locations.ListAsync(ct)).ToDictionary(l => l.Id, l => l.Name);
        return rows.OrderBy(u => u.ExpiresUtc).ThenBy(u => u.UnitNumber).Select(u => new ShortDatedUnitDto(u.Id, u.UnitNumber, productById.GetValueOrDefault(u.ProductTypeId, "Unknown"), u.BloodType.ToString(), u.ExpiresUtc,
            u.CurrentLocationId is long l ? places.GetValueOrDefault(l) : null, u.Supplier, running.TryGetValue(u.Id, out var o) ? Dto(o) : null)).ToList();
    }

    public async Task<OperationResult<int>> OfferAsync(OfferUnitsRequest request, CancellationToken ct = default)
    {
        var ids = (request.UnitIds ?? []).Distinct().ToList();
        if (ids.Count is 0 or > 100) return OperationResult<int>.Fail("Choose from 1 to 100 units.");
        if (string.IsNullOrWhiteSpace(request.OfferedTo)) return OperationResult<int>.Fail("Enter who the units are offered to.");
        var rows = await units.ListAsync(u => ids.Contains(u.Id), ct);
        var running = (await offers.ListAsync(o => ids.Contains(o.BloodUnitId), ct)).Where(IsRunning).Select(o => o.BloodUnitId).ToHashSet();
        var problems = rows.Select(u => UnitOfferRule.OfferProblem(u, clock.UtcNow) ?? (running.Contains(u.Id) ? $"{u.UnitNumber} is already offered." : null)).OfType<string>().ToList();
        if (rows.Count != ids.Count) problems.Add("One of the units was not found.");
        if (problems.Count > 0) return OperationResult<int>.Fail(string.Join(" ", problems));
        foreach (var id in ids)
            await offers.AddAsync(new UnitOffer { BloodUnitId = id, Kind = request.Kind, OfferedTo = request.OfferedTo.Trim(), Contact = Optional.Text(request.Contact), Note = Optional.Text(request.Note), OfferedUtc = clock.UtcNow, OfferedBy = user.UserName }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<int>.Ok(ids.Count);
    }

    public async Task<OperationResult<UnitOffer>> AnswerAsync(long id, AnswerOfferRequest request, CancellationToken ct = default)
    {
        if (request.Answer is not (UnitOfferStatus.Accepted or UnitOfferStatus.Declined or UnitOfferStatus.Withdrawn)) return OperationResult<UnitOffer>.Fail("Choose the answer.");
        if (await offers.GetByIdAsync(id, ct) is not { } row || !IsRunning(row)) return OperationResult<UnitOffer>.Fail("This offer is finished.");
        (row.Status, row.AnsweredUtc, row.AnsweredBy, row.Note) = (request.Answer, clock.UtcNow, user.UserName, Optional.Text(request.Note) ?? row.Note);
        offers.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<UnitOffer>.Ok(row);
    }

    /// <summary>Records that an accepted unit left. The unit keeps its checks: one held for a patient since then does not go.</summary>
    public async Task<OperationResult<UnitOffer>> ShipAsync(long id, long? locationId, CancellationToken ct = default)
    {
        if (await offers.GetByIdAsync(id, ct) is not { Status: UnitOfferStatus.Accepted } row) return OperationResult<UnitOffer>.Fail("Record that the offer was accepted first.");
        var unit = (await units.GetByIdAsync(row.BloodUnitId, ct))!;
        if (UnitOfferRule.OfferProblem(unit, clock.UtcNow) is { } problem) return OperationResult<UnitOffer>.Fail(problem);
        var reason = $"{(row.Kind == UnitOfferKind.SupplierReturn ? "Returned" : "Sent")} to {row.OfferedTo} before expiration";
        if (row.Kind == UnitOfferKind.Transfer && locationId is null) return OperationResult<UnitOffer>.Fail("Choose the outside location it went to.");
        var sent = row.Kind == UnitOfferKind.SupplierReturn ? await inventory.ReturnToSupplierAsync(unit.Id, reason, ct) : await inventory.SendOutAsync(unit.Id, locationId!.Value, reason, ct);
        if (!sent.Succeeded) return OperationResult<UnitOffer>.Fail(sent.Error ?? string.Join(" ", sent.Evaluation!.HardStops.Select(r => r.Message)));
        (row.Status, row.ShippedUtc, row.ShippedBy) = (UnitOfferStatus.Shipped, clock.UtcNow, user.UserName);
        offers.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<UnitOffer>.Ok(row);
    }

    private static UnitOfferDto Dto(UnitOffer o) => new(o.Id, o.Kind, o.Status, o.OfferedTo, o.Contact, o.OfferedUtc, o.OfferedBy, o.AnsweredUtc, o.AnsweredBy, o.Note);
}
