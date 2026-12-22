namespace BloodBankLIS.Help.Tests;

/// <summary>Row buttons never touch (end-user testing loop 3 tick 169).</summary>
public class TableButtonSpacingTests
{
    // TEST-BB-1512: the stylesheet spaces neighbouring buttons in a table cell or directly in a card, so a row's "Results" and
    // "Correct" (Reagent QC) and Modify Products' "Apply to batch" and "Perform thaw" stay apart when an @if block leaves no
    // whitespace between them. Tick 183: also the sidebar's Authenticator, Sign out and Exit.
    [Fact]
    public void Stylesheet_SpacesNeighbouringRowButtons()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BloodBankLIS.slnx")))
        {
            dir = dir.Parent;
        }

        var css = File.ReadAllText(Path.Combine(dir!.FullName, "src", "BloodBankLIS.Web", "wwwroot", "app.css"));
        Assert.Contains("table.bb td > .btn + .btn, .bb-card > .btn + .btn, .bb-user > .btn + .btn { margin-left: .35rem; }", css);
    }
}
