using BloodBankLIS.Domain.Entities;

namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// OCD-091 (decided 2026-11-14, crossmatches revised 2026-12-20): a result read on paper while its specimen was still
/// acceptable, entered after the specimen has expired. A patient test result (option C) needs the time tested within the
/// specimen's validity, in a recorded outage, and a reason. A crossmatch is refused by default: the specimen's expiration is
/// extended on the chart first, as for any crossmatch on an expired specimen (OCD-050). The specimen stays expired for
/// anything new: the entry only documents what was done.
/// </summary>
public static class ExpiredSpecimenBackEntryRule
{
    public const string Code = "SPEC-EXPIRED-BACKENTRY";
    public const int MaxReasonLength = 500;

    public enum Kind
    {
        PatientTest,
        Crossmatch
    }

    /// <summary>The facility setting's default for each kind (OCD-091 as decided): 2 for patient tests, 0 for crossmatches (revised 2026-12-20).</summary>
    public static int DefaultRequirement(Kind kind) => kind == Kind.Crossmatch ? 0 : 2;

    /// <summary>The checks that hold at entry and again at verification (no reason needed then).</summary>
    /// <param name="requirement">Facility setting: 0 refused; 1 tested before expiry; 2 also in a recorded outage. The decided default when null.</param>
    public static RuleResult EvaluateTime(Kind kind, DateTime testedUtc, DateTime? specimenExpiresUtc, IEnumerable<DowntimeEpisode> outages,
        int? requirement = null)
    {
        var need = requirement ?? DefaultRequirement(kind);
        if (need <= 0)
        {
            return RuleResult.HardStop(Code, kind == Kind.Crossmatch
                ? "The specimen has expired. To enter a crossmatch read on paper on it, extend its expiration on the patient's chart (Specimens tab) first; otherwise test a new specimen (OCD-091)."
                : "The specimen has expired. This facility does not enter a patient test read on paper on a specimen that has expired since (OCD-091); test a new specimen.");
        }

        if (specimenExpiresUtc is DateTime expires && testedUtc >= expires)
        {
            return RuleResult.HardStop(Code,
                $"The specimen had expired ({ClinicalTimeText.Local(expires)}) before the time tested; the result cannot be entered on it.");
        }

        if (need >= 2 && DowntimeEpisodeRule.Covering(outages, testedUtc) is null)
        {
            return RuleResult.HardStop(Code,
                $"The specimen has expired. A {(kind == Kind.Crossmatch ? "crossmatch" : "patient test")} read on paper can be entered on it only when the time tested falls in a recorded outage (OCD-091). Record the outage on the Downtime page first, or check the time tested.");
        }

        return RuleResult.Pass(Code);
    }

    public static RuleResult Evaluate(Kind kind, DateTime testedUtc, DateTime? specimenExpiresUtc, IEnumerable<DowntimeEpisode> outages, string? reason,
        int? requirement = null)
    {
        var time = EvaluateTime(kind, testedUtc, specimenExpiresUtc, outages, requirement);
        if (time.Severity == RuleSeverity.HardStop)
        {
            return time;
        }

        var text = reason?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            return RuleResult.HardStop(Code, "The specimen has expired since it was tested. Give the reason for entering the result now (OCD-091).");
        }

        return text.Length > MaxReasonLength
            ? RuleResult.HardStop(Code, $"Keep the reason to {MaxReasonLength} characters.")
            : RuleResult.Pass(Code);
    }
}
