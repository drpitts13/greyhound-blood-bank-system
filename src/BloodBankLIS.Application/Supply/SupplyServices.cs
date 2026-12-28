using System.Globalization;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.Modifications;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Reporting;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Supply;

// ---- Supplies ----

public sealed record SupplyLotDto(long Id, string LotNumber, DateOnly? ExpiresOn, int QuantityOnHand, string? HoldReason, DueState State);

public sealed record SupplyItemDto(long Id, string Name, SupplyKind Kind, string UnitOfCount, string? Vendor, string? CatalogNumber, int ReorderPoint, int ReorderQuantity, bool IsActive, int Usable, bool IsLow, IReadOnlyList<SupplyLotDto> Lots);

public sealed record SaveSupplyItemRequest(string Name, SupplyKind Kind, string UnitOfCount, string? Vendor, string? CatalogNumber, int ReorderPoint, int ReorderQuantity, bool IsActive);

public sealed record ReceiveSupplyRequest(string LotNumber, DateOnly? ExpiresOn, int Quantity);

public sealed record MoveSupplyRequest(SupplyMoveKind Kind, int Quantity, string? Reason);

public sealed record SupplyMoveDto(DateTime MovedUtc, string MovedBy, SupplyMoveKind Kind, int Change, int QuantityAfter, string? Reason);

