namespace BloodBankLIS.Web.Services;

/// <summary>Times on forms are typed and shown in UTC, to the minute.</summary>
public static class UtcForm
{
    public static DateTime Now()
    {
        var n = DateTime.UtcNow;
        return new DateTime(n.Year, n.Month, n.Day, n.Hour, n.Minute, 0);
    }

    public static DateTime ToUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    public static DateTime? ToUtc(DateTime? value) => value is DateTime v ? ToUtc(v) : null;

    public static string Text(DateTime value) => value.ToString("yyyy-MM-dd HH:mm");

    /// <summary>A length of time in words, such as "1 h 12 min".</summary>
    public static string Span(TimeSpan span)
    {
        var minutes = Math.Max(0, (int)span.TotalMinutes);
        if (minutes < 60) return $"{minutes} min";
        if (minutes >= 2880) return $"{minutes / 1440} days";
        return minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";
    }
}
