using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

/// <summary>Where a unit is in its life, for the strip on its page. It describes the status; it decides nothing.</summary>
public static class UnitLifeRule
{
    public static readonly IReadOnlyList<string> Steps = ["Expected", "Received", "Available", "Reserved", "Issued", "Transfused"];

    /// <param name="Step">Place in <see cref="Steps"/>, or null when the unit has left the usual path.</param>
    /// <param name="Next">What usually happens next, or null when nothing does.</param>
    public sealed record Place(int? Step, string? Next, bool Ended = false);

    public static Place For(UnitStatus status) => status switch
    {
        UnitStatus.Expected => new(0, "Confirm that it arrived."),
        UnitStatus.Received => new(1, "Confirm its ABO/Rh."),
        UnitStatus.Available or UnitStatus.Returned or UnitStatus.CancelledAssignment => new(2, "Reserve it for a patient."),
        UnitStatus.Selected or UnitStatus.Allocated or UnitStatus.Assigned => new(3, "Crossmatch it if the patient needs one, then issue it."),
        UnitStatus.Crossmatched => new(3, "Issue it."),
        UnitStatus.Issued or UnitStatus.Transferred => new(4, "Record the transfusion, or its return."),
        UnitStatus.TransfusionStarted => new(4, "Record the end of the transfusion."),
        UnitStatus.ReturnPending => new(4, "Inspect it and finish the return."),
        UnitStatus.Transfused or UnitStatus.TransfusionStopped => new(5, null, true),
        UnitStatus.Quarantine => new(null, "Review the reason, then release or discard it."),
        UnitStatus.OnHold => new(null, "Settle the hold, then release or discard it."),
        UnitStatus.Missing => new(null, "Record where it was found, or discard it."),
        UnitStatus.Damaged => new(null, "Inspect it, then release or discard it."),
        UnitStatus.Expired => new(null, "Discard it."),
        UnitStatus.Recalled => new(null, "Follow the recall."),
        _ => new(null, null, true)
    };
}
