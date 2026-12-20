using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Domain.Tests;

public class SpecimenTypeCompatibilityRuleTests
{
    [Fact]
    public void RequiredSpecimenType_Mismatch_HardStops()
    {
        var eval = SpecimenTypeCompatibilityRule.Evaluate("SERUM", "ABORH", "EDTA", new HashSet<string>(StringComparer.OrdinalIgnoreCase));

        Assert.True(eval.IsHardStopped);
        Assert.Contains(eval.HardStops, r => r.Code == "SPECIMEN.TYPE.REQUIRED");
    }

    [Fact]
    public void ExcludedTest_HardStops()
    {
        var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "XM" };
        var eval = SpecimenTypeCompatibilityRule.Evaluate("SERUM", "XM", null, excluded);

        Assert.True(eval.IsHardStopped);
        Assert.Contains(eval.HardStops, r => r.Code == "SPECIMEN.TYPE.EXCLUDED");
    }

    [Fact]
    public void CompatibleSpecimen_Passes()
    {
        var eval = SpecimenTypeCompatibilityRule.Evaluate("EDTA", "ABORH", "EDTA", new HashSet<string>(StringComparer.OrdinalIgnoreCase));

        Assert.False(eval.IsHardStopped);
    }

    // TEST-BB-1473 (OCD-095): a mismatch needs a reason and who authorized it to be saved; with the setting off it is refused.
    [Fact]
    public void EvaluateOverride_NeedsReasonAndAuthorizer_UnlessOff()
    {
        var mismatch = SpecimenTypeCompatibilityRule.Evaluate("EDTA", "ABSC", "SERUM", new HashSet<string>());

        var missing = SpecimenTypeCompatibilityRule.EvaluateOverride(mismatch, true, "Only specimen", null);
        Assert.Equal(SpecimenTypeCompatibilityRule.OverrideCode, missing.HardStops.Single().Code);

        var allowed = SpecimenTypeCompatibilityRule.EvaluateOverride(mismatch, true, "Only specimen", "Dr. A");
        Assert.False(allowed.IsHardStopped);
        Assert.Equal(SpecimenTypeCompatibilityRule.RequiredCode, allowed.Warnings.Single().Code);

        var off = SpecimenTypeCompatibilityRule.EvaluateOverride(mismatch, false, "Only specimen", "Dr. A");
        Assert.Contains("Overrides are off", off.HardStops.Single().Message);

        var accepted = SpecimenTypeCompatibilityRule.Evaluate("SERUM", "ABSC", "SERUM", new HashSet<string>());
        Assert.False(SpecimenTypeCompatibilityRule.EvaluateOverride(accepted, true, null, null).IsHardStopped);
    }
}
