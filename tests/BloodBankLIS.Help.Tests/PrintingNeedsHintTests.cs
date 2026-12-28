using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Each Print on the Printing page waits for what it prints and says so (end-user testing loop 3 tick 132).</summary>
public class PrintingNeedsHintTests : BunitContext
{
    // TEST-BB-1483: with nothing entered, all three Print buttons are disabled with a hint naming what is missing; typing an
    // accession number enables the specimen label's Print and clears its hint, and Enter no longer prints an empty field.
    [Fact]
    public void PrintButtons_WaitForTheirField()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var page = Render<Printing>();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-print-needs='specimen']")));

        var prints = page.FindAll("button.btn-primary").Where(b => b.TextContent.Trim() == "Print").ToList();
        Assert.Equal(3, prints.Count);
        Assert.All(prints, b => Assert.True(b.HasAttribute("disabled")));
        Assert.Contains("accession number", page.Find("[data-print-needs='specimen']").TextContent);
        Assert.Contains("issued unit", page.Find("[data-print-needs='tag']").TextContent);
        Assert.Contains("Choose a unit", page.Find("[data-print-needs='component']").TextContent);

        page.Find("input[placeholder^='Type or scan']").Input("ACC0001");
        Assert.Empty(page.FindAll("[data-print-needs='specimen']"));
        Assert.False(page.FindAll("button.btn-primary").First(b => b.TextContent.Trim() == "Print").HasAttribute("disabled"));
    }
}
