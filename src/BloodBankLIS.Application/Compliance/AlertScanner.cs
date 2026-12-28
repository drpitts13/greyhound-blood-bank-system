using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Audit;
using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Desk;
using BloodBankLIS.Application.Supply;
using BloodBankLIS.Application.Quality;
using BloodBankLIS.Application.Reporting;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Application.Specimens;
using BloodBankLIS.Application.Workspace;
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
    private readonly CoolerService? _coolers;
    private readonly PickupRequestService? _pickups;
    private readonly DerivativeService? _derivatives;
    private readonly DeviationCapaService? _capa;
    private readonly EquipmentService? _equipment;
    private readonly CompetencyService? _competency;
    private readonly ReportScheduleService? _schedules;
    private readonly IInterfaceHealth? _interfaces;
    private readonly AuditChainService? _chain;
    private readonly StaffTaskService? _staffTasks;
    private readonly SpecimenFollowUpService? _specimens;
    private readonly HoldService? _holds;
    private readonly SupplyService? _supplies;
    private readonly StandingOrderService? _standing;
    private readonly QualityWatchService? _quality;
    private readonly Governance.AdminWatchService? _admin;

    public AlertScanner(AlertService alerts, StockParService par, InventoryService inventory, ReagentQcService reagents,
        TestWorklistService? worklist = null, CriticalResultService? critical = null, ReferenceSendOutService? sendOuts = null,
        CoolerService? coolers = null, PickupRequestService? pickups = null, DerivativeService? derivatives = null,
        DeviationCapaService? capa = null, EquipmentService? equipment = null, CompetencyService? competency = null, ReportScheduleService? schedules = null, IInterfaceHealth? interfaces = null, AuditChainService? chain = null, StaffTaskService? staffTasks = null, SpecimenFollowUpService? specimens = null, HoldService? holds = null, SupplyService? supplies = null, StandingOrderService? standing = null, QualityWatchService? quality = null,
        Governance.AdminWatchService? admin = null)
    {
        _alerts = alerts;
        _par = par;
        _inventory = inventory;
        _reagents = reagents;
        _worklist = worklist;
        _critical = critical;
        _sendOuts = sendOuts;
        _coolers = coolers;
        _pickups = pickups;
        _derivatives = derivatives;
        _capa = capa;
        _equipment = equipment;
        _competency = competency;
        _schedules = schedules;
        _interfaces = interfaces;
        _chain = chain;
        _staffTasks = staffTasks;
        _specimens = specimens;
        _holds = holds;
        _supplies = supplies;
        _standing = standing;
        _quality = quality;
        _admin = admin;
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
                $"Expires {unit.ExpiresUtc.FacilityStamp()} at {unit.LocationLabel}.",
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
                    $"{item.Priority} order {item.OrderNumber} was due {item.DueUtc.FacilityStamp()}.",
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
                    $"MRN {item.Mrn}, resulted {item.ResultUtc.FacilityStamp()}.",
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
                    $"{item.LaboratoryName} was due {item.DueUtc.FacilityStamp()}.",
                    "/send-outs"))
                .ToList(), ct));
        }

        if (_coolers is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.CoolerOverdue, (await _coolers.ListAsync(ct)).Where(c => c.IsOverdue)
                .Select(c => new AlertCandidate(
                    AlertRule.CoolerOverdue,
                    $"COOLER:{c.TripId}",
                    AlertSeverity.Critical,
                    $"Cooler {c.Code} is past its hold time",
                    $"Sent to {c.Destination}. It was due back {c.DueUtc.FacilityStamp()}.",
                    "/coolers"))
                .ToList(), ct));
        }

        if (_pickups is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.PickupLate, (await _pickups.ListAsync(closed: false, ct)).Where(p => p.IsLate)
                .Select(p => new AlertCandidate(
                    AlertRule.PickupLate,
                    $"PICKUP:{p.Id}",
                    AlertSeverity.Warning,
                    $"Blood pickup is late: {p.Destination}",
                    $"MRN {p.Mrn}, needed by {p.NeededByUtc.FacilityStamp()}.",
                    "/pickups"))
                .ToList(), ct));
        }

        if (_derivatives is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.DerivativeLow, (await _derivatives.ListAsync(includeInactive: false, ct)).Where(p => p.IsLow)
                .Select(p => new AlertCandidate(
                    AlertRule.DerivativeLow,
                    $"DERIV:{p.Id}",
                    AlertSeverity.Warning,
                    $"Low stock: {p.Name}",
                    $"{p.UsableOnHand} on hand, minimum {p.MinimumOnHand}.",
                    "/derivatives"))
                .ToList(), ct));
        }

        if (_capa is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.CapaOverdue, (await _capa.ListOverdueAsync(ct))
                .Select(p => new AlertCandidate(AlertRule.CapaOverdue, $"CAPA:{p.DeviationId}", AlertSeverity.Warning, $"Corrective action overdue: {p.Title}", p.Overdue!, $"/deviations?id={p.DeviationId}"))
                .ToList(), ct));
        }

        if (_equipment is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.EquipmentDue, ((await _equipment.ListAsync(ct)).Where(e => e.State is DueState.Overdue))
                .Select(e => new AlertCandidate(AlertRule.EquipmentDue, $"EQUIP:{e.Id}:{e.NextDueOn:yyyyMMdd}", AlertSeverity.Warning, $"Equipment work overdue: {e.Name}", $"{e.AssetTag} was due {e.NextDueOn:yyyy-MM-dd}.", "/equipment"))
                .ToList(), ct));
        }

        if (_competency is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.CompetencyExpired, ((await _competency.StatusAsync(null, ct)).Where(c => c.State is DueState.Overdue or DueState.DueSoon))
                .Select(c => new AlertCandidate(AlertRule.CompetencyExpired, $"COMP:{c.UserName}:{c.CompetencyId}:{c.State}", c.State == DueState.Overdue ? AlertSeverity.Warning : AlertSeverity.Info, c.State == DueState.Overdue ? $"Assessment expired: {c.DisplayName}" : $"Assessment expires soon: {c.DisplayName}", $"{c.Competency}, {c.ExpiresOn:yyyy-MM-dd}.", "/competency"))
                .ToList(), ct));
        }

        if (_schedules is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.ReportFailed, ((await _schedules.ListAsync(ct)).Where(s => s.IsActive && s.LastError is not null))
                .Select(s => new AlertCandidate(AlertRule.ReportFailed, $"REPORT:{s.Id}:{s.LastRunUtc:yyyyMMddHHmm}", AlertSeverity.Warning, $"Scheduled report failed: {s.ReportName}", s.LastError!, "/reports/stored"))
                .ToList(), ct));
        }

        if (_interfaces is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.InterfaceStopped, (await _interfaces.ListProblemsAsync(ct))
                .Select(h => new AlertCandidate(AlertRule.InterfaceStopped, $"HL7:{h.EndpointId}", h.EndpointId is null ? AlertSeverity.Warning : AlertSeverity.Critical, $"HL7 messages are not going out: {h.Name}", h.Problem + ".", "/hl7"))
                .ToList(), ct));
        }

        if (_staffTasks is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.StaffTaskLate, (await _staffTasks.ListAsync(mine: false, closed: false, ct)).Where(t => t.IsLate)
                .Select(t => new AlertCandidate(AlertRule.StaffTaskLate, $"TASK:{t.Id}", AlertSeverity.Info, $"Task is late: {t.Title}", $"Given to {t.AssignedToName}, due {t.DueOn:yyyy-MM-dd}.", "/tasks?everyone=true"))
                .ToList(), ct));
        }

        if (_chain is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.AuditChainBroken, (new[] { await _chain.LastAsync(ct) }.Where(c => c is { Passed: false }))
                .Select(c => new AlertCandidate(AlertRule.AuditChainBroken, "AUDITCHAIN", AlertSeverity.Critical, "The audit trail check failed", c!.Message, "/audit"))
                .ToList(), ct));
        }

        if (_specimens is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.SpecimenExpiring, (await _specimens.ExpiringAsync(ct))
                .Select(s => new AlertCandidate(AlertRule.SpecimenExpiring, $"SPEC:{s.SpecimenId}", AlertSeverity.Warning, $"Specimen about to expire: {s.AccessionNumber}",
                    $"It expires at {s.ExpiresUtc.FacilityStamp()} with {s.HeldUnits.Count} unit(s) held and {s.OpenOrders.Count} order(s) open.", "/specimen-follow-up"))
                .ToList(), ct));
        }

        if (_holds is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.HoldEnding, (await _holds.ListAsync(ct)).Holds.Where(h => h.State != HoldState.Current)
                .Select(h => new AlertCandidate(AlertRule.HoldEnding, $"HOLD:{h.AllocationId}:{h.State}", h.State == HoldState.Ended ? AlertSeverity.Warning : AlertSeverity.Info,
                    h.State == HoldState.Ended ? $"Hold ended: {h.UnitNumber}" : $"Hold ends soon: {h.UnitNumber}", $"MRN {h.Mrn}, {h.EndsUtc.FacilityStamp()}. Keep the unit or release it.", "/holds"))
                .ToList(), ct));
        }

        if (_supplies is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.SupplyLow, (await _supplies.ListAsync(ct)).Where(i => i.IsLow)
                .Select(i => new AlertCandidate(AlertRule.SupplyLow, $"SUPPLY:{i.Id}", AlertSeverity.Warning, $"Order more: {i.Name}", $"{i.Usable} usable, reorder at {i.ReorderPoint}{(i.ReorderQuantity > 0 ? $", usual order {i.ReorderQuantity}" : "")}.", "/inventory/supplies"))
                .ToList(), ct));
        }

        if (_standing is not null)
        {
            Add(await _alerts.SyncAsync(AlertRule.StandingDraft, (await _standing.ListWaitingDraftsAsync(ct))
                .Select(o => new AlertCandidate(AlertRule.StandingDraft, $"STANDING:{o.Id}", AlertSeverity.Info, $"Standing order to check: {o.OrderNumber}", "The draft is ready. Check it, then sign and submit, or cancel it.", $"/inventory/orders?id={o.Id}"))
                .ToList(), ct));
        }

        if (_quality is not null)
        {
            foreach (var (source, candidates) in await _quality.ListAsync(ct)) Add(await _alerts.SyncAsync(source, candidates, ct));
        }

        if (_admin is not null)
        {
            foreach (var (source, candidates) in await _admin.ListAsync(ct)) Add(await _alerts.SyncAsync(source, candidates, ct));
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
                $"The scheduled sweep moved {count} unit(s) to Expired at {sweptUtc.FacilityStamp()}. Remove them from storage.",
                "/inventory?status=Expired"), ct);
}
