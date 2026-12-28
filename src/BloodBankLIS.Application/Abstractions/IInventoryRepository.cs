using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Domain.Entities;

namespace BloodBankLIS.Application.Abstractions;

/// <summary>
/// Inventory-specific persistence operations, including the append-only status
/// history. Unit reads here are tracked so status/location changes persist.
/// </summary>
public interface IInventoryRepository
{
    Task<BloodUnit?> GetUnitAsync(long id, CancellationToken cancellationToken = default);

    Task<bool> UnitNumberExistsAsync(string unitNumber, CancellationToken cancellationToken = default);

    Task<bool> ComponentIdentityKeyExistsAsync(string componentIdentityKey, CancellationToken cancellationToken = default);

    /// <summary>Division codes already assigned to the same DIN + PDC + collection type.</summary>
    Task<IReadOnlyList<string>> ListUsedDivisionCodesAsync(
        string din,
        string productDescriptionCode,
        string collectionType,
        CancellationToken cancellationToken = default);

    Task<BloodUnit?> GetByComponentIdentityAsync(string componentIdentity, CancellationToken cancellationToken = default);

    /// <summary>Units whose unit number or DIN is exactly this value, ignoring case (several for a divided DIN).</summary>
    Task<IReadOnlyList<BloodUnit>> ListByUnitNumberOrDinAsync(string value, CancellationToken cancellationToken = default);

    Task AddUnitAsync(BloodUnit unit, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BloodUnit>> SearchAsync(InventorySearchCriteria criteria, CancellationToken cancellationToken = default);

    /// <summary>One page of the same search, soonest expiry first, with how many units match in all.</summary>
    Task<(IReadOnlyList<BloodUnit> Units, int Total)> SearchPageAsync(InventorySearchCriteria criteria, int skip, int take, CancellationToken cancellationToken = default);

    void AddStatusHistory(InventoryStatusHistory history);

    Task<IReadOnlyList<InventoryStatusHistory>> GetHistoryAsync(long unitId, CancellationToken cancellationToken = default);

    /// <summary>Units that are at/past expiration and still in a non-terminal, expirable status.</summary>
    Task<IReadOnlyList<BloodUnit>> GetExpirableUnitsAsync(DateTime asOfUtc, CancellationToken cancellationToken = default);

    Task<ProductType?> GetProductTypeAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Units waiting for a product ABO/Rh retype (Received + product RequiresRetype).</summary>
    Task<IReadOnlyList<BloodUnit>> ListPendingRetypeAsync(CancellationToken cancellationToken = default);

    /// <summary>Every change into one of the statuses before a time, for all units.</summary>
    Task<IReadOnlyList<InventoryStatusHistory>> ListStatusChangesAsync(IReadOnlyCollection<UnitStatus> to, DateTime beforeUtc, CancellationToken cancellationToken = default);

    /// <summary>Units shipped to another facility, shipped on or after <paramref name="sinceUtc"/> (all when null).</summary>
    Task<IReadOnlyList<BloodUnit>> ListShippedOutAsync(DateTime? sinceUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cycle 686: units still returned to the supplier, each with the status row that returned it, returned on or after
    /// <paramref name="sinceUtc"/>.
    /// </summary>
    Task<IReadOnlyList<(BloodUnit Unit, InventoryStatusHistory Returned)>> ListReturnedToSupplierAsync(DateTime sinceUtc, CancellationToken cancellationToken = default);
}
