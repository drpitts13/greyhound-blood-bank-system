using BloodBankLIS.Domain.Entities;

namespace BloodBankLIS.Domain.Rules;

public enum AlertSeverity
{
    Info = 0,
    Warning = 1,
    Critical = 2
}

/// <summary>A condition an alert source has found, before it is stored.</summary>
public sealed record AlertCandidate(
    string Source,
    string Key,
    AlertSeverity Severity,
    string Title,
    string Message,
    string? Link = null);

/// <summary>
/// Alert lifecycle. Alerts are in-app only: no email or SMS contract exists.
/// They point at the existing worklists and never change a unit, order, or result.
/// </summary>
public static class AlertRule
{
    public const string TemperatureExcursion = "temperature-excursion";
    public const string RetrospectiveCrossmatchIncompatible = "retro-xm-incompatible";
    public const string UnitsExpired = "units-expired";
    // The stored source value predates the "minimum stock" name; changing it would orphan open alerts.
    public const string MinimumStockShortage = "par-shortage";
    public const string NearExpiry = "near-expiry";
    public const string ReagentQc = "reagent-qc";
    public const string BackupFailed = "backup-failed";
    public const string BackupOverdue = "backup-overdue";
    public const string TestOverdue = "test-overdue";
    public const string CriticalResult = "critical-result";
    public const string SendOutOverdue = "send-out-overdue";
    public const string CoolerOverdue = "cooler-overdue";
    public const string PickupLate = "pickup-late";
    public const string DerivativeLow = "derivative-low";
    public const string CapaOverdue = "capa-overdue";
    public const string EquipmentDue = "equipment-due";
    public const string CompetencyExpired = "competency-expired";
    public const string ReportFailed = "report-failed";
    public const string InterfaceStopped = "interface-stopped";
    public const string StaffTaskLate = "staff-task-late";
    public const string AuditChainBroken = "audit-chain-broken";
    public const string SpecimenExpiring = "specimen-expiring";
    public const string SupplyLow = "supply-low";
    public const string StandingDraft = "standing-draft";
    public const string HoldEnding = "hold-ending";
    public const string ProcedureReview = "procedure-review";
    public const string ProcedureUnread = "procedure-unread";
    public const string ProficiencyDue = "proficiency-due";
    public const string InspectionDue = "inspection-due";
    public const string QualityTargetMissed = "quality-target";
    public const string ChangeWaiting = "change-waiting";
    public const string AccessReviewDue = "access-review-due";
    public const string AccessKeyEnding = "access-key-ending";
    public const string RestoreTestFailed = "restore-test-failed";
    public const string TransfusionNotCompleted = "transfusion-not-completed";
    public const string MtpStillOpen = "mtp-still-open";
    public const string DuplicateEhrOrder = "duplicate-ehr-order";
    public const string PatientIdentityChanged = "patient-identity-changed";
    public const string PatientDeceased = "patient-deceased";

    /// <summary>Sources the scan keeps in step with the current condition.</summary>
    public static readonly IReadOnlyList<string> ConditionSources = [MinimumStockShortage, NearExpiry, ReagentQc, BackupOverdue, TestOverdue, CriticalResult, SendOutOverdue, CoolerOverdue, PickupLate, DerivativeLow, CapaOverdue, EquipmentDue, CompetencyExpired, ReportFailed, InterfaceStopped, AuditChainBroken, SpecimenExpiring, HoldEnding, SupplyLow, StandingDraft, ProcedureReview, ProcedureUnread, ProficiencyDue, InspectionDue, QualityTargetMissed, ChangeWaiting, AccessReviewDue, AccessKeyEnding, RestoreTestFailed];

