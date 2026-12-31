namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// Which unsaved entries may be kept. Results, scans that confirm a unit or a patient, and account pages are never
/// kept: putting them back later could attach them to the wrong tube, unit, or person.
/// </summary>
public static class EntryDraftRule
{
    public static readonly TimeSpan Life = TimeSpan.FromHours(24);
    public const int MaxAddress = 400;
    public const int MaxTitle = 200;
    public const int MaxFields = 60_000;

    private static readonly string[] Never =
    [
        "login", "account", "issuing", "compatibility", "batch-results", "test-worklist", "antibody-id", "reagents", "holds", "lookback",
        "inventory/isbt-receive", "inventory/modify", "inventory/count", "inventory/counts", "inventory/move", "specimens/store", "admin/users", "admin/access-keys"
    ];

    public static string? Validate(string? address, string? title, string? fields)
    {
        if (string.IsNullOrWhiteSpace(address) || address.Length > MaxAddress || !address.StartsWith('/')) return "The page address is not usable.";
        if (title is { Length: > MaxTitle }) return "The form title is too long.";
        if (string.IsNullOrWhiteSpace(fields) || fields.Length > MaxFields) return "There is nothing to keep, or it is too long.";
        return Keeps(address) ? null : "Entries on this page are not kept.";
    }

    public static bool Keeps(string address)
    {
        var path = address.Split('?', '#')[0].Trim('/');
        if (Never.Any(n => path.Equals(n, StringComparison.OrdinalIgnoreCase) || path.StartsWith(n + "/", StringComparison.OrdinalIgnoreCase))) return false;
        // Results on the chart: the tests tab, antibody workups, and unit antigen typing.
        return !path.Contains("/antibody-id/", StringComparison.OrdinalIgnoreCase)
            && !path.Contains("/unit-antigen-typing/", StringComparison.OrdinalIgnoreCase)
            && !address.Contains("tab=tests", StringComparison.OrdinalIgnoreCase)
            && !address.Contains("tab=dat-elution", StringComparison.OrdinalIgnoreCase)
            && !address.Contains("board=retype", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsExpired(DateTime typedUtc, DateTime now) => now - typedUtc >= Life;
}
