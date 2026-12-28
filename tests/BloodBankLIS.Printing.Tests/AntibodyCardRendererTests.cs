using System.Text;
using BloodBankLIS.Application.Patients;
using BloodBankLIS.Printing.Rendering;
using Xunit;

namespace BloodBankLIS.Printing.Tests;

public class AntibodyCardRendererTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(25)]
    public void ToPdf_FitsShortAndLongAntibodyLists(int count)
    {
        var pdf = new AntibodyCardRenderer().ToPdf(new AntibodyCardModel(
            "Sample, Pat", "MRN-1", new DateOnly(1970, 5, 6), "A Positive",
            Enumerable.Range(1, count).Select(i => $"anti-{i}").ToList(), ["Irradiated"], new DateTime(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc), "tech1"));

        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }
}
