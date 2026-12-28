using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Application.Reporting;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace BloodBankLIS.Printing.Rendering;

/// <summary>Patients, stock, and blank forms, in that order, each starting on a new page.</summary>
public sealed class DowntimePacketRenderer : IDowntimePacketRenderer
{
    private const int BlankRows = 14;

    static DowntimePacketRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;
    }

    public byte[] ToPdf(DowntimePacketModel model) => Document.Create(container =>
    {
        Section(container, model, "Patients with current work",
            "History only. Type the current specimen and do every check your downtime procedure asks for before you issue.", column =>
        {
            if (model.Patients.Count == 0) column.Item().Text("No patient has a current specimen, an open order, or a reserved unit.");
            else column.Item().Table(table =>
            {
                Columns(table, 3, 2, 1.4f, 3, 3, 3, 3);
                Header(table, "Patient", "MRN", "Type", "Antibodies", "Requirements", "Specimens (until, UTC)", "Reserved units");
                foreach (var p in model.Patients)
                {
                    Row(table, $"{p.Name}\nDOB {p.DateOfBirth:yyyy-MM-dd}", p.Mrn, p.BloodType ?? "none on file", Lines(p.Antibodies, "none on file"), Lines(p.Requirements, "none on file"), Lines(p.Specimens, "none current"), Lines(p.Reserved, "none"));
                }
            });
        });
        Section(container, model, "Units on the shelf", "As recorded when this was built. Check the label and the expiry on the unit itself.", column =>
        {
            if (model.Units.Count == 0) column.Item().Text("No units are on the shelf.");
            else column.Item().Table(table =>
            {
                Columns(table, 3.6f, 2.8f, 0.8f, 2.8f, 1.8f, 2);
                Header(table, "Product", "Unit", "Type", "Location", "Expires (UTC)", "Held only for MRN");
                foreach (var u in model.Units) Row(table, u.Product, u.UnitNumber, u.BloodType, u.Location, u.ExpiresUtc.FacilityText(), u.OnlyFor ?? "");
            });
        });
        Form(container, model, "Blank form: specimens received", "Patient name", "MRN", "Date of birth", "Collected (date, time)", "Collected by", "Received by, time");
        Form(container, model, "Blank form: test results", "Patient name, MRN", "Specimen", "Test", "Reactions", "Result", "Tech, time", "Checked by");
        Form(container, model, "Blank form: units issued", "Patient name, MRN", "Date of birth", "Unit number", "Product, type", "Expires", "Crossmatch", "Looks normal", "Issued by, checked by", "Taken by, time");
        Form(container, model, "Blank form: emergency release", "Patient name or temporary ID", "MRN", "Unit number", "Product, type", "Tests not finished", "Physician and signature", "Issued by, time");
        Form(container, model, "Blank form: enter into the system afterward", "What happened", "Patient, MRN", "Unit or specimen", "Paper form page", "Entered by, time", "Checked by");
    }).GeneratePdf();

    private static void Form(IDocumentContainer container, DowntimePacketModel model, string title, params string[] columns) =>
        Section(container, model, title, "Write clearly. Keep every page for entry when the system is back.", content => content.Item().Table(table =>
        {
            Columns(table, columns.Select(_ => 1f).ToArray());
            Header(table, columns);
            for (var i = 0; i < BlankRows * columns.Length; i++) table.Cell().Border(0.5f).BorderColor(Colors.Grey.Medium).Height(28).Text(string.Empty);
        }));

    private static void Section(IDocumentContainer container, DowntimePacketModel model, string title, string note, Action<ColumnDescriptor> body) => container.Page(page =>
    {
        page.Size(PageSizes.Letter.Landscape());
        page.Margin(28);
        page.DefaultTextStyle(style => style.FontSize(8.5f));
        page.Header().PaddingBottom(6).Column(column =>
        {
            column.Item().Text(title).FontSize(14).Bold();
            column.Item().Text($"Downtime packet. As of {model.BuiltUtc.FacilityStamp()}. {note}").Italic();
        });
        page.Content().Column(body);
        page.Footer().Row(row =>
        {
            row.RelativeItem().Text("Contains patient information. Shred when it is replaced.").FontSize(8);
            row.ConstantItem(100).AlignRight().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(8));
                text.Span("Page ");
                text.CurrentPageNumber();
                text.Span(" of ");
                text.TotalPages();
            });
        });
    });

    private static void Columns(TableDescriptor table, params float[] widths) => table.ColumnsDefinition(definition =>
    {
        foreach (var width in widths) definition.RelativeColumn(width);
    });

    private static void Header(TableDescriptor table, params string[] names) => table.Header(header =>
    {
        foreach (var name in names) header.Cell().BorderBottom(1).Padding(3).Text(name).SemiBold();
    });

    private static void Row(TableDescriptor table, params string[] cells)
    {
        foreach (var cell in cells) table.Cell().BorderBottom(0.4f).BorderColor(Colors.Grey.Lighten1).Padding(3).Text(cell);
    }

    private static string Lines(IReadOnlyList<string> values, string empty) => values.Count == 0 ? empty : string.Join("\n", values);
}
