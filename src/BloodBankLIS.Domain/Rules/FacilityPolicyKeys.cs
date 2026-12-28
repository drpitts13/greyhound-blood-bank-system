namespace BloodBankLIS.Domain.Rules;

/// <summary>Canonical facility policy keys stored in <c>SystemSettings</c>.</summary>
public static class FacilityPolicyKeys
{
    public const string SpecimenAlloimmunizationHours = "Specimen.ValidityHours.AlloimmunizationRisk";
    public const string SpecimenStandardHours = "Specimen.ValidityHours.Standard";
    public const string SpecimenLookbackDays = "Specimen.AlloimmunizationLookbackDays";
    public const string RequireSecondVerifier = "Transfusion.RequireSecondVerifier";
    public const string RequireWardReceipt = "Transfusion.RequireWardReceipt";
    public const string RetrospectiveCrossmatchDueHours = "Issue.RetrospectiveCrossmatchDueHours";
    public const string InTransitDueHours = "Issue.InTransitDueHours";

    /// <summary>Minutes after issue when a unit may still return to Available inventory.</summary>
    public const string ReturnToAvailableMinutes = "Issue.ReturnToAvailableMinutes";
    public const string RequireQuarantineReleaseVerifier = "Inventory.RequireQuarantineReleaseVerifier";
    public const string RequireReceiveVisualInspection = "Inventory.RequireReceiveVisualInspection";
    public const string RequireReceiveVerifier = "Inventory.RequireReceiveVerifier";
    public const string RequireReceiveTemperature = "Inventory.RequireReceiveTemperature";
    public const string RequireDiscardVerifier = "Inventory.RequireDiscardVerifier";
    public const string RequireDirectedConversionVerifier = "Inventory.RequireDirectedConversionVerifier";
    public const string ExpectedArrivalDueHours = "Inventory.ExpectedArrivalDueHours";
    public const string NearExpiryWarningHours = "Inventory.NearExpiryWarningHours";
    public const string BlockSelfVerify = "Result.BlockSelfVerify";

    /// <summary>The user who entered a patient ABO/Rh result may not verify it (establishes current type).</summary>
    public const string BlockAboSelfVerify = "Result.BlockAboSelfVerify";

    /// <summary>Retired. Unit retype is the supplier confirmation and no longer requires a second reviewer.</summary>
    public const string BlockRetypeSelfVerify = "Inventory.BlockRetypeSelfVerify";
    public const string RetentionYears = "Record.RetentionYears";
    public const string SignatureValidityMinutes = "Signature.ValidityMinutes";

    /// <summary>Facility must enable computer XM after AABB 5.16 validation (SoftBank/SafeTrace switch).</summary>
    public const string AllowElectronicCrossmatch = "Compatibility.AllowElectronicCrossmatch";

    /// <summary>Require two concordant ABO/Rh determinations before non-emergency RBC/WB issue.</summary>
    public const string RequireSecondAboForCellularIssue = "Compatibility.RequireSecondAboForCellularIssue";

    /// <summary>Uncrossmatched emergency/MTP RBC and whole blood should be group O.</summary>
    public const string UncrossmatchedCellularMustBeGroupO = "Compatibility.UncrossmatchedCellularMustBeGroupO";

    /// <summary>Uncrossmatched RBC for childbearing-potential recipients should be RhD-negative.</summary>
    public const string UncrossmatchedONegForChildbearing = "Compatibility.UncrossmatchedONegForChildbearing";

    /// <summary>Upper age (inclusive) treated as childbearing potential when sex is not male.</summary>
    public const string ChildbearingAgeYears = "Compatibility.ChildbearingAgeYears";

    /// <summary>When true, heterozygous (single-dose) cells do not rule out dosage-sensitive antibodies.</summary>
    public const string AntibodyIdDosageAware = "AntibodyId.DosageAware";

    /// <summary>Minimum homozygous (double-dose) negative cells required to exclude a dosage-sensitive antibody.</summary>
    public const string AntibodyIdMinHomozygousExclusions = "AntibodyId.MinHomozygousExclusions";