/// <summary>Bags, filters, reagents, and other supplies, counted by lot. Reagent quality control stays on its own page.</summary>
public sealed class SupplyService(IRepository<SupplyItem> items, IRepository<SupplyLot> lots, IRepository<SupplyMove> moves, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    /// <summary>Lots that expire within this many days are marked.</summary>
    private const int SoonDays = 30;

    private DateOnly Today => FacilityTime.Day(clock.UtcNow);

    public async Task<IReadOnlyList<SupplyItemDto>> ListAsync(CancellationToken ct = default)
    {
        var byItem = (await lots.ListAsync(l => l.QuantityOnHand > 0, ct)).ToLookup(l => l.SupplyItemId);
        return (await items.ListAsync(ct)).OrderBy(i => i.Name).Select(i =>
        {
            var usable = byItem[i.Id].Where(l => SupplyRule.IsUsable(l, Today)).Sum(l => l.QuantityOnHand);
            return new SupplyItemDto(i.Id, i.Name, i.Kind, i.UnitOfCount, i.Vendor, i.CatalogNumber, i.ReorderPoint, i.ReorderQuantity, i.IsActive, usable, SupplyRule.IsLow(i, usable),
                byItem[i.Id].OrderBy(l => l.ExpiresOn ?? DateOnly.MaxValue).ThenBy(l => l.Id).Select(l => new SupplyLotDto(l.Id, l.LotNumber, l.ExpiresOn, l.QuantityOnHand, l.HoldReason, l.ExpiresOn is { } day ? DueRule.State(day, Today, SoonDays) : DueState.Current)).ToList());
        }).ToList();
    }

    public async Task<IReadOnlyList<SupplyMoveDto>> MovesAsync(long lotId, CancellationToken ct = default) =>
        (await moves.ListAsync(m => m.SupplyLotId == lotId, ct)).OrderByDescending(m => m.Id).Select(m => new SupplyMoveDto(m.MovedUtc, m.MovedBy, m.Kind, m.Change, m.QuantityAfter, m.Reason)).ToList();

    public async Task<OperationResult<SupplyItem>> SaveAsync(long? id, SaveSupplyItemRequest request, CancellationToken ct = default)
    {
        var name = request.Name?.Trim() ?? "";
        if (name.Length == 0 || string.IsNullOrWhiteSpace(request.UnitOfCount)) return OperationResult<SupplyItem>.Fail("Enter a name and what one counted item is.");
        if (request.ReorderPoint < 0 || request.ReorderQuantity < 0) return OperationResult<SupplyItem>.Fail("Quantities cannot be negative.");
        if (await items.AnyAsync(i => i.Name == name && i.Id != (id ?? 0), ct)) return OperationResult<SupplyItem>.Fail("Another supply has that name.");
        var row = id is null ? new SupplyItem() : await items.GetByIdAsync(id.Value, ct);
        if (row is null) return OperationResult<SupplyItem>.Fail("Supply not found.");
        (row.Name, row.Kind, row.UnitOfCount, row.Vendor, row.CatalogNumber) = (name, request.Kind, request.UnitOfCount.Trim(), Optional.Text(request.Vendor), Optional.Text(request.CatalogNumber));
        (row.ReorderPoint, row.ReorderQuantity, row.IsActive) = (request.ReorderPoint, request.ReorderQuantity, request.IsActive);
        if (id is null) await items.AddAsync(row, ct);
        else items.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<SupplyItem>.Ok(row);
    }

    public async Task<OperationResult<SupplyLot>> ReceiveAsync(long itemId, ReceiveSupplyRequest request, CancellationToken ct = default)
    {
        if (await items.GetByIdAsync(itemId, ct) is not { IsActive: true }) return OperationResult<SupplyLot>.Fail("Choose a supply that is in use.");
        var number = request.LotNumber?.Trim().ToUpperInvariant() ?? "";
        if (number.Length == 0) return OperationResult<SupplyLot>.Fail("Enter the lot number.");
        if (request.Quantity is < 1 or > 100_000) return OperationResult<SupplyLot>.Fail("Enter how many arrived.");
        if (request.ExpiresOn < Today) return OperationResult<SupplyLot>.Fail("This lot has already expired.");
        var lot = await lots.FirstOrDefaultAsync(l => l.SupplyItemId == itemId && l.LotNumber == number, ct);
        if (lot is not null && lot.ExpiresOn != request.ExpiresOn) return OperationResult<SupplyLot>.Fail($"Lot {number} is on file with another expiration ({lot.ExpiresOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "none"}). Check the label.");
        if (lot is null)
        {
            lot = new SupplyLot { SupplyItemId = itemId, LotNumber = number, ExpiresOn = request.ExpiresOn };
            await lots.AddAsync(lot, ct);
        }

        return await ChangeAsync(lot, SupplyMoveKind.Received, request.Quantity, null, ct);
    }

    public async Task<OperationResult<SupplyLot>> MoveAsync(long lotId, MoveSupplyRequest request, CancellationToken ct = default)
    {
        if (await lots.GetByIdAsync(lotId, ct) is not { } lot) return OperationResult<SupplyLot>.Fail("Lot not found.");
        if (request.Kind == SupplyMoveKind.Received) return OperationResult<SupplyLot>.Fail("Choose what happened.");
        if (SupplyRule.TakeProblem(lot, request.Kind, request.Quantity, Today) is { } problem) return OperationResult<SupplyLot>.Fail(problem);
        if (request.Kind != SupplyMoveKind.Used && string.IsNullOrWhiteSpace(request.Reason)) return OperationResult<SupplyLot>.Fail("Give a reason.");
        return await ChangeAsync(lot, request.Kind, request.Kind == SupplyMoveKind.Counted ? request.Quantity - lot.QuantityOnHand : -request.Quantity, request.Reason, ct);
    }

    /// <summary>Puts a lot on hold, for example after a recall. A blank reason takes the hold off.</summary>
    public async Task<OperationResult<SupplyLot>> HoldAsync(long lotId, string? reason, CancellationToken ct = default)
    {
        if (await lots.GetByIdAsync(lotId, ct) is not { } lot) return OperationResult<SupplyLot>.Fail("Lot not found.");
        lot.HoldReason = Optional.Text(reason);
        lots.Update(lot);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<SupplyLot>.Ok(lot);
    }

    private async Task<OperationResult<SupplyLot>> ChangeAsync(SupplyLot lot, SupplyMoveKind kind, int change, string? reason, CancellationToken ct)
    {
        lot.QuantityOnHand += change;
        if (lot.Id != 0) lots.Update(lot);
        await moves.AddAsync(new SupplyMove { SupplyLot = lot, Kind = kind, Change = change, QuantityAfter = lot.QuantityOnHand, Reason = Optional.Text(reason), MovedUtc = clock.UtcNow, MovedBy = user.UserName }, ct);
        try
        {
            // The lot carries a row version, so two people taking the last items cannot both succeed.
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (InventoryConcurrency.AsFailure<SupplyLot>(ex) is not null)
        {
            return OperationResult<SupplyLot>.Fail("Someone else changed this lot. Refresh and try again.");
        }

        return OperationResult<SupplyLot>.Ok(lot);
    }
}

// ---- Temperature import ----

public sealed record MonitorColumns(string DeviceColumn, string TimeColumn, string ValueColumn, bool Fahrenheit, bool DayFirst, bool TimesAreUtc);

/// <param name="Columns">Null lets the server suggest them: those of the last file when they fit, else by name.</param>
/// <param name="Devices">The storage location of each device name in the file.</param>
public sealed record TemperatureFileRequest(string FileName, string Csv, MonitorColumns? Columns, IReadOnlyDictionary<string, long>? Devices);

public sealed record MonitorDeviceDto(string Name, long? LocationId, int Readings, DateTime? FirstUtc, DateTime? LastUtc, decimal? Lowest, decimal? Highest);

public sealed record TemperatureFilePreviewDto(IReadOnlyList<string> Headers, MonitorColumns Columns, IReadOnlyList<MonitorDeviceDto> Devices, int Rows, IReadOnlyList<string> Problems);

public sealed record TemperatureImportDto(long Id, string FileName, DateTime ImportedUtc, string ImportedBy, int Added, int AlreadyThere, int OutOfRange, int NotRead);

/// <summary>Reads a file exported from a refrigerator monitoring system. Out-of-range readings open deviations just as typed ones do.</summary>
public sealed class TemperatureImportService(
    IRepository<TemperatureImport> imports, IRepository<MonitorDevice> devices, IRepository<InventoryLocation> locations, StorageTemperatureService temperatures, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    public const int MaxRows = 5000;

    private sealed record Line(int Number, string Device, DateTime? Utc, decimal? Celsius);

    public async Task<IReadOnlyList<TemperatureImportDto>> ListAsync(CancellationToken ct = default) =>
        (await imports.ListAsync(ct)).OrderByDescending(i => i.Id).Take(20).Select(i => new TemperatureImportDto(i.Id, i.FileName, i.ImportedUtc, i.ImportedBy, i.Added, i.AlreadyThere, i.OutOfRange, i.NotRead)).ToList();

    /// <summary>Shows how the file would be read. Saves nothing.</summary>
    public async Task<OperationResult<TemperatureFilePreviewDto>> PreviewAsync(TemperatureFileRequest request, CancellationToken ct = default)
    {
        var read = await ReadAsync(request, ct);
        if (read.Error is not null) return OperationResult<TemperatureFilePreviewDto>.Fail(read.Error);
        var known = (await devices.ListAsync(ct)).ToDictionary(d => d.Name, d => d.InventoryLocationId, StringComparer.OrdinalIgnoreCase);
        var places = await locations.ListAsync(l => l.IsActive, ct);
        var rows = read.Lines.GroupBy(l => l.Device, StringComparer.OrdinalIgnoreCase).OrderBy(g => g.Key).Select(g =>
        {
            var good = g.Where(l => l.Utc is not null && l.Celsius is not null).ToList();
            long? place = known.TryGetValue(g.Key, out var id) ? id : places.FirstOrDefault(l => string.Equals(l.Code, g.Key, StringComparison.OrdinalIgnoreCase) || string.Equals(l.Name, g.Key, StringComparison.OrdinalIgnoreCase))?.Id;
            return new MonitorDeviceDto(g.Key, place, good.Count, good.Min(l => l.Utc), good.Max(l => l.Utc), good.Min(l => l.Celsius), good.Max(l => l.Celsius));
        }).ToList();
        return OperationResult<TemperatureFilePreviewDto>.Ok(new(read.Headers, read.Columns!, rows, read.Lines.Count, Problems(read.Lines, clock.UtcNow)));
    }

    public async Task<OperationResult<TemperatureImportDto>> ImportAsync(TemperatureFileRequest request, CancellationToken ct = default)
    {
        if (request.Columns is null || request.Devices is not { Count: > 0 }) return OperationResult<TemperatureImportDto>.Fail("Choose a storage location for at least one device.");
        var read = await ReadAsync(request, ct);
        if (read.Error is not null) return OperationResult<TemperatureImportDto>.Fail(read.Error);
        var chosen = new Dictionary<string, long>(request.Devices, StringComparer.OrdinalIgnoreCase);
        if (chosen.Values.Distinct().Count() != chosen.Count) return OperationResult<TemperatureImportDto>.Fail("Two devices in the file point at the same storage location.");
        var places = (await locations.ListAsync(l => l.IsActive, ct)).Select(l => l.Id).ToHashSet();
        if (chosen.Values.Any(id => !places.Contains(id))) return OperationResult<TemperatureImportDto>.Fail("One of the storage locations is not in use.");
        foreach (var (name, place) in chosen)
        {
            var device = await devices.FirstOrDefaultAsync(d => d.Name == name, ct);
            if (device is null) await devices.AddAsync(new MonitorDevice { Name = name, InventoryLocationId = place }, ct);
            else if (device.InventoryLocationId != place) { device.InventoryLocationId = place; devices.Update(device); }
        }

        var c = request.Columns;
        var batch = new TemperatureImport
        {
            FileName = request.FileName.Trim(), DeviceColumn = c.DeviceColumn, TimeColumn = c.TimeColumn, ValueColumn = c.ValueColumn, Fahrenheit = c.Fahrenheit, DayFirst = c.DayFirst, TimesAreUtc = c.TimesAreUtc,
            ImportedUtc = clock.UtcNow, ImportedBy = user.UserName
        };
        var usable = read.Lines.Where(l => chosen.ContainsKey(l.Device) && IsUsable(l, clock.UtcNow)).ToLookup(l => chosen[l.Device]);
        batch.NotRead = read.Lines.Count - usable.Sum(g => g.Count());
        await imports.AddAsync(batch, ct);
        foreach (var place in usable)
        {
            var (added, already, outside) = await temperatures.ImportAsync(place.Key, place.Select(l => (l.Utc!.Value, l.Celsius!.Value)).ToList(), $"{batch.FileName}, read in by {user.UserName}", ct);
            batch.Added += added;
            batch.AlreadyThere += already;
            batch.OutOfRange += outside;
        }

        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<TemperatureImportDto>.Ok(new(batch.Id, batch.FileName, batch.ImportedUtc, batch.ImportedBy, batch.Added, batch.AlreadyThere, batch.OutOfRange, batch.NotRead));
    }

    private static bool IsUsable(Line l, DateTime now) => l.Utc is { } t && l.Celsius is { } v && StorageTemperatureRule.IsPlausible(v) && !StorageTemperatureRule.IsInFuture(t, now);

    private static List<string> Problems(IReadOnlyList<Line> lines, DateTime now)
    {
        var bad = lines.Where(l => !IsUsable(l, now)).ToList();
        var shown = bad.Take(5).Select(l => $"Line {l.Number}: {(l.Utc is null ? "the time cannot be read" : l.Celsius is null ? "there is no temperature" : !StorageTemperatureRule.IsPlausible(l.Celsius.Value) ? $"{l.Celsius} °C is not believable" : "the time is in the future")}.").ToList();
        if (bad.Count > 5) shown.Add($"{bad.Count - 5} more lines cannot be read.");
        return shown;
    }

    private async Task<(string? Error, IReadOnlyList<string> Headers, MonitorColumns? Columns, IReadOnlyList<Line> Lines)> ReadAsync(TemperatureFileRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.FileName) || request.FileName.Length > 200) return ("Choose a file.", [], null, []);
        var text = request.Csv ?? "";
        // A tab or semicolon file reads the same way once its separator is a comma.
        var first = text.Split('\n', 2)[0];
        var separator = new[] { ',', ';', '\t' }.MaxBy(s => first.Count(ch => ch == s));
        var table = separator == ',' ? CsvReader.Parse(text) : text.Split('\n').Select(l => l.Trim('\r')).Where(l => l.Trim().Length > 0).Select(l => (IReadOnlyList<string>)l.Split(separator).Select(f => f.Trim().Trim('"')).ToList()).ToList();
        if (table.Count < 2) return ("The file has no readings.", [], null, []);
        if (table.Count - 1 > MaxRows) return ($"The file has {table.Count - 1} readings. Export at most {MaxRows} at a time.", [], null, []);
        var headers = table[0].Select(h => h.Trim()).ToList();
        var last = (await imports.ListAsync(ct)).MaxBy(i => i.Id);
        var columns = request.Columns ?? (last is not null && headers.Contains(last.DeviceColumn) && headers.Contains(last.TimeColumn) && headers.Contains(last.ValueColumn)
            ? new MonitorColumns(last.DeviceColumn, last.TimeColumn, last.ValueColumn, last.Fahrenheit, last.DayFirst, last.TimesAreUtc)
            : Suggest(headers));
        var (d, t, v) = (headers.IndexOf(columns.DeviceColumn), headers.IndexOf(columns.TimeColumn), headers.IndexOf(columns.ValueColumn));
        if (d < 0 || t < 0 || v < 0) return ("Choose the device, time, and temperature columns.", headers, columns, []);
        string Cell(IReadOnlyList<string> row, int i) => i < row.Count ? row[i].Trim() : "";
        return (null, headers, columns, table.Skip(1).Select((row, i) => new Line(i + 2, Cell(row, d), MonitorFileRule.ReadTimeUtc(Cell(row, t), columns.DayFirst, columns.TimesAreUtc),
            MonitorFileRule.ReadValue(Cell(row, v)) is { } value ? MonitorFileRule.ToCelsius(value, columns.Fahrenheit) : null)).Where(l => l.Device.Length > 0).ToList());
    }

    private static MonitorColumns Suggest(IReadOnlyList<string> headers)
    {
        var value = MonitorFileRule.Guess(headers, "temp", "reading", "value") ?? headers[^1];
        return new(MonitorFileRule.Guess(headers, "device", "sensor", "probe", "location", "name") ?? headers[0], MonitorFileRule.Guess(headers, "time", "date") ?? headers[Math.Min(1, headers.Count - 1)], value,
            value.Contains("°F", StringComparison.OrdinalIgnoreCase) || value.Contains("fahrenheit", StringComparison.OrdinalIgnoreCase) || value.Contains("(F)", StringComparison.OrdinalIgnoreCase), false, false);
    }
}

