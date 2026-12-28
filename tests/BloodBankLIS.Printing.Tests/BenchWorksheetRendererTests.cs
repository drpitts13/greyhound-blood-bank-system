using System.Text;
using BloodBankLIS.Application.Bench;
using BloodBankLIS.Printing.Rendering;
using Xunit;

namespace BloodBankLIS.Printing.Tests;

public class BenchWorksheetRendererTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(80, 14)]
    public void ToPdf_FitsShortAndLongWorksheets(int rows, int columns)
    {
        var now = new DateTime(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);
        var pdf = new BenchWorksheetRenderer().ToPdf(new WorksheetModel(now, "tech1",
        [
            new WorksheetTest("ABSC", "Antibody Screen", Enumerable.Range(1, columns).Select(i => $"Cell {i} AHG").ToList(),
                Enumerable.Range(1, rows).Select(i => new WorksheetRow($"Sample, Patient {i}", $"MRN-{i}", $"A-{i}", "O Positive", "anti-K", "Stat", now)).ToList())
        ]));

        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }
}
