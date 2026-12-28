using BloodBankLIS.Domain.Rules;
namespace BloodBankLIS.Web.Services;

/// <summary>Times on forms are typed and shown on the facility clock, to the minute, and saved in UTC.</summary>
public static class UtcForm
{
    public static DateTime Now() => FacilityTime.NowMinute(DateTime.UtcNow);

    public static DateTime ToUtc(DateTime value) => FacilityTime.ToUtc(value);

    public static DateTime? ToUtc(DateTime? value) => FacilityTime.ToUtc(value);

    public static string Text(DateTime value) => value.FacilityText();

    /// <summary>A length of time in words, such as "1 h 12 min".</summary>
    public static string Span(TimeSpan span)
    {
        var minutes = Math.Max(0, (int)span.TotalMinutes);
        if (minutes < 60) return $"{minutes} min";
        if (minutes >= 2880) return $"{minutes / 1440} days";
        return minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";
    }
}
