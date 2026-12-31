using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Operations;

public sealed record StartCountRequest(long LocationId);

public sealed record CountSummaryDto(long Id, string LocationName, DateTime StartedUtc, string StartedBy, DateTime? ClosedUtc, string? ClosedBy, int Scanned, int Differences, string? Comment);

public sealed record CountRowDto(CountOutcome Outcome, long? UnitId, string UnitText, string? ProductName, UnitStatus? Status, string? Detail);

public sealed record CountDetailDto(long Id, long LocationId, string LocationName, DateTime StartedUtc, string StartedBy, DateTime? ClosedUtc, string? ClosedBy, string? Comment, int Expected, IReadOnlyList<CountRowDto> Rows);

public sealed record CountScanResult(CountOutcome Outcome, string Message);

/// <summary>
/// Counts one storage location by scanning. The count changes no unit: staff correct each difference
/// with the usual transfer or missing action, and the closed count keeps what was found.
/// </summary>
public sealed class InventoryCountService(
    IRepository<InventoryCount> counts, IRepository<InventoryCountScan> scans, IRepository<InventoryCountLine> lines, IRepository<BloodUnit> units, IRepository<ProductType> products,
    IRepository<InventoryLocation> locations, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<CountSummaryDto>> ListAsync(CancellationToken ct = default)
    {
        var rows = await counts.PageAsync(q => q.OrderBy(c => c.ClosedUtc != null).ThenByDescending(c => c.StartedUtc), 0, 50, ct);
        var ids = rows.Select(r => r.Id).ToList();
        var scanned = (await scans.ListAsync(s => ids.Contains(s.CountId), ct)).ToLookup(s => s.CountId);
        var found = (await lines.ListAsync(l => ids.Contains(l.CountId) && l.Outcome != CountOutcome.Found, ct)).ToLookup(l => l.CountId);
        var names = (await locations.ListAsync(ct)).ToDictionary(l => l.Id, l => l.Name);
        return rows.Select(r => new CountSummaryDto(r.Id, names.GetValueOrDefault(r.LocationId, "—"), r.StartedUtc, r.StartedBy, r.ClosedUtc, r.ClosedBy, scanned[r.Id].Count(), found[r.Id].Count(), r.Comment)).ToList();
    }

    public async Task<OperationResult<InventoryCount>> StartAsync(StartCountRequest request, CancellationToken ct = default)
    {
        if (await locations.GetByIdAsync(request.LocationId, ct) is not { IsActive: true }) return OperationResult<InventoryCount>.Fail("Choose a location that is in use.");
        if (await counts.AnyAsync(c => c.LocationId == request.LocationId && c.ClosedUtc == null, ct)) return OperationResult<InventoryCount>.Fail("A count of this location is already open.");
        var row = new InventoryCount { LocationId = request.LocationId, StartedUtc = clock.UtcNow, StartedBy = currentUser.UserName };
        await counts.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<InventoryCount>.Ok(row);
    }

    public async Task<OperationResult<CountScanResult>> ScanAsync(long countId, string? text, CancellationToken ct = default)
    {
        var count = await counts.GetByIdAsync(countId, ct);
        if (count is null || count.ClosedUtc is not null) return OperationResult<CountScanResult>.Fail("This count is closed.");
        var typed = ScanTextRule.Clean(text);
        if (typed.Length is 0 or > 100) return OperationResult<CountScanResult>.Fail("Scan or type a unit number.");
        var (unit, several) = await ResolveAsync(typed, count.LocationId, ct);
        if (several.Count > 0) return OperationResult<CountScanResult>.Fail($"Several products share that donation number. Type the one you have: {string.Join(", ", several)}");
        var already = unit is null
            ? await scans.AnyAsync(s => s.CountId == countId && s.Text == typed, ct)
            : await scans.AnyAsync(s => s.CountId == countId && s.BloodProductId == unit.Id, ct);
        if (already) return OperationResult<CountScanResult>.Fail("Already scanned in this count.");

        await scans.AddAsync(new InventoryCountScan { CountId = countId, Text = typed, BloodProductId = unit?.Id, ScannedUtc = clock.UtcNow, ScannedBy = currentUser.UserName }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        var outcome = InventoryCountRule.ForScan(Facts(unit), count.LocationId);
        return OperationResult<CountScanResult>.Ok(new(outcome, outcome switch
        {
            CountOutcome.Found => $"{unit!.UnitNumber} counted.",
            CountOutcome.WrongLocation => $"{unit!.UnitNumber} is recorded somewhere else.",
            CountOutcome.NotInStock => $"{unit!.UnitNumber} is recorded as {unit.Status}. Do not use it until this is explained.",
            _ => $"{typed} matches no unit on file."
        }));
    }

    public async Task<CountDetailDto?> GetAsync(long id, CancellationToken ct = default)
    {
        var count = await counts.GetByIdAsync(id, ct);
        if (count is null) return null;
        var names = (await locations.ListAsync(ct)).ToDictionary(l => l.Id, l => l.Name);
        var rows = count.ClosedUtc is null ? await CompareAsync(count, names, ct) : await SavedAsync(id, ct);
        return new(id, count.LocationId, names.GetValueOrDefault(count.LocationId, "—"), count.StartedUtc, count.StartedBy, count.ClosedUtc, count.ClosedBy, count.Comment,
            rows.Count(r => r.Outcome is CountOutcome.Found or CountOutcome.Missing), rows);
    }

    public async Task<OperationResult<InventoryCount>> CloseAsync(long id, string? comment, CancellationToken ct = default)
    {
        var count = await counts.GetByIdAsync(id, ct);
        if (count is null || count.ClosedUtc is not null) return OperationResult<InventoryCount>.Fail("This count is closed.");
        var names = (await locations.ListAsync(ct)).ToDictionary(l => l.Id, l => l.Name);
        var rows = await CompareAsync(count, names, ct);
        if (rows.Any(r => r.Outcome != CountOutcome.Found) && string.IsNullOrWhiteSpace(comment)) return OperationResult<InventoryCount>.Fail("This count has differences. Say what was found or done about them.");
        foreach (var row in rows)
        {
            await lines.AddAsync(new InventoryCountLine { CountId = id, BloodProductId = row.UnitId, UnitText = row.UnitText, Outcome = row.Outcome, Detail = row.Detail }, ct);
        }

        (count.ClosedUtc, count.ClosedBy, count.Comment) = (clock.UtcNow, currentUser.UserName, Optional.Text(comment));
        counts.Update(count);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<InventoryCount>.Ok(count);
    }

    private static InventoryCountRule.UnitFacts? Facts(BloodUnit? unit) => unit is null ? null : new(unit.Id, unit.Status, unit.CurrentLocationId);

    private Task<(BloodUnit? Unit, IReadOnlyList<string> Several)> ResolveAsync(string typed, long locationId, CancellationToken ct) =>
        Supply.UnitTextLookup.FindAsync(units, typed, u => InventoryCountRule.ForScan(Facts(u), locationId) == CountOutcome.Found, ct);

    private async Task<IReadOnlyList<CountRowDto>> CompareAsync(InventoryCount count, IReadOnlyDictionary<long, string> names, CancellationToken ct)
    {
        var inHouse = InventoryCountRule.InHouse;
        var expected = await units.ListAsync(u => u.CurrentLocationId == count.LocationId && inHouse.Contains(u.Status), ct);
        var scanned = await scans.ListAsync(s => s.CountId == count.Id, ct);
        var scannedIds = scanned.Where(s => s.BloodProductId is not null).Select(s => s.BloodProductId!.Value).ToHashSet();
        var others = await units.ListAsync(u => scannedIds.Contains(u.Id), ct);
        var byId = expected.Concat(others).DistinctBy(u => u.Id).ToDictionary(u => u.Id);
        var productNames = (await products.ListAsync(ct)).ToDictionary(p => p.Id, p => p.Name);
        CountRowDto Row(CountOutcome outcome, BloodUnit u, string? detail) => new(outcome, u.Id, u.UnitNumber, productNames.GetValueOrDefault(u.ProductTypeId), u.Status, detail);

        var rows = expected.Where(u => !scannedIds.Contains(u.Id)).Select(u => Row(CountOutcome.Missing, u, "Not scanned")).ToList();
        foreach (var scan in scanned)
        {
            var unit = scan.BloodProductId is long id ? byId.GetValueOrDefault(id) : null;
            var outcome = InventoryCountRule.ForScan(Facts(unit), count.LocationId);
            rows.Add(unit is null
                ? new(CountOutcome.NotRecognized, null, scan.Text, null, null, "No unit on file")
                : Row(outcome, unit, outcome switch
                {
                    CountOutcome.WrongLocation => $"Recorded at {(unit.CurrentLocationId is long at ? names.GetValueOrDefault(at, "—") : "no location")}",
                    CountOutcome.NotInStock => $"Recorded as {unit.Status}",
                    _ => null
                }));
        }

        return rows.OrderBy(r => r.Outcome == CountOutcome.Found).ThenBy(r => r.Outcome).ThenBy(r => r.UnitText).ToList();
    }

    private async Task<IReadOnlyList<CountRowDto>> SavedAsync(long id, CancellationToken ct)
    {
        var saved = await lines.ListAsync(l => l.CountId == id, ct);
        var ids = saved.Where(l => l.BloodProductId is not null).Select(l => l.BloodProductId!.Value).ToList();
        var byId = (await units.ListAsync(u => ids.Contains(u.Id), ct)).ToDictionary(u => u.Id);
        var productNames = (await products.ListAsync(ct)).ToDictionary(p => p.Id, p => p.Name);
        return saved.OrderBy(l => l.Outcome == CountOutcome.Found).ThenBy(l => l.Outcome).ThenBy(l => l.UnitText).Select(l =>
        {
            var unit = l.BloodProductId is long unitId ? byId.GetValueOrDefault(unitId) : null;
            return new CountRowDto(l.Outcome, l.BloodProductId, l.UnitText, unit is null ? null : productNames.GetValueOrDefault(unit.ProductTypeId), unit?.Status, l.Detail);
        }).ToList();
    }
}

public sealed record ParForecastRowDto(long ProductTypeId, string ProductCode, string ProductName, AboGroup Abo, int Used, decimal UsedPerDay, int BusiestDay, int OnHand, int? CurrentPar, int SuggestedPar);

public sealed record ParForecastDto(int DaysOfHistory, int DaysOfStock, IReadOnlyList<ParForecastRowDto> Rows);

/// <summary>Suggests par levels from how many units were issued and not returned. Someone must accept each suggestion.</summary>
public sealed class ParForecastService(IRepository<Issue> issues, IRepository<BloodUnit> units, IRepository<ProductType> products, IRepository<MinimumStockLevel> pars, FacilityPolicyService policy, IClock clock)
{
    /// <summary>Blank values use the facility's own settings.</summary>
    public async Task<OperationResult<ParForecastDto>> ForecastAsync(int? days, int? cover, CancellationToken ct = default)
    {
        var daysOfHistory = days ?? await policy.GetForecastDaysAsync(ct);
        var daysOfStock = cover ?? await policy.GetParCoverDaysAsync(ct);
        if (daysOfHistory is < 7 or > 366 || daysOfStock is < 1 or > 60) return OperationResult<ParForecastDto>.Fail("Use 7 to 366 days of history and 1 to 60 days of stock.");
        var from = clock.UtcNow.AddDays(-daysOfHistory);
        var used = await issues.ListAsync(i => i.IssuedUtc >= from && i.Status != IssueStatus.Returned, ct);
        var ids = used.Select(i => i.BloodProductId).Distinct().ToList();
        var unitOf = (await units.ListAsync(u => ids.Contains(u.Id), ct)).ToDictionary(u => u.Id);
        var onHand = (await units.ListAsync(u => u.Status == UnitStatus.Available, ct)).GroupBy(u => (u.ProductTypeId, u.Abo)).ToDictionary(g => g.Key, g => g.Count());
        var productOf = (await products.ListAsync(ct)).ToDictionary(p => p.Id);
        var parOf = (await pars.ListAsync(p => p.Abo != null && p.RhD == null, ct)).ToDictionary(p => (p.ProductTypeId, p.Abo!.Value), p => p.MinimumAvailable);
        IReadOnlyList<ParForecastRowDto> rows = used.Where(i => unitOf.ContainsKey(i.BloodProductId))
            .GroupBy(i => (unitOf[i.BloodProductId].ProductTypeId, unitOf[i.BloodProductId].Abo))
            .Where(g => productOf.GetValueOrDefault(g.Key.ProductTypeId)?.IsActive == true)
            .Select(g =>
            {
                var product = productOf[g.Key.ProductTypeId];
                return new ParForecastRowDto(product.Id, product.ProductCode, product.Name, g.Key.Abo, g.Count(), Math.Round((decimal)g.Count() / daysOfHistory, 2), g.GroupBy(i => i.IssuedUtc.Date).Max(d => d.Count()),
                    onHand.GetValueOrDefault(g.Key), parOf.TryGetValue(g.Key, out var par) ? par : null, ParForecastRule.Suggest(g.Count(), daysOfHistory, daysOfStock));
            })
            .OrderBy(r => r.ProductName).ThenBy(r => r.Abo).ToList();
        return OperationResult<ParForecastDto>.Ok(new(daysOfHistory, daysOfStock, rows));
    }
}

/// <summary>Units ready to use. Free units have no patient; short-dated ones expire within the board's hours.</summary>
public sealed record StockCellDto(AboGroup Abo, RhType RhD, int Free, int Reserved, int ExpiringSoon);

public sealed record StockRowDto(long ProductTypeId, string ProductCode, string ProductName, IReadOnlyList<StockCellDto> Cells);

public sealed record StockGridDto(int SoonHours, IReadOnlyList<StockRowDto> Rows);

/// <summary>Available, unexpired units by product and blood type.</summary>
public sealed class StockGridService(IRepository<BloodUnit> units, IRepository<ProductType> products, IRepository<Allocation> allocations, IClock clock)
{
    private const int SoonHours = 72;

    public async Task<StockGridDto> GetAsync(CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var soon = now.AddHours(SoonHours);
        var ready = await units.ListAsync(u => u.Status == UnitStatus.Available && u.ExpiresUtc > now, ct);
        var held = (await allocations.ListAsync(a => a.Status == AllocationStatus.Reserved, ct)).Select(a => a.BloodProductId).ToHashSet();
        var productOf = (await products.ListAsync(ct)).ToDictionary(p => p.Id);
        IReadOnlyList<StockRowDto> rows = ready.GroupBy(u => u.ProductTypeId).Where(g => productOf.ContainsKey(g.Key))
            .Select(g => new StockRowDto(g.Key, productOf[g.Key].ProductCode, productOf[g.Key].Name, g.GroupBy(u => (u.Abo, u.RhD))
                .Select(c => new StockCellDto(c.Key.Abo, c.Key.RhD, c.Count(u => !held.Contains(u.Id)), c.Count(u => held.Contains(u.Id)), c.Count(u => u.ExpiresUtc <= soon))).ToList()))
            .OrderBy(x => x.ProductName).ToList();
        return new(SoonHours, rows);
    }
}

public sealed record DonationListRequest(string Text, string? Reason);

public sealed record DonationListRowDto(string Din, bool Found, IReadOnlyList<string> Units, int Recipients, bool Recalled, string? Problem);

public sealed record DonationListResult(IReadOnlyList<DonationListRowDto> Rows, IReadOnlyList<string> Unreadable);

/// <summary>Checks or recalls every donation number on a supplier's list, each through the normal lookback recall.</summary>
public sealed class DonationListService(LookbackService lookback)
{
    public async Task<OperationResult<DonationListResult>> RunAsync(DonationListRequest request, bool recall, CancellationToken ct = default)
    {
        var (numbers, unreadable) = DonationListRule.Parse(request.Text);
        if (numbers.Count == 0) return OperationResult<DonationListResult>.Fail("No 13-character donation numbers were found. Put one on each line.");
        if (numbers.Count > DonationListRule.Most) return OperationResult<DonationListResult>.Fail($"Send up to {DonationListRule.Most} donation numbers at a time.");
        if (recall && string.IsNullOrWhiteSpace(request.Reason)) return OperationResult<DonationListResult>.Fail("Give a reason for the recall.");
        if (recall && unreadable.Count > 0) return OperationResult<DonationListResult>.Fail($"Correct or remove the lines that are not donation numbers first: {string.Join(", ", unreadable.Take(5))}");
        var rows = new List<DonationListRowDto>();
        foreach (var din in numbers)
        {
            var find = await lookback.FindByDinAsync(din, ct);
            if (!find.Succeeded) return OperationResult<DonationListResult>.Fail(find.Error!);
            var report = find.Value!;
            string? problem = null;
            if (recall && report.Units.Count > 0)
            {
                var done = await lookback.RecallByDinAsync(din, request.Reason!, ct);
                if (done.Succeeded) report = done.Value!;
                else problem = done.Error;
            }

            rows.Add(new(din, report.Units.Count > 0, report.Units.Select(u => $"{u.UnitNumber} ({u.Status})").ToList(),
                report.Recipients.Select(r => r.PatientId).Distinct().Count(), recall && report.Units.Count > 0 && problem is null, problem));
        }

        return OperationResult<DonationListResult>.Ok(new(rows, unreadable));
    }
}

public sealed record BatchTransferRequest(IReadOnlyList<long> UnitIds, long LocationId, string? Reason);

public sealed record BatchQuarantineRequest(IReadOnlyList<long> UnitIds, UnitQuarantineReason ReasonCode, string? Notes);

public sealed record BatchDiscardRequest(IReadOnlyList<long> UnitIds, string ReasonCode, string? Comment, string? SecondVerifier);

public sealed record CreatedId(long Id);

public sealed record ReturnDerivativeBody(int Quantity, string Reason);
