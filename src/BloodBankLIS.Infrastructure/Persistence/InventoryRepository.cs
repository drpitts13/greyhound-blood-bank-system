using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Infrastructure.Persistence;

/// <summary>EF Core implementation of <see cref="IInventoryRepository"/>.</summary>
public sealed class InventoryRepository : IInventoryRepository
{
    private static readonly UnitStatus[] ExpirableStatuses =
    {
        UnitStatus.Quarantine, UnitStatus.Available, UnitStatus.Allocated, UnitStatus.Returned,
        UnitStatus.Received, UnitStatus.Selected, UnitStatus.Assigned, UnitStatus.Crossmatched,
        UnitStatus.Expected, UnitStatus.ReturnPending, UnitStatus.Transferred, UnitStatus.CancelledAssignment,
        UnitStatus.OnHold
    };

    private readonly BloodBankDbContext _context;

    public InventoryRepository(BloodBankDbContext context) => _context = context;

    public Task<BloodUnit?> GetUnitAsync(long id, CancellationToken cancellationToken = default) =>
        _context.BloodUnits.Include(u => u.ProductType).FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<bool> UnitNumberExistsAsync(string unitNumber, CancellationToken cancellationToken = default) =>
        _context.BloodUnits.AnyAsync(u => u.UnitNumber == unitNumber, cancellationToken);

    public Task<bool> ComponentIdentityKeyExistsAsync(string componentIdentityKey, CancellationToken cancellationToken = default) =>
        _context.BloodUnits.AnyAsync(u => u.ComponentIdentityKey == componentIdentityKey, cancellationToken);

    public async Task<IReadOnlyList<string>> ListUsedDivisionCodesAsync(
        string din,
        string productDescriptionCode,
        string collectionType,
        CancellationToken cancellationToken = default)
    {
        var prefix = productDescriptionCode + collectionType;
        return await _context.BloodUnits.AsNoTracking()
            .Where(u => u.Din == din
                && u.DivisionCode != null
                && u.DivisionCode != ""
                && (u.ProductDescriptionCode == productDescriptionCode && u.CollectionTypeCode == collectionType
                    || u.ProductCodeData != null && u.ProductCodeData.StartsWith(prefix)))
            .Select(u => u.DivisionCode!)
            .ToListAsync(cancellationToken);
    }

    public Task<BloodUnit?> GetByComponentIdentityAsync(string componentIdentity, CancellationToken cancellationToken = default) =>
        _context.BloodUnits.FirstOrDefaultAsync(
            u => u.ComponentIdentity == componentIdentity || u.UnitNumber == componentIdentity,
            cancellationToken);

    public async Task AddUnitAsync(BloodUnit unit, CancellationToken cancellationToken = default) =>
        await _context.BloodUnits.AddAsync(unit, cancellationToken);

    public async Task<IReadOnlyList<BloodUnit>> SearchAsync(InventorySearchCriteria criteria, CancellationToken cancellationToken = default) =>
        await Matching(criteria).OrderBy(u => u.ExpiresUtc).ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<BloodUnit> Units, int Total)> SearchPageAsync(
        InventorySearchCriteria criteria, int skip, int take, CancellationToken cancellationToken = default)
    {
        var query = Matching(criteria);
        return (
            await query.OrderBy(u => u.ExpiresUtc).ThenBy(u => u.Id).Skip(skip).Take(take).ToListAsync(cancellationToken),
            await query.CountAsync(cancellationToken));
    }

    private IQueryable<BloodUnit> Matching(InventorySearchCriteria criteria)
    {
        var query = _context.BloodUnits.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(criteria.UnitNumber))
        {
            var term = criteria.UnitNumber.Trim().ToLower();
            query = query.Where(u => u.UnitNumber.ToLower().Contains(term));
        }

        if (criteria.Status is not null || criteria.Statuses is { Count: > 0 })
        {
            var statuses = new List<UnitStatus>();
            if (criteria.Status is not null)
            {
                statuses.Add(criteria.Status.Value);
            }

            if (criteria.Statuses is { Count: > 0 })
            {
                statuses.AddRange(criteria.Statuses);
            }

            query = query.Where(u => statuses.Contains(u.Status));
        }
        else if (criteria.ExcludeIssuedAndTransfused)
        {
            query = query.Where(u =>
                u.Status != UnitStatus.Issued
                && u.Status != UnitStatus.Transfused
                && u.Status != UnitStatus.TransfusionStarted
                && u.Status != UnitStatus.TransfusionStopped);
        }

        if (criteria.Abo is not null)
        {
            query = query.Where(u => u.Abo == criteria.Abo);
        }

        if (criteria.RhD is not null)
        {
            query = query.Where(u => u.RhD == criteria.RhD);
        }

        if (criteria.ProductTypeId is not null)
        {
            query = query.Where(u => u.ProductTypeId == criteria.ProductTypeId);
        }

        if (criteria.LocationId is not null)
        {
            query = query.Where(u => u.CurrentLocationId == criteria.LocationId);
        }

        if (criteria.ExpiringBeforeUtc is not null)
        {
            query = query.Where(u => u.ExpiresUtc < criteria.ExpiringBeforeUtc);
        }

        return query;
    }

    public async Task<IReadOnlyList<InventoryStatusHistory>> ListStatusChangesAsync(IReadOnlyCollection<UnitStatus> to, DateTime beforeUtc, CancellationToken cancellationToken = default) =>
        await _context.Set<InventoryStatusHistory>().AsNoTracking().Where(h => to.Contains(h.ToStatus) && h.ChangedUtc < beforeUtc).ToListAsync(cancellationToken);

    public void AddStatusHistory(InventoryStatusHistory history) =>
        _context.InventoryStatusHistory.Add(history);

    public async Task<IReadOnlyList<InventoryStatusHistory>> GetHistoryAsync(long unitId, CancellationToken cancellationToken = default) =>
        await _context.InventoryStatusHistory
            .AsNoTracking()
            .Where(h => h.BloodProductId == unitId)
            .OrderBy(h => h.ChangedUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BloodUnit>> GetExpirableUnitsAsync(DateTime asOfUtc, CancellationToken cancellationToken = default) =>
        await _context.BloodUnits
            .Where(u => u.ExpiresUtc <= asOfUtc && ExpirableStatuses.Contains(u.Status))
            .ToListAsync(cancellationToken);

    public Task<ProductType?> GetProductTypeAsync(long id, CancellationToken cancellationToken = default) =>
        _context.ProductTypes.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<BloodUnit>> ListPendingRetypeAsync(CancellationToken cancellationToken = default) =>
        await _context.BloodUnits
            .AsNoTracking()
            .Include(u => u.ProductType)
            .Where(u => u.Status == UnitStatus.Received && u.ProductType!.RequiresRetype)
            .OrderBy(u => u.CreatedUtc)
            .ToListAsync(cancellationToken);
}
