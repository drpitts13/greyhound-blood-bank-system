namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// Validates whether a test may be performed on a specimen type.
/// </summary>
public static class SpecimenTypeCompatibilityRule
{
    public const string RequiredCode = "SPECIMEN.TYPE.REQUIRED";
    public const string ExcludedCode = "SPECIMEN.TYPE.EXCLUDED";
    public const string OverrideCode = "SPECIMEN.TYPE.OVERRIDE";
    public const int MaxReasonLength = 500;

    /// <summary>The rule codes a specimen-type override is recorded under.</summary>
    public static readonly IReadOnlyList<string> Codes = [RequiredCode, ExcludedCode];

    public static RuleEvaluation Evaluate(
        string specimenTypeCode,
        string testCode,
        string? requiredSpecimenType,
        IReadOnlySet<string> excludedTestCodes)
    {
        var results = new List<RuleResult>();
        var normalizedType = specimenTypeCode.Trim();
        var normalizedTest = testCode.Trim();

        if (!AcceptedSpecimenTypes.Accepts(requiredSpecimenType, normalizedType))
        {
            results.Add(RuleResult.HardStop(
                RequiredCode,
                $"Test {normalizedTest} requires specimen type {AcceptedSpecimenTypes.Describe(requiredSpecimenType)} but specimen is '{normalizedType}'."));
        }

        if (excludedTestCodes.Contains(normalizedTest))
        {
            results.Add(RuleResult.HardStop(
                ExcludedCode,
                $"Test {normalizedTest} cannot be performed on specimen type '{normalizedType}'."));
        }

        return new RuleEvaluation(results);
    }

    /// <summary>
    /// OCD-095: a hand-entered result on a specimen type the test does not accept. With the facility setting on it may be
    /// saved with a reason and who authorized it; without them, or with the setting off, it is refused.
    /// </summary>
    public static RuleEvaluation EvaluateOverride(RuleEvaluation mismatch, bool overrideAllowed, string? reason, string? authorizedBy)
    {
        if (!mismatch.IsHardStopped)
        {
            return mismatch;
        }

        var message = string.Join(" ", mismatch.HardStops.Select(h => h.Message));
        if (!overrideAllowed)
        {
            return new RuleEvaluation([RuleResult.HardStop(mismatch.HardStops.First().Code,
                $"{message} Overrides are off (Facility Policies › Result).")]);
        }

        if (string.IsNullOrWhiteSpace(reason) || string.IsNullOrWhiteSpace(authorizedBy))
        {
            return new RuleEvaluation([RuleResult.HardStop(OverrideCode,
                $"{message} To save it anyway, give the reason and who authorized it.")]);
        }

        if (reason.Trim().Length > MaxReasonLength)
        {
            return new RuleEvaluation([RuleResult.HardStop(OverrideCode, $"Keep the reason to {MaxReasonLength} characters.")]);
        }

        return new RuleEvaluation([RuleResult.Warning(mismatch.HardStops.First().Code,
            $"{message} Saved with an override: {reason.Trim()} (authorized by {authorizedBy.Trim()}).")]);
    }
}
