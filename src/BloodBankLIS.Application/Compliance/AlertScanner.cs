using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Compliance;

/// <summary>
/// Turns existing worklists into alerts. It reads par shortfalls, near-expiry units,
/// and reagent QC work, and changes nothing on those records.
/// </summary>
public sealed class AlertScanner
{
    private readonly AlertService _alerts;
    private readonly StockParService _par;
    private readonly InventoryService _inventory;
    private readonly ReagentQcService _reagents;
    private readonly TestWorklistService? _worklist;
    private readonly CriticalResultService? _critical;
    private readonly ReferenceSendOutService? _sendOuts;

    public AlertScanner(AlertService alerts, StockParService par, InventoryService inventory, ReagentQcService reagents,
        TestWorklistService? worklist = null, CriticalResultService? critical = null, ReferenceSendOutService? sendOuts = null)
    {
        _alerts = alerts;
        _par = par;
        _inventory = inventory;
        _reagents = reagents;
        _worklist = worklist;
        _critical = critical;
        _sendOuts = sendOuts;
    }

    public async Task<(int Raised, int Resolved)> ScanAsync(CancellationToken ct = default)
    {
        var raised = 0;
        var resolved = 0;

        var par = (await _par.ListAsync(ct))
            .Where(row => row.Shortfall > 0)
            .Select(row => new AlertCandidate(
                AlertRule.ParShortage,
                $"PAR:{row.ParId}",
                AlertSeverity.Warning,
                $"Below par: {row.ProductCode}{(row.Abo is null ? "" : $" group {row.Abo}")}",
                $"{row.OnHand} available against a minimum of {row.MinimumAvailable} (short {row.Shortfall}).",
                "/inventory/par"))
            .ToList();
        Add(await _alerts.SyncAsync(AlertRule.ParShortage, par, ct));

        var nearExpiry = (await _inventory.ListNearExpiryAsync(ct))
            .Select(unit => new AlertCandidate(
                AlertRule.NearExpiry,
                $"NEAREXP:{unit.UnitId}",
                AlertSeverity.Info,
                $"Near expiry: {unit.UnitNumber}",
                $"Expires {unit.ExpiresUtc:yyyy-MM-dd HH:mm} UTC at {unit.LocationLabel}.",
                $"/inventory/units/{unit.UnitId}"))
            .ToList();
        Add(await _alerts.SyncAsync(AlertRule.NearExpiry, nearExpiry, ct));

        var qc = (await _reagents.ListWorkAsync(ct))
            .Select(item => new AlertCandidate(
                AlertRule.ReagentQc,
                $"QC:{item.Kind}:{item.LotId}:{item.QcId}",
                item.Kind == ReagentQcWorklistRule.Failed ? AlertSeverity.Critical : AlertSeverity.Warning,
                $"Reagent QC {item.Kind.ToLowerInvariant()}: lot {item.LotNumber}",
                item.Message,
                "/reagents"))
            .ToList();
        Add(await _alerts.SyncAsync(AlertRule.ReagentQc, qc, ct));

        if (_worklist is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.TestOverdue, (await _worklist.ListOverdueAsync(ct))
                .Select(item => new AlertCandidate(
                    AlertRule.TestOverdue,
                    $"TAT:{item.OrderLineId}",
                    TurnaroundRule.IsRush(item.Priority) ? AlertSeverity.Critical : AlertSeverity.Warning,
                    $"Test overdue: {item.TestCode} on {item.AccessionNumber}",
                    $"{item.Priority} order {item.OrderNumber} was due {item.DueUtc:yyyy-MM-dd HH:mm} UTC.",
                    "/test-worklist"))
                .ToList(), ct));
        }

        if (_critical is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.CriticalResult, (await _critical.ListOutstandingAsync(ct))
                .Select(item => new AlertCandidate(
                    AlertRule.CriticalResult,
                    $"CRIT:{item.SourceType}:{item.SourceId}:{item.RuleName}",
                    AlertSeverity.Critical,
                    $"Critical result not called: {item.RuleName}",
                    $"MRN {item.Mrn}, resulted {item.ResultUtc:yyyy-MM-dd HH:mm} UTC.",
                    "/critical-results"))
                .ToList(), ct));
        }

        if (_sendOuts is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.SendOutOverdue, (await _sendOuts.ListOverdueAsync(ct))
                .Select(item => new AlertCandidate(
                    AlertRule.SendOutOverdue,
                    $"SENDOUT:{item.Id}",
                    AlertSeverity.Warning,
                    $"Reference lab report overdue: {item.AccessionNumber}",
                    $"{item.LaboratoryName} was due {item.DueUtc:yyyy-MM-dd HH:mm} UTC.",
                    "/send-outs"))
                .ToList(), ct));
        }

        return (raised, resolved);

        void Add((int Raised, int Resolved) result)
        {
            raised += result.Raised;
            resolved += result.Resolved;
        }
    }

    /// <summary>Event alert after the scheduled expiration sweep moved units to Expired.</summary>
    public Task<bool> RaiseUnitsExpiredAsync(int count, DateTime sweptUtc, CancellationToken ct = default) =>
        count <= 0
            ? Task.FromResult(false)
            : _alerts.RaiseAsync(new AlertCandidate(
                AlertRule.UnitsExpired,
                $"EXPIRED:{sweptUtc:yyyyMMddHHmmss}",
                AlertSeverity.Warning,
                $"{count} unit(s) expired",
                $"The scheduled sweep moved {count} unit(s) to Expired at {sweptUtc:yyyy-MM-dd HH:mm} UTC. Remove them from storage.",
                "/inventory?status=Expired"), ct);
}
