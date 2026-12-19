using BloodBankLIS.Application.Admin;
using BloodBankLIS.Web.Components.Pages.Admin;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Reference-only exceptions show no level or override setting (end-user testing loop 3 tick 95).</summary>
public class ExceptionsReferenceOnlyTests : BunitContext
{
    // TEST-BB-1448: a reference-only stop lists — for level and Overridable, and its editor has neither field; an
    // overridable stop shows and edits both.
    [Fact]
    public void ReferenceOnlyStop_HasNoLevelOrOverrideSetting()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/exceptions"] = new List<ExceptionDefinitionDto>
            {
                new(1, "ISS-ABO-COMPAT", "ABO incompatibility", null, 0, false, true),
                new(2, "ISS-ANTIGEN-NEG", "Antigen-negative requirement not met", null, 2, true, true)
            }
        });
        var page = Render<AdminExceptions>();
        page.WaitForAssertion(() => Assert.Contains("ISS-ABO-COMPAT", page.Markup));
        Assert.Contains("<th>Min security level</th>", page.Markup);

        var rows = page.FindAll("tbody tr");
        var abo = rows.Single(r => r.TextContent.Contains("ISS-ABO-COMPAT"));
        Assert.NotNull(abo.QuerySelector("[data-reference-only]"));
        Assert.Null(rows.Single(r => r.TextContent.Contains("ISS-ANTIGEN-NEG")).QuerySelector("[data-reference-only]"));

        abo.QuerySelectorAll("button").First(b => b.TextContent.Trim() == "Edit").Click();
        Assert.Empty(page.FindAll("[data-min-level]"));
        Assert.DoesNotContain("> Overridable</label>", page.Markup);
        Assert.NotNull(page.Find("[data-override-reference-note]"));

        page.FindAll("tbody tr").Single(r => r.TextContent.Contains("ISS-ANTIGEN-NEG"))
            .QuerySelectorAll("button").First(b => b.TextContent.Trim() == "Edit").Click();
        Assert.NotNull(page.Find("[data-min-level]"));
        Assert.Contains("> Overridable</label>", page.Markup);
    }
}
