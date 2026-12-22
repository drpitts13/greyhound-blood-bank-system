using BloodBankLIS.Application.Specimens;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages;

namespace BloodBankLIS.Help.Tests;

/// <summary>Compatibility does not offer an expired specimen for a crossmatch (medical director, 2026-12-20).</summary>
public class CrossmatchExpiredSpecimenChoiceTests
{
    private static SpecimenDto Specimen(long id, string accession, SpecimenStatus status, DateTime? expiresUtc) =>
        new(id, accession, 1, "EDTA", null, null, null, null, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(-1), expiresUtc, status, null);

    // TEST-BB-1485: expired specimens (past their expiration, or marked Expired) are left out of the crossmatch specimen choices;
    // only the retrospective path with OCD-050 turned on keeps them.
    [Fact]
    public void ExpiredSpecimens_AreNotOffered_UnlessTheRetrospectiveExceptionIsOn()
    {
        var now = DateTime.UtcNow;
        var specimens = new[]
        {
            Specimen(1, "ACC-CURRENT", SpecimenStatus.Accepted, now.AddDays(2)),
            Specimen(2, "ACC-PAST", SpecimenStatus.Accepted, now.AddMinutes(-5)),
            Specimen(3, "ACC-MARKED", SpecimenStatus.Expired, null)
        };

        Assert.Equal(["ACC-CURRENT"], Compatibility.CrossmatchSpecimenChoices(specimens, false).Select(s => s.AccessionNumber));
        Assert.Equal(3, Compatibility.CrossmatchSpecimenChoices(specimens, true).Count);
    }
}
