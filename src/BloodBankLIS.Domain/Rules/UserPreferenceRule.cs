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

    public const string WorklistFilters = "filters.worklist";
    public const string Hl7Filters = "filters.hl7";
    public const string InstrumentFilters = "filters.instruments";
    public const string QueueFilters = "filters.queue";
    public const string AlertFilters = "filters.alerts";
    public const string AntibodyWorkFilters = "filters.antibody-work";
    public const string SendOutFilters = "filters.send-outs";
    public const string PatientFilters = "filters.patients";
    public const string Columns = "ui.columns";
    public const string Rows = "ui.rows";
    public const string Guided = "ui.guided";
    public const string WorklistSplit = "ui.worklist-split";
    public const string HomeCards = "ui.home-cards";
    public const string SeenTour = "seen.tour";
    public const string SeenNews = "seen.news";
    public const string LastChoices = "last.choices";

    public static readonly IReadOnlyList<string> RowChoices = ["25", "50", "100", "200"];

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
        [AuditFilters] = null,
        [WorklistFilters] = null,
        [Hl7Filters] = null,
        [InstrumentFilters] = null,
        [QueueFilters] = null,
        [AlertFilters] = null,
        [AntibodyWorkFilters] = null,
        [SendOutFilters] = null,
        [PatientFilters] = null,
        [Columns] = null,
        [Rows] = [.. RowChoices],
        [Guided] = ["on", "off"],
        [WorklistSplit] = ["on", "off"],
        [HomeCards] = null,
        [SeenTour] = ["yes"],
        [SeenNews] = null,
        [LastChoices] = null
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
