using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// Keeps antibody-identification workups specimen-scoped when possible and
/// prevents two open workups from claiming the same identification-of-record.
/// This does not identify antibodies.
/// </summary>
public static class AntibodyIdentificationWorkupScopeRule
{
    public const string UnscopedCode = "ABID-WORKUP-UNSCOPED";
    public const string OverlappingOpenCode = "ABID-WORKUP-DUP-OPEN";
    public const string SpecimenLinkCode = "ABID-WORKUP-SPECIMEN";
    public const string SpecimenUnusableCode = "ABID-WORKUP-SPEC-UNUSABLE";
    public const string SpecimenExpiredCode = "ABID-WORKUP-SPEC-EXPIRED";
    public const string SpecimenNotReadyCode = "ABID-WORKUP-SPEC-NOT-READY";
    public const string SpecimenUnacceptedCode = "ABID-WORKUP-SPEC-UNACCEPTED";
    public const string MergeDuplicateOpenCode = "ABID-MERGE-DUP-OPEN";
    public const string MergeWorkupCode = "ABID-MERGE-WORKUP";

    public static RuleResult EvaluateSpecimenScope(bool hasSpecimen) =>
        hasSpecimen
            ? RuleResult.Pass(UnscopedCode)
            : RuleResult.Warning(
                UnscopedCode,
                "This antibody-identification workup is not linked to a specimen. It is the identification of record for the whole patient and free-text ABID results cannot be verified until it is completed or voided. Link a specimen on this workup to narrow the identification of record.");

    public static RuleResult EvaluateOverlappingOpen(
        bool creatingUnscoped,
        bool hasOpenUnscoped,
        bool hasOpenOnSameSpecimen,
        bool hasAnyOpen,
        bool hasOpenOnUnusableSpecimen = false)
    {
        if (hasOpenUnscoped)
        {
            return RuleResult.HardStop(
                OverlappingOpenCode,
                "An unscoped open antibody-identification workup already exists for this patient. Complete or void it before opening another.");
        }

        if (hasOpenOnUnusableSpecimen)
        {
            return RuleResult.HardStop(
                OverlappingOpenCode,
                "An open antibody-identification workup is linked to a rejected, cancelled, expired, not-yet-received, or not-yet-accepted specimen and remains the identification of record for this patient. Void it, complete it when still allowed, or link a usable specimen before opening another.");
        }

        if (creatingUnscoped && hasAnyOpen)
        {
            return RuleResult.HardStop(
                OverlappingOpenCode,
                "An open antibody-identification workup already exists. An unscoped workup cannot be added while another workup is open.");
        }

        if (hasOpenOnSameSpecimen)
        {
            return RuleResult.HardStop(
                OverlappingOpenCode,
                "An open antibody-identification workup already exists for this specimen. Complete or void it before opening another.");
        }

        return RuleResult.Pass(OverlappingOpenCode);
    }

    /// <summary>
    /// Merge must not leave two open identifications of record on the survivor,
    /// and must not leave a workup on a merged-away record.
    /// </summary>
    public static RuleResult EvaluateMergeOpenWorkups(bool survivorHasOpen, bool duplicateHasOpen)
    {
        if (survivorHasOpen && duplicateHasOpen)
        {
            return RuleResult.HardStop(
                MergeDuplicateOpenCode,
                "Both records have an open antibody-identification workup. Complete or void one before merging so the survivor has a single identification of record.");
        }

        if (survivorHasOpen || duplicateHasOpen)
        {
            return RuleResult.Warning(
                MergeWorkupCode,
                "An open antibody-identification workup will remain the identification of record on the surviving patient. Merge does not identify antibodies.");
        }

        return RuleResult.Pass(MergeWorkupCode);
    }

    public static RuleResult EvaluateCanLinkSpecimen(AntibodyWorkupStatus status) =>
        status is AntibodyWorkupStatus.Completed or AntibodyWorkupStatus.Voided
            ? RuleResult.HardStop(
                SpecimenLinkCode,
                "A completed or voided antibody-identification workup cannot change specimen scope.")
            : RuleResult.Pass(SpecimenLinkCode);

