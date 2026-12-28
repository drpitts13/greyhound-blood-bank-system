using BloodBankLIS.Application.Supply;

namespace BloodBankLIS.Printing.Rendering;

/// <summary>A 3 by 1.25 inch label for each shelf.</summary>
public sealed class ShelfLabelRenderer : IShelfLabelRenderer
{
    public byte[] ToPdf(IReadOnlyList<ShelfLabel> labels) => PdfLabelRenderer.RenderAll(labels.Select(l => new LabelDocument(609, 254,
    [
        new LabelText(30, 18, l.Shelf, 44, 44, bold: true),
        new LabelText(30, 72, l.Location, 26, 26),
        new LabelBarcode(30, 112, l.Barcode, 90)
    ])).ToList()).Pdf!;
}
