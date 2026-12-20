using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Compliance;

/// <summary>
/// Turns existing worklists into alerts. It reads minimum stock shortfalls, near-expiry units,
/// and reagent QC work, and changes nothing on those records.
/// </summary>
public sealed class AlertScanner
{
    private readonly AlertService _alerts;
    private readonly MinimumStockService _minimumStock;
    private readonly InventoryService _inventory;
    private readonly ReagentQcService _reagents;
    private readonly IRepository<TransfusionEvent>? _transfusions;
    private readonly IRepository<Issue>? _issues;
    private readonly IRepository<BloodUnit>? _units;
    private readonly IRepository<Patient>? _patients;
    private readonly FacilityPolicyService? _policy;
    private readonly IClock? _clock;
    private readonly IRepository<MtpActivation>? _mtpActivations;

    public AlertScanner(
        AlertService alerts,
        MinimumStockService minimumStock,
        InventoryService inventory,
        ReagentQcService reagents,
        IRepository<TransfusionEvent>? transfusions = null,
        IRepository<Issue>? issues = null,
        IRepository<BloodUnit>? units = null,
        IRepository<Patient>? patients = null,
        FacilityPolicyService? policy = null,
        IClock? clock = null,
        IRepository<MtpActivation>? mtpActivations = null)
    {
        _alerts = alerts;
        _minimumStock = minimumStock;
        _inventory = inventory;
        _reagents = reagents;
        _transfusions = transfusions;
        _issues = issues;
        _units = units;
        _patients = patients;
        _policy = policy;
        _clock = clock;
        _mtpActivations = mtpActivations;
    }

    /// <summary>"2 available against a minimum of 4 (short 2). 1 on order, 1 still to order."</summary>
    public static string ShortageMessage(MinimumStockRowDto row)
    {
        var text = $"{row.OnHand} available against a minimum of {row.MinimumAvailable} (short {row.Shortfall}).";
        if (row.OnOrder <= 0)
        {
            return text;
        }

        var state = row.OnOrderOverdue > 0
            ? $"{row.OnOrderOverdue} overdue: chase the supplier"
            : row.StillToOrder == 0 ? "covering the shortage" : $"{row.StillToOrder} still to order";
        return $"{text} {row.OnOrder} on order, {state}.";
    }

