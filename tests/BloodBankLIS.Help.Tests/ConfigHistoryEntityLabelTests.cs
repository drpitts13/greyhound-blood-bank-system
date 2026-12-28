using BloodBankLIS.Web.Components.Shared;

namespace BloodBankLIS.Help.Tests;

/// <summary>History tables name configuration types in words (end-user testing loop 3 tick 117).</summary>
public class ConfigHistoryEntityLabelTests
{
    // TEST-BB-1469: the Entity column uses the same names as Admin › History's filter, not code names, and a type
    // without a curated name is still split into words.
    [Theory]
    [InlineData("SystemSetting", "Facility policy")]
    [InlineData("InterfaceEndpoint", "HL7 endpoints")]
    [InlineData("TestDefinition", "Test definitions")]
    [InlineData("SpecimenLabelDesign", "Specimen label design")]
    public void EntityLabel_MatchesTheFilterNames(string entityType, string expected) =>
        Assert.Equal(expected, ConfigHistoryPanel.EntityLabel(entityType));
}