    /// <summary>Minimum antigen-positive negative cells required to exclude when dosage-aware evaluation is off.</summary>
    public const string AntibodyIdMinHeterozygousExclusions = "AntibodyId.MinHeterozygousExclusions";

    /// <summary>When true, supervisor review is required before an identification workup can complete.</summary>
    public const string AntibodyIdRequireSupervisorReview = "AntibodyId.RequireSupervisorReview";

    /// <summary>When true, the interpreting technologist cannot also perform supervisor review.</summary>
    public const string AntibodyIdBlockSelfReview = "AntibodyId.BlockSelfReview";

    /// <summary>When true, product charges fire on transfusion; when false, they fire on issue.</summary>
    public const string ProductChargeOnTransfuse = "Billing.ProductChargeOnTransfuse";

    /// <summary>When true, patient result entry is blocked while reagent QC work is open. Default off.</summary>
    public const string BlockResultsWhenReagentQcOpen = "Result.BlockWhenReagentQcOpen";

    /// <summary>Hours after issue before an open unit is listed on the final-disposition board. Operational only.</summary>
    public const string FinalDispositionDueHours = "Issue.FinalDispositionDueHours";

    /// <summary>When true, a modification requires a supply lot. Default off.</summary>
    public const string RequireModificationSupplyLot = "Modification.RequireSupplyLot";
    public const string RequirePrivilegedMfa = "Security.RequirePrivilegedMfa";
    public const string MfaEnabled = "Security.MfaEnabled";
    public const string RequireAllUsersMfa = "Security.RequireAllUsersMfa";
    public const string ExcursionQuarantineMinutes = "Inventory.ExcursionQuarantineMinutes";
    public const string PbmEvaluateOrders = "Order.PbmEvaluate";
    public const string PbmRequireJustification = "Order.PbmRequireJustification";
    public const string HistoricalImportSecondReviewer = "Patient.HistoricalImportSecondReviewer";
    public const string StatTurnaroundMinutes = "Result.StatTurnaroundMinutes";
    public const string RoutineTurnaroundMinutes = "Result.RoutineTurnaroundMinutes";
    public const string SpecimenRetentionDays = "Specimen.RetentionDays";
    public const string ForecastDays = "Inventory.ForecastDays";
    public const string ParCoverDays = "Inventory.ParCoverDays";
    public const string DueSoonDays = "Quality.DueSoonDays";
    public const string DowntimePacketHours = "Quality.DowntimePacketHours";
    public const string TimeZone = "Facility.TimeZone";
    public const string ConsentWarnWhenMissing = "Consent.WarnWhenMissing";
    public const string PlateletEarlyMinutes = "Platelet.EarlyCountMinutes";
    public const string PlateletEarlyCutoff = "Platelet.EarlyCciCutoff";
    public const string PlateletLaterCutoff = "Platelet.LaterCciCutoff";
    public const string SecondApproval = "Configuration.SecondApproval";
    public const string AccessReviewDays = "Security.AccessReviewDays";
    public const string UnusedAccountDays = "Security.UnusedAccountDays";
    public const string LockMinutes = "Security.LockMinutes";
    public const string RestoreTestDays = "Security.RestoreTestDays";
    public const string ShiftStarts = "Workload.ShiftStarts";
    public const string LabValueCodes = "Interfaces.LabValueCodes";
    public const string SpecimenExpiringHours = "Specimen.ExpiringNoticeHours";
    public const string HoldHours = "Allocation.HoldHours";
    public const string HoldNoticeHours = "Allocation.HoldNoticeHours";
    public const string HoldAutoRelease = "Allocation.HoldAutoRelease";
    public const string PasswordMinLength = "Security.PasswordMinLength";
    public const string AuditCheckHours = "Security.AuditCheckHours";
    public const string InterfaceQueueAlertMinutes = "Interfaces.QueueAlertMinutes";
}
