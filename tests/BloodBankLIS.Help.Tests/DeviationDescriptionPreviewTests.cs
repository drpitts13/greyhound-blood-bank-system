using BloodBankLIS.Web.Components.Pages;

namespace BloodBankLIS.Help.Tests;

/// <summary>The deviation list shows the start of a long description, with the rest a click away (end-user testing loop 3 tick 126).</summary>
public class DeviationDescriptionPreviewTests
{
    // TEST-BB-1479: a short description is shown whole; a long one (an excursion naming every quarantined unit) is cut at a
    // word within the first 200 characters and ends with "…".
    [Fact]
    public void DescriptionPreview_CutsLongDescriptionsAtAWord()
    {
        Assert.Null(Deviations.DescriptionPreview("Unit found in the wrong refrigerator."));
        Assert.Null(Deviations.DescriptionPreview(null));

        var units = string.Join(", ", Enumerable.Range(1, 30).Select(i => $"W00012300{i:D5}"));
        var description = $"Main Blood Bank Refrigerator read 8.5 °C against a range of 1.0 to 6.0 °C. 30 unit(s) quarantined automatically ({units}).";
        var preview = Deviations.DescriptionPreview(description)!;

        Assert.StartsWith("Main Blood Bank Refrigerator read 8.5 °C", preview);
        Assert.EndsWith(" …", preview);
        Assert.True(preview.Length <= Deviations.DescriptionPreviewLength + 2);
        Assert.True(description.StartsWith(preview[..^2]), preview);
    }
}
