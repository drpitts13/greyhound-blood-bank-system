using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Application.Bench;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace BloodBankLIS.Printing.Rendering;

/// <summary>One section per test, starting on its own page, with empty boxes to write reactions in.</summary>
public sealed class BenchWorksheetRenderer : IBenchWorksheetRenderer
{
    /// <summary>More boxes than this do not fit across a landscape page, so the rest go on a second line.</summary>
    private const int BoxesPerLine = 14;

    static BenchWorksheetRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;
    }

    public byte[] ToPdf(WorksheetModel model) => Document.Create(container =>
    {
        foreach (var test in model.Tests)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.Letter.Landscape());
                page.Margin(28);
                page.DefaultTextStyle(style => style.FontSize(9));
                page.Header().PaddingBottom(6).Row(row =>
                {
                    row.RelativeItem().Text($"{test.Name} ({test.Code})").FontSize(14).Bold();
                    row.ConstantItem(230).AlignRight().Text("Tech ______________  Date ____________");
                });
                page.Content().Column(column =>
                {
                    column.Item().PaddingBottom(4).Text("Working paper. Enter and verify results in the system. The blood type shown is the one on record, not today's result.").Italic().FontSize(8);
                    foreach (var item in test.Rows)
                    {
                        column.Item().ShowEntire().BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingVertical(5).Column(entry =>
                        {
                            entry.Item().Text(text =>
                            {
                                text.Span(item.PatientName).SemiBold();
                                text.Span($"   MRN {item.Mrn}   Specimen {item.Accession ?? "none"}   {item.Priority}");
                                text.Span($"   On record: {item.BloodType ?? "no type"}{(item.Antibodies is null ? "" : $"; {item.Antibodies}")}");
                                if (item.DueUtc is DateTime due) text.Span($"   Due {due.FacilityText()}");
                            });
                            foreach (var line in test.Columns.Chunk(BoxesPerLine))
                            {
                                entry.Item().PaddingTop(3).Row(row =>
                                {
                                    foreach (var name in line)
                                    {
                                        row.RelativeItem().Border(0.5f).BorderColor(Colors.Grey.Darken1).Height(30).Padding(2).Text(name).FontSize(6.5f);
                                    }
                                });
                            }
                        });
                    }
                });
                page.Footer().Row(row =>
                {
                    row.RelativeItem().Text($"Printed {model.PrintedUtc.FacilityStamp()} by {model.PrintedBy}").FontSize(8);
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
        }
    }).GeneratePdf();
}