    /// <summary>
    /// The name the alerts help page uses for each source. A help test fails when a source has no name here
    /// or the page does not describe it, so a new alert cannot ship undocumented.
    /// </summary>
    public static string? HelpName(string source) => source switch
    {
        TemperatureExcursion => "Temperature excursion",
        RetrospectiveCrossmatchIncompatible => "Incompatible after release",
        UnitsExpired => "Units expired",
        MinimumStockShortage => "Below minimum stock",
        NearExpiry => "Near expiry",
        ReagentQc => "Reagent QC",
        BackupFailed => "Backup failed",
        BackupOverdue => "Backup overdue",
        TransfusionNotCompleted => "Transfusion not completed",
        MtpStillOpen => "Massive transfusion protocol still open",
        DuplicateEhrOrder => "Duplicate test ordered by the EHR",
        PatientIdentityChanged => "Date of birth or sex changed by the EHR",
        PatientDeceased => "Patient recorded as deceased by the EHR",
        TestOverdue => "Test overdue",
        CriticalResult => "Critical result not called",
        SendOutOverdue => "Reference lab report overdue",
        CoolerOverdue => "Cooler overdue",
        PickupLate => "Blood pickup late",
        DerivativeLow => "Derivative low",
        CapaOverdue => "Corrective action overdue",
        EquipmentDue => "Equipment check due",
        CompetencyExpired => "Competency due",
        ReportFailed => "Scheduled report failed",
        InterfaceStopped => "Interface stopped",
        StaffTaskLate => "Staff task late",
        AuditChainBroken => "Audit trail check failed",
        SpecimenExpiring => "Specimen about to expire",
        HoldEnding => "Unit hold ending",
        SupplyLow => "Supply low",
        StandingDraft => "Standing order to check",
        ProcedureReview => "Procedure review overdue",
        ProcedureUnread => "Procedure not signed",
        ProficiencyDue => "Proficiency survey due",
        InspectionDue => "Inspection overdue",
        QualityTargetMissed => "Quality target missed",
        ChangeWaiting => "Change waiting for approval",
        AccessReviewDue => "Access review due",
        AccessKeyEnding => "Access key ending",
        RestoreTestFailed => "Restore test failed",
        _ => null
    };

    /// <summary>The part of the work an alert belongs to, in the order the inbox lists them.</summary>
    public static readonly IReadOnlyList<string> Areas = ["Transfusion", "Patients and testing", "Inventory", "Quality and staff", "System"];

    public static string Area(string source) => source switch
    {
        RetrospectiveCrossmatchIncompatible or TransfusionNotCompleted or MtpStillOpen or CoolerOverdue or PickupLate => Areas[0],
        CriticalResult or TestOverdue or SendOutOverdue or SpecimenExpiring or DuplicateEhrOrder or PatientIdentityChanged or PatientDeceased => Areas[1],
        TemperatureExcursion or UnitsExpired or MinimumStockShortage or NearExpiry or DerivativeLow or SupplyLow or StandingDraft or HoldEnding => Areas[2],
        ReagentQc or CapaOverdue or EquipmentDue or CompetencyExpired or StaffTaskLate or ProcedureReview or ProcedureUnread or ProficiencyDue or InspectionDue or QualityTargetMissed => Areas[3],
        _ => Areas[4]
    };

    /// <summary>Still active: the condition has not cleared. An acknowledged alert can still be active.</summary>
    public static bool IsActive(Alert alert) => alert.ResolvedUtc is null;

    /// <summary>Shown in the inbox: active and nobody has acknowledged it.</summary>
    public static bool IsOpen(Alert alert) => alert.ResolvedUtc is null && alert.AcknowledgedUtc is null;

    /// <summary>
    /// Keys to raise and active alerts to resolve when a condition source reports its
    /// current findings. An active key that is still found is left alone, acknowledged or not.
    /// </summary>
    public static (IReadOnlyList<AlertCandidate> ToRaise, IReadOnlyList<Alert> ToResolve) Reconcile(
        IReadOnlyCollection<Alert> activeForSource,
        IReadOnlyCollection<AlertCandidate> found)
    {
        var activeKeys = activeForSource.Select(a => a.Key).ToHashSet(StringComparer.Ordinal);
        var foundKeys = found.Select(c => c.Key).ToHashSet(StringComparer.Ordinal);
        var toRaise = found
            .GroupBy(c => c.Key, StringComparer.Ordinal)
            .Select(g => g.First())
            .Where(c => !activeKeys.Contains(c.Key))
            .ToList();
        var toResolve = activeForSource.Where(a => !foundKeys.Contains(a.Key)).ToList();
        return (toRaise, toResolve);
    }

    /// <summary>
    /// Active alerts whose condition still holds but now reads differently (severity, title, message, or link), with what
    /// they should now say. Refreshed in place: not raised again, and an acknowledgement stands.
    /// </summary>
    public static IReadOnlyList<(Alert Alert, AlertCandidate Now)> Changed(
        IReadOnlyCollection<Alert> activeForSource,
        IReadOnlyCollection<AlertCandidate> found)
    {
        var byKey = found
            .GroupBy(c => c.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        return activeForSource
            .Where(a => byKey.TryGetValue(a.Key, out var now)
                && (a.Severity != now.Severity || a.Title != now.Title || a.Message != now.Message || a.Link != now.Link))
            .Select(a => (a, byKey[a.Key]))
            .ToList();
    }

    /// <summary>
    /// An acknowledged alert whose condition has become more severe (information to warning, say) is raised again, open,
    /// so the change is seen; the acknowledged one is closed and keeps who acknowledged it. Anything else that changed is
    /// refreshed in place.
    /// </summary>
    public static bool RaisesAgain(Alert alert, AlertCandidate now) =>
        alert.AcknowledgedUtc is not null && now.Severity > alert.Severity;
}
