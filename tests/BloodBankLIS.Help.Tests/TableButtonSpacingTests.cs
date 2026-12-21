namespace BloodBankLIS.Help.Tests;

/// <summary>Row buttons never touch (end-user testing loop 3 tick 169).</summary>
public class TableButtonSpacingTests
{
    // TEST-BB-1512: the stylesheet spaces neighbouring buttons in a table cell, so a row's "Results" and "Correct" stay apart
    // when an @if block leaves no whitespace between them (Reagent QC).
    [Fact]
    public void Stylesheet_SpacesNeighbouringRowButtons()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BloodBankLIS.slnx")))
        {
            dir = dir.Parent;
        }

        var css = File.ReadAllText(Path.Combine(dir!.FullName, "src", "BloodBankLIS.Web", "wwwroot", "app.css"));
        Assert.Contains("table.bb td > .btn + .btn { margin-left: .35rem; }", css);
    }
}