// ---- Run log ----

public sealed record RecordRunRequest(
    ModificationType Type, long EquipmentId, string LoadNumber, DateTime StartedUtc, DateTime EndedUtc, string OperatorName, string? Settings, bool Passed, string? Notes, IReadOnlyList<string> Units,
    string? SupplyDescription = null, string? SupplyLot = null);

public sealed record RunUnitDto(long UnitId, string UnitNumber, bool Changed, string? Problem);

public sealed record RunDto(long Id, ModificationType Type, string Device, string LoadNumber, DateTime StartedUtc, DateTime EndedUtc, string OperatorName, string? Settings, bool Passed, string? Notes, string RecordedBy, IReadOnlyList<RunUnitDto> Units);

/// <summary>One entry for a whole load: the device, the check, the operator, and the change on every unit in it.</summary>
public sealed class ModificationRunService(
    IRepository<ModificationRun> runs, IRepository<ModificationRunUnit> runUnits, IRepository<Equipment> equipment, IRepository<BloodUnit> units, BloodProductModificationService modify, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    public async Task<IReadOnlyList<RunDto>> ListAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var (start, end) = (FacilityTime.StartOfDayUtc(from), FacilityTime.StartOfDayUtc(to.AddDays(1)));
        return await MapAsync(await runs.ListAsync(r => r.StartedUtc >= start && r.StartedUtc < end, ct), ct);
    }

    public async Task<OperationResult<RunDto>> RecordAsync(RecordRunRequest request, CancellationToken ct = default)
    {
        var typed = (request.Units ?? []).Select(ScanTextRule.Clean).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var run = new ModificationRun
        {
            Type = request.Type, EquipmentId = request.EquipmentId, LoadNumber = request.LoadNumber?.Trim() ?? "", StartedUtc = request.StartedUtc, EndedUtc = request.EndedUtc, OperatorName = request.OperatorName?.Trim() ?? "",
            Settings = Optional.Text(request.Settings), Passed = request.Passed, Notes = Optional.Text(request.Notes), RecordedBy = user.UserName
        };
        if (ModificationRunRule.Problem(run, typed.Count, clock.UtcNow) is { } problem) return OperationResult<RunDto>.Fail(problem);
        if (await equipment.GetByIdAsync(request.EquipmentId, ct) is not { } device) return OperationResult<RunDto>.Fail("Choose the device.");
        if (!device.IsActive || device.OutOfServiceUtc is not null) return OperationResult<RunDto>.Fail($"{device.Name} is not in service.");
        if (await runs.AnyAsync(r => r.EquipmentId == device.Id && r.LoadNumber == run.LoadNumber, ct)) return OperationResult<RunDto>.Fail($"Load {run.LoadNumber} is already recorded for {device.Name}.");

        // Every unit is checked before any is changed.
        var (chosen, problems) = (new List<(BloodUnit Unit, long RuleId)>(), new List<string>());
        foreach (var text in typed)
        {
            var (unit, several) = await UnitTextLookup.FindAsync(units, text, u => StorageTemperatureRule.StoredStatuses.Contains(u.Status), ct);
            if (unit is null) { problems.Add(several.Count > 0 ? $"{text} covers several products: {string.Join(", ", several)}. Type the one in the load." : $"{text} matches no unit on file."); continue; }
            if (chosen.Any(x => x.Unit.Id == unit.Id)) continue;
            var rules = (await modify.GetEligibleModificationsAsync(unit.Id, ct)).Where(r => r.ModificationType == request.Type && r.IsAvailable).ToList();
            if (rules.Count == 1) chosen.Add((unit, rules[0].RuleId));
            else problems.Add(rules.Count == 0 ? $"{unit.UnitNumber} ({unit.Status}) has no active rule for this work." : $"{unit.UnitNumber} has more than one rule for this work. Use Modify Products for it.");
        }

        if (problems.Count > 0) return OperationResult<RunDto>.Fail(string.Join(" ", problems));
        await runs.AddAsync(run, ct);
        foreach (var (unit, ruleId) in chosen)
        {
            var row = new ModificationRunUnit { ModificationRun = run, BloodUnitId = unit.Id };
            if (run.Passed)
            {
                var done = await modify.ApplySingleAsync(unit.Id, new PerformSingleModificationRequest(ruleId, null, $"{device.Name}, load {run.LoadNumber}", null, request.SupplyDescription, request.SupplyLot), ct);
                if (done.Succeeded) row.UnitModificationId = done.Modification!.Id;
                else row.Problem = Shorten(done.Error ?? string.Join(" ", done.Evaluation!.HardStops.Select(r => r.Message)));
            }

            await runUnits.AddAsync(row, ct);
            await unitOfWork.SaveChangesAsync(ct);
        }

        return OperationResult<RunDto>.Ok((await MapAsync([run], ct))[0]);
    }

    private static string Shorten(string text) => text.Length <= 500 ? text : text[..500];

    private async Task<IReadOnlyList<RunDto>> MapAsync(IReadOnlyList<ModificationRun> rows, CancellationToken ct)
    {
        var ids = rows.Select(r => r.Id).ToList();
        var parts = await runUnits.ListAsync(u => ids.Contains(u.ModificationRunId), ct);
        var unitIds = parts.Select(p => p.BloodUnitId).Distinct().ToList();
        var numbers = (await units.ListAsync(u => unitIds.Contains(u.Id), ct)).ToDictionary(u => u.Id, u => u.UnitNumber);
        var names = (await equipment.ListAsync(ct)).ToDictionary(e => e.Id, e => e.Name);
        var byRun = parts.ToLookup(p => p.ModificationRunId);
        return rows.OrderByDescending(r => r.StartedUtc).Select(r => new RunDto(r.Id, r.Type, names.GetValueOrDefault(r.EquipmentId, "Unknown"), r.LoadNumber, r.StartedUtc, r.EndedUtc, r.OperatorName, r.Settings, r.Passed, r.Notes, r.RecordedBy,
            byRun[r.Id].Select(p => new RunUnitDto(p.BloodUnitId, numbers.GetValueOrDefault(p.BloodUnitId, "Unknown"), p.UnitModificationId is not null, p.Problem)).ToList())).ToList();
    }
}
