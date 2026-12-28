using System.Globalization;

namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// The one place that turns a stored UTC time into the facility's own time, and a typed time back into UTC.
/// Every screen, form, printout, and message uses it, so two parts of the system never show different clocks.
/// The zone starts as UTC and changes only when the facility chooses one (<c>Facility.TimeZone</c>).
/// </summary>
public static class FacilityTime
{
    public const string DefaultZoneId = "UTC";

    private static volatile TimeZoneInfo _zone = TimeZoneInfo.Utc;

    public static TimeZoneInfo Zone => _zone;

    /// <summary>Common zones offered first. Any zone the server knows is accepted.</summary>
    public static IReadOnlyList<string> CommonZoneIds { get; } =
    [
        "UTC", "America/New_York", "America/Chicago", "America/Denver", "America/Phoenix",
        "America/Los_Angeles", "America/Anchorage", "Pacific/Honolulu", "America/Puerto_Rico"
    ];

    public static bool IsKnown(string? id) => TryFind(id, out _);

    /// <summary>Switches the zone. An unknown name changes nothing and returns false.</summary>
    public static bool Use(string? id)
    {
        if (!TryFind(id, out var zone)) return false;
        _zone = zone;
        return true;
    }

    public static bool TryFind(string? id, out TimeZoneInfo zone)
    {
        zone = TimeZoneInfo.Utc;
        if (string.IsNullOrWhiteSpace(id)) return false;
        if (id.Trim().Equals("UTC", StringComparison.OrdinalIgnoreCase)) return true;
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(id.Trim(), out var found)) return false;
        zone = found;
        return true;
    }

    /// <summary>A stored time on the facility's clock. A time with no kind is read as UTC, which is how the database returns it.</summary>
    public static DateTime ToLocal(DateTime utc, TimeZoneInfo? zone = null)
    {
        var instant = utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(instant, zone ?? _zone), DateTimeKind.Unspecified);
    }

    /// <summary>
    /// A time typed on the facility's clock, as UTC. In the hour that repeats in autumn the earlier moment is used, so a
    /// specimen or unit never gains an hour. In the hour skipped in spring the clock is moved forward by the gap.
    /// </summary>
    public static DateTime ToUtc(DateTime local, TimeZoneInfo? zone = null)
    {
        var z = zone ?? _zone;
        var typed = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        TimeSpan offset;
        if (z.IsAmbiguousTime(typed)) offset = z.GetAmbiguousTimeOffsets(typed).Max();
        else if (z.IsInvalidTime(typed)) offset = z.GetUtcOffset(typed.AddHours(-3));
        else offset = z.GetUtcOffset(typed);
        return DateTime.SpecifyKind(typed - offset, DateTimeKind.Utc);
    }

    public static DateTime? ToUtc(DateTime? local) => local is DateTime value ? ToUtc(value) : null;

    public static DateTime? ToLocal(DateTime? utc) => utc is DateTime value ? ToLocal(value) : null;

    /// <summary>The facility's calendar day at a moment.</summary>
    public static DateOnly Day(DateTime utc, TimeZoneInfo? zone = null) => DateOnly.FromDateTime(ToLocal(utc, zone));

    /// <summary>The moment a facility day starts, in UTC.</summary>
    public static DateTime StartOfDayUtc(DateOnly day, TimeZoneInfo? zone = null) => ToUtc(day.ToDateTime(TimeOnly.MinValue), zone);

    /// <summary>Now on the facility's clock, to the minute, for a form.</summary>
    public static DateTime NowMinute(DateTime utcNow)
    {
        var n = ToLocal(utcNow);
        return new DateTime(n.Year, n.Month, n.Day, n.Hour, n.Minute, 0);
    }

    public static string FacilityText(this DateTime utc) => ToLocal(utc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public static string FacilitySeconds(this DateTime utc) => ToLocal(utc).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    public static string FacilityDay(this DateTime utc) => ToLocal(utc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string FacilityHour(this DateTime utc) => ToLocal(utc).ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Date, time, and zone, for anything printed, exported, or kept: "2026-07-04 13:05 EDT".</summary>
    public static string FacilityStamp(this DateTime utc) => $"{utc.FacilityText()} {Label(utc)}";

    public static string? FacilityText(this DateTime? utc) => utc?.FacilityText();

    public static string? FacilityDay(this DateTime? utc) => utc?.FacilityDay();

    public static string? FacilityStamp(this DateTime? utc) => utc?.FacilityStamp();

    /// <summary>The short zone name at a moment. US zones use their usual letters, any other zone its offset.</summary>
    public static string Label(DateTime utc, TimeZoneInfo? zone = null)
    {
        var z = zone ?? _zone;
        if (z.Id == TimeZoneInfo.Utc.Id) return "UTC";
        var instant = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        var summer = z.IsDaylightSavingTime(instant);
        var letters = Iana(z) switch
        {
            "America/New_York" => summer ? "EDT" : "EST",
            "America/Chicago" => summer ? "CDT" : "CST",
            "America/Denver" => summer ? "MDT" : "MST",
            "America/Phoenix" => "MST",
            "America/Los_Angeles" => summer ? "PDT" : "PST",
            "America/Anchorage" => summer ? "AKDT" : "AKST",
            "Pacific/Honolulu" => "HST",
            "America/Puerto_Rico" => "AST",
            _ => null
        };
        if (letters is not null) return letters;
        var offset = z.GetUtcOffset(instant);
        return $"UTC{(offset < TimeSpan.Zero ? "-" : "+")}{offset:hh\\:mm}";
    }

    private static string Iana(TimeZoneInfo zone) =>
        zone.HasIanaId ? zone.Id : TimeZoneInfo.TryConvertWindowsIdToIanaId(zone.Id, out var iana) ? iana : zone.Id;
}
