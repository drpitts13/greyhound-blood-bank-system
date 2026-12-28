namespace BloodBankLIS.Domain.Rules;

/// <param name="IsChecked">True when the system can see for itself whether this is done.</param>
public sealed record SetupStep(string Key, string Group, string Title, string Why, string? Link, bool IsChecked);

/// <summary>What a facility goes through before it uses the system for patients. A reminder, not a certificate.</summary>
public static class SetupChecklist
{
    public const string TimeZone = "time-zone", People = "people", DemoAccounts = "demo-accounts", Tests = "tests", Products = "products", Compatibility = "compatibility", Locations = "locations",
        Storage = "storage", Suppliers = "suppliers", Printers = "printers", Backup = "backup", RestoreTest = "restore-test";

    public static IReadOnlyList<SetupStep> Steps { get; } =
    [
        new(TimeZone, "Facility", "Choose the facility time zone", "Until it is chosen, every screen and printout shows UTC.", "/admin/facility-policies", true),
        new("policies", "Facility", "Read every facility policy and set it for your laboratory", "The values that come with the software are starting points. The medical director decides.", "/admin/facility-policies", false),
        new(People, "People", "Give at least two people the right to manage accounts", "One person alone cannot be replaced, and cannot review their own access.", "/admin/users", true),
        new(DemoAccounts, "People", "Turn off the demonstration accounts", "Everyone knows their password.", "/admin/users", true),
        new("roles", "People", "Check what each role may do", "Roles decide who can verify, issue, and override.", "/admin/roles", false),
        new("second-approval", "People", "Decide whether a second person approves clinical settings", "It is off until you turn it on.", "/admin/facility-policies", false),
        new(Tests, "Clinical settings", "Have tests in use", "Nothing can be ordered without them.", "/admin/tests", true),
        new(Products, "Clinical settings", "Have products in use", "Units cannot be received without them.", "/admin/products", true),
        new(Compatibility, "Clinical settings", "Have one compatibility table in use", "It decides which units may be given.", "/admin/compatibility-rules", true),
        new("rules-reviewed", "Clinical settings", "Have the medical director approve the tests, products, and rules", "They come as examples.", "/admin/rules", false),
        new(Locations, "Clinical settings", "Enter your ordering locations", "Orders and issues name where the patient is.", "/admin/locations", true),
        new(Storage, "Stock", "Enter where units are stored", "Each unit is kept in a place.", "/admin/inventory-locations", true),
        new(Suppliers, "Stock", "Enter your blood suppliers", "Receiving, returns, and orders need them.", "/admin/blood-suppliers", true),
        new(Printers, "Printing and interfaces", "Add a printer", "Labels and tags are printed at the bench.", "/admin/printers", true),
        new("labels", "Printing and interfaces", "Print each label and scan it with your own scanner", "Label stock, printer, and scanner must work together.", "/printing", false),
        new("interfaces", "Printing and interfaces", "Test each interface with the system at the other end", "Codes and patients must match on both sides.", "/hl7", false),
        new("history", "Data", "Load patient history from the system before", "Past antibodies and special needs must be known on the first day.", "/patients/history-import", false),
        new("stock", "Data", "Count the refrigerators and match them to the unit list", "The list must be right on the first day.", "/inventory", false),
        new(Backup, "Safety", "Have a good backup from the last two days", "A backup is checked right after it is written.", "/admin/backups", true),
        new(RestoreTest, "Safety", "Test that a backup can be restored", "A backup counts only if it can be read back.", "/admin/backups", true),
        new("downtime", "Safety", "Print the downtime forms and practice with them", "People need to know them before they need them.", "/downtime/forms", false),
        new("training", "Safety", "Train everyone who will use the system and record it", "Practice on a training copy, never on the live one.", "/competency", false),
        new("validation", "Safety", "Finish your own validation and have it signed", "The facility validates the system for its own use before patients depend on it.", null, false)
    ];

    public static SetupStep? Find(string key) => Steps.FirstOrDefault(s => s.Key == key);
}
