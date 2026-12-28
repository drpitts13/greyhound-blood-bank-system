using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

/// <summary>How long a test may take, from specimen receipt to a verified result (OCD-042).</summary>
public static class TurnaroundRule
{
    public const int DefaultStatMinutes = 60;
    public const int DefaultRoutineMinutes = 240;

    public static bool IsRush(OrderPriority priority) =>
        priority is OrderPriority.Stat
            or OrderPriority.Urgent
            or OrderPriority.EmergencyRelease
            or OrderPriority.MassiveTransfusionProtocol;

    /// <summary>
    /// The clock starts when both the specimen and the order are in the lab, so a test added
    /// to a specimen from yesterday is not late the moment it is ordered.
    /// </summary>
    public static DateTime? ClockStart(DateTime? receivedUtc, DateTime orderedUtc) =>
        receivedUtc is not DateTime received ? null : received > orderedUtc ? received : orderedUtc;

    /// <summary>Null when the clock has not started or the target is turned off (0 minutes).</summary>
    public static DateTime? Due(DateTime? clockStart, OrderPriority priority, int statMinutes, int routineMinutes)
    {
        var minutes = IsRush(priority) ? statMinutes : routineMinutes;
        return clockStart is DateTime start && minutes > 0 ? start.AddMinutes(minutes) : null;
    }
}
