using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Domain.Tests;

// TEST-BB-1432 (end-user testing loop 3 tick 72): Facility Policies groups settings by category, so one area is spelled
// one way: "Antibody ID" and "AntibodyId" were two groups.
public class FacilityPolicyCategoryTests
{
    [Fact]
    public void EachCategory_IsSpelledOneWay()
    {
        static string Key(string c) => new(c.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
        var split = FacilityPolicyCatalog.All
            .Select(d => d.Category)
            .Distinct()
            .GroupBy(Key)
            .Where(g => g.Count() > 1)
            .Select(g => string.Join(" / ", g))
            .ToList();
        Assert.Empty(split);
    }
}