    public async Task<(int Raised, int Resolved)> ScanAsync(CancellationToken ct = default)
    {
        var raised = 0;
        var resolved = 0;

        var shortages = (await _minimumStock.ListAsync(ct))
            .Where(row => row.Shortfall > 0)
            .Select(row => new AlertCandidate(
                AlertRule.MinimumStockShortage,
                $"PAR:{row.MinimumStockId}", // Stored key prefix, kept so open alerts still match.
                // Covered by orders still on time: information. Anything left to order, or a late order: a warning.
                row.StillToOrder == 0 && row.OnOrderOverdue == 0 ? AlertSeverity.Info : AlertSeverity.Warning,
                $"Below minimum stock: {row.ProductCode}{(row.Abo is null && row.RhD is null ? "" : $" group {row.GroupText}")}",
                ShortageMessage(row),
                "/inventory/minimum-stock"))
            .ToList();
        Add(await _alerts.SyncAsync(AlertRule.MinimumStockShortage, shortages, ct));

        var nearExpiry = (await _inventory.ListNearExpiryAsync(ct))
            .Select(unit => new AlertCandidate(
                AlertRule.NearExpiry,
                $"NEAREXP:{unit.UnitId}",
                unit.IsReserved ? AlertSeverity.Warning : AlertSeverity.Info,
                $"Near expiry: {unit.UnitNumber}",
                $"Expires {ClinicalTimeText.Local(unit.ExpiresUtc)} at {unit.LocationLabel}." +
                (unit.IsReserved
                    ? $" Reserved for {unit.ReservedPatientLabel}. {NearExpiryWorkItemDto.ReservedNextStep}"
                    : string.Empty),
                $"/inventory/units/{unit.UnitId}"))
            .ToList();
        Add(await _alerts.SyncAsync(AlertRule.NearExpiry, nearExpiry, ct));

        var qc = (await _reagents.ListWorkAsync(ct))
            .Select(item => new AlertCandidate(
                AlertRule.ReagentQc,
                $"QC:{item.Kind}:{item.LotId}:{item.QcId}",
                item.Kind == ReagentQcWorklistRule.Failed ? AlertSeverity.Critical : AlertSeverity.Warning,
                item.Kind == ReagentQcWorklistRule.Replace
                    ? $"Reagent lot to replace: lot {item.LotNumber}"
                    // Pass 322: an unreviewed failed reading is titled apart, so it is not folded into a group of
                    // passing QC to review (the supervisor queue's wording, pass 288).
                    : item.QcFailed
                        ? $"Reagent QC {ReagentQcWorklistRule.KindText(item.Kind)} (failed): lot {item.LotNumber}"
                        : $"Reagent QC {ReagentQcWorklistRule.KindText(item.Kind)}: lot {item.LotNumber}",
                item.ResultsToReview > 0
                    ? $"{item.Message} {item.ResultsToReview} result{(item.ResultsToReview == 1 ? " was" : "s were")} tested with this lot since it last passed QC: review {(item.ResultsToReview == 1 ? "it" : "them")}."
                    : item.Message,
                item.ResultsToReview > 0 ? $"/reagents?lot={item.LotId}" : "/reagents"))
            .ToList();
        Add(await _alerts.SyncAsync(AlertRule.ReagentQc, qc, ct));

        if (await TransfusionsNotCompletedAsync(ct) is { } incomplete)
        {
            Add(await _alerts.SyncAsync(AlertRule.TransfusionNotCompleted, incomplete, ct));
        }

        if (await MtpStillOpenAsync(ct) is { } idleMtp)
        {
            Add(await _alerts.SyncAsync(AlertRule.MtpStillOpen, idleMtp, ct));
        }

        // Pass 94: "N unit(s) quarantined at X" after an excursion says how many are still held, and closes once none is.
        var heldAfterExcursion = (await _inventory.ListQuarantineAsync(ct))
            .Where(u => u.ReasonCode == UnitQuarantineReason.StorageTemperatureExcursion && u.CurrentLocationId is not null)
            .GroupBy(u => u.CurrentLocationId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());
        var seenLocations = new HashSet<long>();
        var (_, quarantineCleared) = await _alerts.RecheckAsync(
            AlertRule.TemperatureExcursion,
            ExcursionQuarantineAlert.KeyPrefix,
            alert => ExcursionQuarantineAlert.NowOncePerLocation(alert, heldAfterExcursion, seenLocations),
            ct);
        resolved += quarantineCleared;

        // Pass 95: "N unit(s) expired … remove them from storage" says how many of those units are still on a shelf, and
        // closes once all are discarded or otherwise dealt with.
        if (_units is not null)
        {
            // Each unit still marked Expired, under the sweep that expired it (its latest move to Expired).
            var onShelfBySweep = new Dictionary<string, int>();
            foreach (var unit in await _units.ListAsync(u => u.Status == UnitStatus.Expired, ct))
            {
                var expiredAt = (await _inventory.GetHistoryAsync(unit.Id, ct))
                    .Where(h => h.ToStatus == UnitStatus.Expired)
                    .Select(h => (DateTime?)h.ChangedUtc)
                    .Max();
                if (expiredAt is DateTime at)
                {
                    var stamp = at.ToString("yyyyMMddHHmmss");
                    onShelfBySweep[stamp] = onShelfBySweep.GetValueOrDefault(stamp) + 1;
                }
            }

            var (_, expiredCleared) = await _alerts.RecheckAsync(
                AlertRule.UnitsExpired,
                ExpiredUnitsAlert.KeyPrefix,
                alert => ExpiredUnitsAlert.Now(alert, onShelfBySweep),
                ct);
            resolved += expiredCleared;
        }

        return (raised, resolved);

        void Add((int Raised, int Resolved) result)
        {
            raised += result.Raised;
            resolved += result.Resolved;
        }
    }

    /// <summary>
    /// Open massive transfusion protocols with no unit issued under them for the facility reminder minutes (OCD-076).
    /// Null when the scanner was built without these sources.
    /// </summary>
    private async Task<List<AlertCandidate>?> MtpStillOpenAsync(CancellationToken ct)
    {
        if (_mtpActivations is null || _issues is null || _patients is null || _policy is null || _clock is null)
        {
            return null;
        }

        var minutes = await _policy.GetMtpIdleReminderMinutesAsync(ct);
        var now = _clock.UtcNow;
        var candidates = new List<AlertCandidate>();
        foreach (var activation in await _mtpActivations.ListAsync(a => a.Status == MtpActivationStatus.Active, ct))
        {
            var issued = await _issues.ListAsync(i => i.MtpActivationId == activation.Id, ct);
            DateTime? lastIssue = issued.Count == 0 ? null : issued.Max(i => i.IssuedUtc);
            var last = MtpIdleRule.LastActivityUtc(activation.ActivatedUtc, lastIssue);
            if (!MtpIdleRule.IsIdle(last, now, minutes))
            {
                continue;
            }

            var patient = await _patients.GetByIdAsync(activation.PatientId, ct);
            candidates.Add(MtpIdleRule.Alert(activation.Id, patient?.MedicalRecordNumber, last, now, issued.Count > 0));
        }

        return candidates;
    }

