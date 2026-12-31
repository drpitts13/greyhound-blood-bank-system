namespace BloodBankLIS.Domain.Rules;

/// <summary>The preferences a user may store. Unknown keys and oversized values are refused.</summary>
public static class UserPreferenceRule
{
    public const string Theme = "ui.theme";
    public const string TextSize = "ui.text-size";
    public const string Touch = "ui.touch";
    public const string ScanSignal = "ui.scan-signal";
    public const string Density = "ui.density";
    public const string Starred = "nav.starred";
    public const string HomeView = "ui.home-view";
    public const string DefaultLocation = "default.location";
    public const string DefaultPdfPrinter = "default.pdf-printer";
    public const string DefaultZebraPrinter = "default.zebra-printer";
    public const string InventoryFilters = "filters.inventory";
    public const string AuditFilters = "filters.audit";

    public const int MaxValueLength = 4000;

    private static readonly Dictionary<string, string[]?> Allowed = new(StringComparer.Ordinal)
    {
        [Theme] = ["system", "light", "dark", "contrast"],
        [TextSize] = ["small", "normal", "large", "larger", "largest"],
        [Touch] = ["auto", "on", "off"],
        [ScanSignal] = ["sound", "color", "off"],
        [Density] = ["roomy", "normal", "compact"],
        [Starred] = null,
        [HomeView] = ["auto", "everything", "bench", "issue-desk", "supervisor"],
        [DefaultLocation] = null,
        [DefaultPdfPrinter] = null,
        [DefaultZebraPrinter] = null,
        [InventoryFilters] = null,
        [AuditFilters] = null
    };

    /// <summary>Null when the preference may be saved; otherwise the reason it may not.</summary>
    public static string? Validate(string? key, string? value)
    {
        if (key is null || !Allowed.TryGetValue(key, out var choices))
        {
            return "That preference is not known.";
        }

        if (value is { Length: > MaxValueLength })
        {
            return $"The preference is longer than {MaxValueLength} characters.";
        }

        // An empty value clears the preference.
        return string.IsNullOrEmpty(value) || choices is null || choices.Contains(value, StringComparer.Ordinal)
            ? null
            : $"Choose one of: {string.Join(", ", choices)}.";
    }
}
