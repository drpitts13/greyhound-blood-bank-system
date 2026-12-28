using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The downtime snapshot says in words whether the audit trail is intact (end-user testing loop 3 tick 129).</summary>
public class DowntimeAuditChainWordingTests : BunitContext
{
    private static DowntimeReconciliationSnapshot Snapshot(string code, string message) =>
        new(DateTime.UtcNow, 2, 13, 6, 2, 5325, 0, code, message);

    // TEST-BB-1481: an intact chain reads "Audit trail intact", a broken one is an error telling the user to tell IT, the rule
    // code is only a tooltip, and the outbound HL7 row no longer says "nacked".
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Snapshot_SaysWhetherTheAuditTrailIsIntact(bool intact)
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/compliance/downtime-reconciliation"] = intact
                ? Snapshot(AuditHashChainRule.OkCode, "Hashed audit rows form a contiguous chain.")
                : Snapshot(AuditHashChainRule.LinkCode, "Row 42 does not link to row 41."),
            ["/api/compliance/downtime-episodes"] = new List<DowntimeEpisodeDto>()
        });
        var page = Render<DowntimeReconciliation>();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-audit-chain]")));

        var chain = page.Find("[data-audit-chain]");
        Assert.StartsWith(intact ? "Audit trail intact:" : "Audit trail check failed:", chain.TextContent.Trim());
        Assert.DoesNotContain("AUDIT-CHAIN", chain.TextContent);
        Assert.Equal(intact ? "muted" : "alert alert-error", chain.GetAttribute("class"));
        Assert.DoesNotContain("nacked", page.Markup);
    }
}
