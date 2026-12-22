using BloodBankLIS.Application.Admin;
using BloodBankLIS.Web.Components.Pages.Admin;
using BloodBankLIS.Web.Components.Shared;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Roles explains the security level; the report designer's SQL reference is named and scrolls into view (end-user testing loop 3 tick 94).</summary>
public class RolesAndSqlReferenceTests : BunitContext
{
    // TEST-BB-1447: Roles heads the column Security level and the edit form says what the level is for, with a link to
    // Exceptions; the SQL reference panel is titled SQL reference and scrolls into view when opened.
    [Fact]
    public void SecurityLevel_IsExplained_AndTheSqlReferenceScrollsIntoView()
    {
        var tech = new AdminRoleDto(2, "Technologist", "Routine bench work", 1, new List<string> { "patient.view" });
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/admin/roles"] = new List<AdminRoleDto> { tech },
            ["/api/admin/roles/2"] = tech,
            ["/api/admin/permissions"] = new List<string> { "patient.view" }
        });

        var roles = Render<AdminRoles>();
        roles.WaitForAssertion(() => Assert.Contains("Technologist", roles.Markup));
        Assert.Contains("<th>Security level</th>", roles.Markup);
        roles.FindAll("button").First(b => b.TextContent.Trim() == "Edit").Click();
        roles.WaitForAssertion(() => Assert.NotNull(roles.Find("[data-security-level-hint] a[href='/admin/exceptions']")));

        var sql = Render<SqlReportHelpPanel>();
        Assert.Equal("SQL reference", sql.Find("h3").TextContent);
        Assert.True(sql.Find("[data-sql-reference]").HasAttribute("data-scroll-on-show"));
    }
}
