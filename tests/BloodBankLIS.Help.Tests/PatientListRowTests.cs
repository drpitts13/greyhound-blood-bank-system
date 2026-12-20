using BloodBankLIS.Application.Patients;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>The patient list rows carry only what differs between patients (end-user testing loop 3 tick 142).</summary>
public class PatientListRowTests : BunitContext
{
    private static PatientDto P(long id, string mrn, PatientStatus status) =>
        new(id, mrn, "Demo", "Pat" + id, null, new DateOnly(1980, 1, 1), Sex.Female, status, DateTime.UtcNow, "demo");

    // TEST-BB-1492: an Active patient shows no status badge and no per-row Open Lookback; a Merged one shows Merged beside
    // the name.
    [Fact]
    public void PatientList_OnlyNonActiveStatusShown_NoPerRowLookback()
    {
        CannedApi.Register(this, new Dictionary<string, object>
        {
            ["/api/patients"] = new List<PatientDto> { P(1, "MRN0001", PatientStatus.Active), P(2, "MRN0002", PatientStatus.Merged) }
        });
        var page = Render<Patients>();
        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll("table.bb tbody tr").Count));

        var status = Assert.Single(page.FindAll("[data-patient-status]"));
        Assert.Equal("Merged", status.TextContent.Trim());
        Assert.DoesNotContain("Open Lookback", page.Find("table.bb").TextContent);
    }
}
