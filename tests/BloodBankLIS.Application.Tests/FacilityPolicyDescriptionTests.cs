using BloodBankLIS.Application.Admin;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Tests;

// TEST-BB-1431 (end-user testing loop 3 tick 71): Facility Policies shows the catalog's description, not the copy stored
// when the setting was added, so rewording a setting reaches databases that already have it.
public class FacilityPolicyDescriptionTests
{
    [Fact]
    public void PolicyRow_ShowsTheCatalogDescription_NotTheStoredCopy()
    {
        var definition = FacilityPolicyCatalog.All.First(d => d.Key == FacilityPolicyKeys.SpecimenRetentionDays);
        var stored = new SystemSetting { Key = definition.Key, Value = "0", Description = "Old wording stored when the setting was added." };

        Assert.Equal(definition.Description, FacilityPolicyDto.From(stored, definition).Description);
    }
}
