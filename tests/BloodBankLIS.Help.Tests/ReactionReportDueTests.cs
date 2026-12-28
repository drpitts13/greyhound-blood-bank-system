using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The reaction board shows a report due date only when one is due (end-user testing loop 3 tick 125).</summary>
public class ReactionReportDueTests : BunitContext
{
    private static ReactionInvestigationDto Case(long id, bool fatality, DateTime? reportDue) => new(
        Id: id, TransfusionEventId: 1, PatientId: 6, BloodProductId: 9, ReportedUtc: DateTime.UtcNow.AddHours(-3),
        ReportedBy: "tech", ReactionType: "Febrile non-hemolytic", Severity: fatality ? ReactionSeverity.Fatal : ReactionSeverity.Mild,
        Findings: null, Conclusions: null, FollowUp: null, Status: ReactionInvestigationStatus.UnderReview, Disposition: null,
        ProductAtFault: false, IsFatality: fatality,
        FatalityNotificationStatus: fatality ? FatalityNotificationStatus.Pending : FatalityNotificationStatus.NotApplicable,
        WrittenReportDueUtc: reportDue, CberNotifiedUtc: null, WrittenReportSubmittedUtc: null, FatalityFollowUpDue: false);

    // TEST-BB-1478: a fatality row shows "Report due" with its date; a row with no report due shows nothing, not "Report due —".
    [Fact]
    public void Board_ShowsReportDueOnlyWhenDue()
    {
        var due = new DateTime(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/reaction-investigations"] = new List<ReactionInvestigationDto> { Case(1, false, null), Case(2, true, due) }
        });

        var page = Render<Reactions>();
        page.WaitForAssertion(() => Assert.Single(page.FindAll("[data-reaction-report-due]")));

        Assert.Contains($"Report due {BloodBankLIS.Domain.Rules.FacilityTime.ToLocal(due):yyyy-MM-dd}", page.Find("[data-reaction-report-due]").TextContent);
        Assert.DoesNotContain("Report due —", page.Markup);
    }
}