    public static RuleResult EvaluateSpecimenUsable(SpecimenStatus status, bool completing)
    {
        if (status is SpecimenStatus.Rejected or SpecimenStatus.Cancelled)
        {
            return RuleResult.HardStop(
                SpecimenUnusableCode,
                "A rejected or cancelled specimen cannot be the identification-of-record scope for an antibody-identification workup.");
        }

        if (status == SpecimenStatus.Expired)
        {
            return completing
                ? RuleResult.Warning(
                    SpecimenExpiredCode,
                    "The linked specimen is expired. Completing still posts only technologist-Identified antibodies. Confirm this specimen remains the identification of record.")
                : RuleResult.HardStop(
                    SpecimenUnusableCode,
                    "An expired specimen cannot be linked as the identification-of-record scope for an antibody-identification workup.");
        }

        return RuleResult.Pass(SpecimenUnusableCode);
    }

    public static RuleResult EvaluateSpecimenExpiration(DateTime? expiresUtc, DateTime nowUtc, bool completing)
    {
        if (expiresUtc is DateTime expired && nowUtc >= expired)
        {
            return completing
                ? RuleResult.Warning(
                    SpecimenExpiredCode,
                    "The linked specimen expiration has passed. Completing still posts only technologist-Identified antibodies. Confirm this specimen remains the identification of record.")
                : RuleResult.HardStop(
                    SpecimenExpiredCode,
                    "An expired specimen cannot be the identification-of-record scope for a new or relinked antibody-identification workup.");
        }

        return RuleResult.Pass(SpecimenExpiredCode);
    }

    /// <summary>
    /// Collected specimens have not entered the lab. Received specimens are
    /// in the lab but not yet accepted. This does not identify antibodies.
    /// </summary>
    public static RuleResult EvaluateSpecimenReadiness(SpecimenStatus status, bool completing)
    {
        if (status == SpecimenStatus.Collected)
        {
            return RuleResult.HardStop(
                SpecimenNotReadyCode,
                "A collected specimen that has not been received cannot be the identification-of-record scope for an antibody-identification workup.");
        }

        if (status == SpecimenStatus.Received)
        {
            return RuleResult.Warning(
                SpecimenUnacceptedCode,
                completing
                    ? "The linked specimen is received but not accepted. Completing still posts only technologist-Identified antibodies. Confirm this specimen remains the identification of record."
                    : "The specimen is received but not accepted. It can be linked as identification-of-record scope; accept the specimen before treating it as fully released for testing.");
        }

        return RuleResult.Pass(SpecimenUnacceptedCode);
    }

    /// <summary>
    /// Rejected, cancelled, expired-status, clock-expired, Received
    /// (not yet accepted), or Collected (not yet received) linked
    /// specimens cannot keep exclusive specimen scope. The open workup
    /// is the identification of record for the patient until void,
    /// complete (when still allowed), or re-link. This does not identify
    /// antibodies.
    /// </summary>
    public static bool IsPatientWideIdentificationScope(
        SpecimenStatus status,
        DateTime? expiresUtc,
        DateTime nowUtc)
    {
        if (status is SpecimenStatus.Rejected or SpecimenStatus.Cancelled
            or SpecimenStatus.Expired or SpecimenStatus.Received
            or SpecimenStatus.Collected)
        {
            return true;
        }

        return expiresUtc is DateTime expired && nowUtc >= expired;
    }

    public static bool IsReceivedNotAccepted(SpecimenStatus status) =>
        status == SpecimenStatus.Received;

    public static bool IsCollectedNotReceived(SpecimenStatus status) =>
        status == SpecimenStatus.Collected;

    public static bool IsRejectedOrCancelled(SpecimenStatus status) =>
        status is SpecimenStatus.Rejected or SpecimenStatus.Cancelled;
}
