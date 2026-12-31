namespace BloodBankLIS.Web.Services;

/// <summary>Changes staff will notice, newest first. Add an entry when a release changes how people work.</summary>
public static class WhatsNew
{
    public static readonly IReadOnlyList<(DateOnly Day, IReadOnlyList<(string Title, string Text)> Items)> Entries =
    [
        (new DateOnly(2026, 12, 31),
        [
            ("Find anything", "Press Ctrl+K to go to a screen, an action, or a record. Star the screens you use most."),
            ("One step at a time", "Issuing a unit and receiving a delivery go step by step and end with a read-back. An emergency still shows the whole form."),
            ("Who is this", "The patient's name, MRN, type, and antibodies stay in view on the chart. A number you type shows whose it is."),
            ("Side by side", "On the test worklist the entry opens beside the list. Compatibility shows the patient and the unit together."),
            ("Stock at a glance", "Inventory starts with a grid of units ready to use, by product and blood type."),
            ("Your own lists and dashboard", "Choose columns and rows for each list, and hide, add, or move dashboard cards."),
            ("Your entries are kept", "If the page closes while you type, the form offers your entries back for 24 hours."),
            ("Colors and marks", "Each status color now has its own mark. The account menu explains them.")
        ])
    ];

    public static string Newest => Entries[0].Day.ToString("yyyy-MM-dd");
}
