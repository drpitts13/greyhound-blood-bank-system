using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Web.Services;

/// <summary>
/// Date and time fields are typed on the facility clock, the time on the wall and on the label, and stored in UTC
/// (end-user testing pass 57: specimen collection, RhIG, reagent and delivery forms took UTC, so a time typed from the
/// wall clock was five hours off in Eastern time).
/// </summary>
public static class LocalEntry
{
    /// <summary>A stored UTC moment for a datetime-local input.</summary>
    public static DateTime FromUtc(DateTime utc) => FacilityTime.ToLocal(utc);

    /// <summary>What was typed in a datetime-local input, as UTC.</summary>
    public static DateTime ToUtc(DateTime local) => local.Kind == DateTimeKind.Utc ? local : FacilityTime.ToUtc(local);

    /// <summary>Now, for a datetime-local input's default.</summary>
    public static DateTime Now => FacilityTime.ToLocal(DateTime.UtcNow);

    /// <summary>Today at the facility, for a date input's default.</summary>
    public static DateTime Today => Now.Date;
}
