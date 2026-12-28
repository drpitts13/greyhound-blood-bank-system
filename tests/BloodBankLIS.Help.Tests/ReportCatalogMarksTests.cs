using BloodBankLIS.Application.Reporting;
using BloodBankLIS.Domain.Reporting;
using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The report catalog leaves out marks that read the same on every row (end-user testing loop 3 tick 145).</summary>
public class ReportCatalogMarksTests : BunitContext
{
    private static ReportSummaryDto R(long id, bool builtIn, ReportKind kind) =>
        new() { Id = id, Code = $"RPT-{id}", Name = $"Report {id}", Kind = kind, IsSystemOwned = builtIn };

    // TEST-BB-1495: with only built-in visual reports, no "ready to run" and no Kind column; with a facility SQL report
    // added, both come back.
    [Fact]
    public void Catalog_UniformMarksHidden_MixedShown()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/reports"] = new List<ReportSummaryDto> { R(1, true, ReportKind.Visual), R(2, true, ReportKind.Visual) }
        });
        var page = Render<Reports>();
        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll("tbody tr").Count));
        Assert.DoesNotContain("ready to run", page.Markup);
        Assert.Empty(page.FindAll("[data-report-kind]"));

        IReadOnlyCollection<ReportSummaryDto> mixed = [R(1, true, ReportKind.Visual), R(3, false, ReportKind.Sql)];
        Assert.True(Reports.MarkBuiltIn(mixed));
        Assert.True(Reports.ShowKind(mixed));
    }
}