    /// <summary>
    /// Transfusions started at the bedside (record with no stop on an issue still Issued) and not completed within
    /// the facility reminder hours. Null when the scanner was built without these sources.
    /// </summary>
    private async Task<List<AlertCandidate>?> TransfusionsNotCompletedAsync(CancellationToken ct)
    {
        if (_transfusions is null || _issues is null || _units is null || _patients is null || _policy is null || _clock is null)
        {
            return null;
        }

        var hours = await _policy.GetTransfusionCompletionReminderHoursAsync(ct);
        var now = _clock.UtcNow;
        var open = (await _transfusions.ListAsync(t => t.StopUtc == null && t.StartUtc != null, ct))
            .Where(t => TransfusionCompletionRule.IsOverdue(t.StartUtc, now, hours))
            .ToList();
        var candidates = new List<AlertCandidate>();
        foreach (var record in open)
        {
            var issue = await _issues.GetByIdAsync(record.IssueId, ct);
            if (issue is null || issue.Status != IssueStatus.Issued)
            {
                continue;
            }

            var unit = await _units.GetByIdAsync(record.BloodProductId, ct);
            var patient = await _patients.GetByIdAsync(record.PatientId, ct);
            candidates.Add(TransfusionCompletionRule.Alert(
                issue.Id, unit?.UnitNumber ?? $"unit {record.BloodProductId}", patient?.MedicalRecordNumber, record.StartUtc!.Value));
        }

        return candidates;
    }

    /// <summary>Event alert after the scheduled expiration sweep moved units to Expired.</summary>
    public Task<bool> RaiseUnitsExpiredAsync(
        int count, DateTime sweptUtc, int reservationsEnded = 0, CancellationToken ct = default,
        IReadOnlyList<string>? reservationsEndedFor = null) =>
        count <= 0
            ? Task.FromResult(false)
            : _alerts.RaiseAsync(UnitsExpiredAlert(count, sweptUtc, reservationsEnded, reservationsEndedFor), ct);

    /// <summary>
    /// The units-expired alert. When reservations ended, it names each unit and patient (the first five, then how many
    /// more) and opens Blood orders to prepare, where those orders need units again; otherwise it opens the expired units.
    /// </summary>
    public static AlertCandidate UnitsExpiredAlert(
        int count, DateTime sweptUtc, int reservationsEnded, IReadOnlyList<string>? reservationsEndedFor)
    {
        var named = reservationsEndedFor ?? [];
        var who = named.Count == 0
            ? string.Empty
            : $" ({string.Join(", ", named.Take(5))}{(named.Count > 5 ? $", and {named.Count - 5} more" : string.Empty)})";
        return new AlertCandidate(
            AlertRule.UnitsExpired,
            $"EXPIRED:{sweptUtc:yyyyMMddHHmmss}",
            reservationsEnded > 0 ? AlertSeverity.Critical : AlertSeverity.Warning,
            // Loop 3 tick 143: counted words, not "unit(s)" and "1 of them were".
            reservationsEnded > 0 ? $"{Units(count)} expired, {reservationsEnded} reserved for patients" : $"{Units(count)} expired",
            $"The scheduled sweep moved {Units(count)} to Expired at {ClinicalTimeText.Local(sweptUtc)}. Remove {(count == 1 ? "it" : "them")} from storage." +
            (reservationsEnded > 0
                ? (count == 1
                    ? $" It was reserved for a patient{who}; that reservation has ended. Reserve a replacement unit."
                    : reservationsEnded == 1
                        ? $" 1 of them was reserved for a patient{who}; that reservation has ended. Reserve a replacement unit."
                        : $" {reservationsEnded} of them were reserved for patients{who}; those reservations have ended. Reserve replacement units.")
                : string.Empty),
            reservationsEnded > 0 ? "/blood-orders" : ExpiredUnitsAlert.DiscardLink);
    }

    private static string Units(int n) => n == 1 ? "1 unit" : $"{n} units";
}
