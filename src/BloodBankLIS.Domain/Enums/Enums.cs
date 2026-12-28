namespace BloodBankLIS.Domain.Enums;

public enum Sex
{
    Unknown = 0,
    Male = 1,
    Female = 2,
    Other = 3
}

public enum AboGroup
{
    Unknown = 0,
    O = 1,
    A = 2,
    B = 3,
    AB = 4,

    /// <summary>
    /// A pool whose source units differ in ABO (mixed-ABO pooling, OCD-094). Never a group in its own right: compatibility
    /// checks each recorded pool component (<c>BloodUnit.PoolComponentsJson</c>), and a bare Mixed is refused.
    /// </summary>
    Mixed = 5
}

/// <summary>The ABO groups a person or a single unit can be typed as, for pickers and typing (everything but Mixed).</summary>
public static class AboGroups
{
    public static IReadOnlyList<AboGroup> All { get; } =
        Enum.GetValues<AboGroup>().Where(a => a != AboGroup.Mixed).ToArray();
}

/// <summary>ABO subgroup used for A2 typing special requirements.</summary>
public enum AboSubgroup
{
    Unknown = 0,
    A1 = 1,
    A2 = 2,
    NotApplicable = 3
}

public enum SpecialRequirementLevel
{
    Unit = 0,
    Issuing = 1,
    Patient = 2
}

public enum SpecialRequirementEnforcementKind
{
    RequireProductAttribute = 0,
    RequireAntigenNegative = 1,
    RequireIssueAcknowledgment = 2,
    RequireComplexCrossmatch = 3,
    RequireAboSubgroup = 4,
    /// <summary>The unit's ABO group must be one of the definition's allowed groups.</summary>
    RequireUnitAbo = 5,
    /// <summary>The unit must be RhD negative.</summary>
    RequireRhNegative = 6,
    /// <summary>The product code carries the attribute, or the unit has a negative test result recorded (CMV, HbS).</summary>
    RequireUnitTestNegative = 7,
    /// <summary>Shown as a banner; never enforced.</summary>
    Informational = 8
}

/// <summary>Which admin table a special requirement belongs to.</summary>
public enum SpecialRequirementCategory
{
    UnitTyping = 0,
    UnitModification = 1,
    Informational = 2,
    IssueProcedure = 3
}

public enum RhType
{
    Unknown = 0,
    Positive = 1,
    Negative = 2
}

/// <summary>
/// Sex column on a product Rh compatibility grid. Unknown and Other share the
/// stricter column so an unsexed patient does not inherit a male-only allowance.
/// </summary>
public enum RhCompatibilitySex
{
    Male = 1,
    Female = 2,
    UnknownOrOther = 3
}

public enum PatientStatus
{
    Active = 0,
    Merged = 1,
    Inactive = 2
}

/// <summary>A recorded patient merge that can still be undone, or one that already was.</summary>
public enum PatientMergeStatus
{
    Active = 0,
    Unmerged = 1
}

/// <summary>How a chart row was treated when two patient records were combined.</summary>
public enum PatientMergeMoveAction
{
    /// <summary>The row was moved from the duplicate onto the survivor.</summary>
    Reassigned = 0,

    /// <summary>The survivor already had the same fact, so the duplicate row was left in place.</summary>
    SkippedDuplicate = 1,

    /// <summary>The row was moved and its current ABO/Rh flag was cleared because the survivor already had a current type.</summary>
    BloodTypeDemoted = 2
}

public enum SpecimenStatus
{
    Collected = 0,
    Received = 1,
    Accepted = 2,
    Rejected = 3,
    Expired = 4,
    Cancelled = 5
}

public enum OrderType
{
    TypeAndScreen = 0,
    Crossmatch = 1,
    AntibodyIdentification = 2,
    AntigenTyping = 3,
    DirectAntiglobulinTest = 4,
    AboRh = 5,
    AntibodyScreen = 6,
    TransfusionReactionWorkup = 7,
    Other = 99
}

public enum OrderCategory
{
    Test = 0,
    Product = 1,
    Mixed = 2
}

/// <summary>Chart page that a coded comment may be inserted on.</summary>
public enum CommentPage
{
    Patient = 0,
    Order = 1,
    Specimen = 2,
    Test = 3
}

public enum OrderPriority
{
    Routine = 0,
    Stat = 1,
    Timed = 2,
    Urgent = 3,
    EmergencyRelease = 4,
    MassiveTransfusionProtocol = 5,
    PreOp = 6,
    OutpatientScheduled = 7
}

public enum OrderStatus
{
    New = 0,
    InProcess = 1,
    Completed = 2,
    Cancelled = 3,
    Collected = 4,
    Received = 5,
    PartiallyComplete = 6,
    Discontinued = 7,
    OnHold = 8
}

public enum FulfillmentStatus
{
    Ordered = 0,
    PartiallyFulfilled = 1,
    Complete = 2,
    Cancelled = 3
}

public enum EncounterType
{
    Inpatient = 0,
    Outpatient = 1,
    Emergency = 2,
    Observation = 3,
    Ambulatory = 4,
    SameDaySurgery = 5,
    RecurringOutpatient = 6,
    Unknown = 99
}

public enum EncounterStatus
{
    Active = 0,
    Discharged = 1,
    Cancelled = 2,
    PreAdmit = 3,
    Historical = 4
}

/// <summary>Event types surfaced in the patient product history read model (not persisted).</summary>
public enum PatientProductHistoryEventType
{
    Assigned = 0,
    Allocated = 1,
    Crossmatched = 2,
    Issued = 3,
    Returned = 4,
    Transfused = 5,
    PartiallyTransfused = 6,
    Wasted = 7,
    Discarded = 8,
    Cancelled = 9,

    /// <summary>Started at the bedside and not yet completed (no stop time, issue still Issued).</summary>
    TransfusionStarted = 10
}

public enum OrderSource
{
    Manual = 0,
    Hl7 = 1
}

public enum ResultStatus
{
    Pending = 0,
    Entered = 1,
    Verified = 2,
    Corrected = 3,
    /// <summary>Entered value awaiting a distinct verification step (typical for instrument/interface).</summary>
    PendingVerification = 4,
    /// <summary>Retracted; the row is retained. A new version may replace it.</summary>
    Invalidated = 5
}

/// <summary>
/// Provenance of a test result value. Manual and calculated values start Entered;
/// instrument and interface values start PendingVerification.
/// </summary>
public enum ResultSource
{
    Manual = 0,
    Instrument = 1,
    Interface = 2,
    Calculated = 3
}

public enum BloodTypeSource
{
    TestResult = 0,
    Hl7 = 1,
    ManualEntry = 2,
    HistoricalImport = 3
}

/// <summary>Where a hand-recorded ABO/Rh came from (OCD-048).</summary>
public enum ManualTypeDocumentation
{
    NotDocumented = 0,
    PreviousBloodBankSystem = 1,
    OutsideSource = 2
}

public enum AntibodyStatus
{
    Identified = 0,
    Suspected = 1,
    HistoricalOnly = 2
}

/// <summary>
/// Lifecycle states for a blood unit. Allowed transitions are enforced by the
/// transition guard (see <c>InventoryStatusTransition</c> and docs/safety-rules.md).
/// Existing integer values (0–7) are preserved for database compatibility; new
/// primary and exception states are appended.
/// INSTITUTIONAL_POLICY_REVIEW: confirm facility-specific exception-state usage.
/// </summary>
public enum UnitStatus
{
    Quarantine = 0,
    Available = 1,
    /// <summary>Legacy synonym retained for open allocations; prefer Assigned/Crossmatched.</summary>
    Allocated = 2,
    Issued = 3,
    Transfused = 4,
    Returned = 5,
    Discarded = 6,
    Expired = 7,
    Expected = 8,
    Received = 9,
    Selected = 10,
    Assigned = 11,
    Crossmatched = 12,
    TransfusionStarted = 13,
    ReturnPending = 14,
    Transferred = 15,
    Recalled = 16,
    Missing = 17,
    Damaged = 18,
    CancelledAssignment = 19,
    TransfusionStopped = 20,
    /// <summary>
    /// Terminal state: the unit was consumed as the source of a product modification
    /// (divide/pool/irradiate/thaw/volume-reduce/leukoreduce) and replaced by one or
    /// more result units. See <c>UnitModification</c> / docs/safety-rules.md.
    /// </summary>
    Modified = 21,
    /// <summary>
    /// Operational hold (paperwork, pending review, reserved investigation). Distinct
    /// from <see cref="Quarantine"/>, which is a quality/safety disposition.
    /// Not issuable until released back to Available or escalated to Quarantine.
    /// </summary>
    OnHold = 22,
    /// <summary>
    /// Terminal consignee/supplier disposition (SoftBank/SafeTrace return-to-vendor).
    /// Distinct from <see cref="Returned"/> (ward return to inventory) and from
    /// <see cref="CancelledAssignment"/> (packing list cancelled; unit never arrived).
    /// Not issuable.
    /// </summary>
    ReturnedToSupplier = 23,
    /// <summary>
    /// Terminal: shipped to another facility (stock balancing, a patient transferred with blood). The receiving facility
    /// is kept on the unit so a recall or lookback notifies it. Not issuable here.
    /// </summary>
    ShippedOut = 24
}

/// <summary>
/// SoftBank/SafeTrace coded appearance at receipt. Only <see cref="Acceptable"/>
/// may enter inventory when visual inspection is required.
/// </summary>
public enum UnitAppearance
{
    Acceptable = 0,
    Clots = 1,
    Hemolysis = 2,
    Discoloration = 3,
    Lipemia = 4,
    Leaking = 5,
    LabelIllegible = 6,
    OtherDefect = 7
}

/// <summary>
/// SoftBank/SafeTrace coded quality-quarantine disposition. Distinct from
/// operational <see cref="UnitStatus.OnHold"/>.
/// </summary>
public enum UnitQuarantineReason
{
    Unspecified = 0,
    PendingRelease = 1,
    VisualDefect = 2,
    RetypeDiscrepancy = 3,
    LookbackRecall = 4,
    ReactionRemainder = 5,
    LocatedAfterMissing = 6,
    InspectedAfterDamage = 7,
    FailedReturnInspection = 8,
    SupervisorReview = 9,
    Other = 10,

    /// <summary>Placed by the system when a storage excursion lasted past the facility limit (OCD-036).</summary>
    StorageTemperatureExcursion = 11,

    /// <summary>Returned with disposal requested; it is discarded from quarantine with a coded reason.</summary>
    ReturnedForDisposal = 12,

    /// <summary>Placed by the system when a transport container's packing temperature was outside its validated range.</summary>
    TransportTemperatureExcursion = 13
}

/// <summary>
/// SoftBank/SafeTrace donation restriction. Autologous and directed units are
/// reserved to one patient and cannot be issued to anyone else.
/// </summary>
public enum DonationRestriction
{
    Allogeneic = 0,
    Autologous = 1,
    Directed = 2
}

/// <summary>How a blood-component identity was entered into the LIS.</summary>
public enum ComponentEntrySource
{
    Scanner = 0,
    Manual = 1,
    Interface = 2,
    Migration = 3
}

/// <summary>Detected entry mode for a single input string (auto-detected, not user-toggle alone).</summary>
public enum IsbtInputMode
{
    HumanReadable = 0,
    ScannedIsbt = 1
}

/// <summary>ISBT 128 data-structure family recognized by the classifier.</summary>
public enum IsbtDataStructureKind
{
    Unknown = 0,
    DonationIdentificationNumber = 1,
    AboRhd = 2,
    ProductCode = 3,
    ExpirationDate = 4,
    ExpirationDateTime = 5,
    CollectionDate = 6,
    CollectionDateTime = 7,
    ExtendedDivision = 8
}

/// <summary>Patient–component assignment pathway (not a generic “linked” flag).</summary>
public enum AssignmentType
{
    Reservation = 0,
    ElectronicCrossmatch = 1,
    SerologicCrossmatch = 2,
    EmergencyRelease = 3,
    NoCrossmatchRequired = 4
}

/// <summary>Outcome of the table-driven compatibility rules engine.</summary>
public enum CompatibilityOutcome
{
    Compatible = 0,
    Incompatible = 1,
    RequiresOverride = 2
}

/// <summary>Crossmatch / issue pathway selected by compatibility evaluation.</summary>
public enum CompatibilityPathway
{
    NoCrossmatch = 0,
    ElectronicCrossmatch = 1,
    SerologicImmediateSpin = 2,
    SerologicAhg = 3,
    EmergencyRelease = 4
}

/// <summary>Distinct from Compatible — emergency-release units are not marked compatible.</summary>
public enum CrossmatchClinicalStatus
{
    Compatible = 0,
    Incompatible = 1,
    NotPerformed = 2,
    NotCrossmatchedEmergency = 3,
    Expired = 4
}

public enum CrossmatchMethod
{
    Serologic = 0,
    Electronic = 1,
    ImmediateSpin = 2,
    Ahg = 3
}

public enum CrossmatchResult
{
    NotPerformed = 0,
    Compatible = 1,
    Incompatible = 2
}

public enum AllocationStatus
{
    Reserved = 0,
    Released = 1,
    Consumed = 2,
    Expired = 3
}

public enum IssueType
{
    Standard = 0,
    EmergencyRelease = 1,
    MassiveTransfusion = 2,

    /// <summary>Computer (electronic) crossmatch issue without a serologic XM (AABB 5.16).</summary>
    ElectronicIssue = 3,

    /// <summary>Issue from a satellite / remote storage site (SafeTrace remote issue).</summary>
    RemoteIssue = 4
}

public enum TransportContainerType
{
    Cooler = 0,
    InsulatedBag = 1,
    Box = 2,
    Other = 9
}

public enum MtpActivationStatus
{
    Active = 0,
    Closed = 1
}

public enum IssueStatus
{
    Issued = 0,
    Returned = 1,
    Transfused = 2
}

public enum TransfusionDisposition
{
    Completed = 0,
    Stopped = 1,
    Wasted = 2,
    Returned = 3
}

/// <summary>A D antigen variant recorded for the patient (OCD-069): treated as Rh negative for RhIG.</summary>
public enum RhDVariant
{
    None = 0,
    WeakD = 1,
    PartialD = 2
}

/// <summary>OCD-073: how an antibody reported by another facility is documented here.</summary>
public enum OutsideReportKind
{
    /// <summary>A copy of the report (antibody card, transfer letter) is kept.</summary>
    Copy = 1,

    /// <summary>The report was given by phone; who called is recorded, and who took it is the user recording it.</summary>
    Phone = 2
}

public enum OverrideAction
{
    WarningOverride = 0,
    EmergencyRelease = 1,
    MassiveTransfusion = 2
}

/// <summary>Second-person review of an override after the fact.</summary>
public enum OverrideReviewOutcome
{
    Acceptable = 1,
    FollowUpRequired = 2
}

/// <summary>
/// How to resolve an ABO/Rh delta between a verified result and historical type.
/// </summary>
public enum AboRhHistoryResolution
{
    /// <summary>Keep the patient's current historical ABO/Rh; do not flip IsCurrent.</summary>
    Retain = 1,

    /// <summary>Replace historical ABO/Rh with the verified result (append + flip IsCurrent).</summary>
    Replace = 2
}

public enum BillingTriggerType
{
    TestVerified = 0,
    UnitIssued = 1,
    Procedure = 2,
    UnitTransfused = 3,
    ActionCompleted = 4
}

/// <summary>Which catalog produced a captured billing event.</summary>
public enum BillingChargeSourceKind
{
    ChargeRule = 0,
    TestService = 1,
    Product = 2,
    Action = 3
}

public enum BillingEventStatus
{
    Pending = 0,
    Reviewed = 1,
    Exported = 2,
    Cancelled = 3
}

public enum PrintJobType
{
    SpecimenLabel = 0,
    CompatibilityTag = 1,
    ProductLabel = 2,
    Armband = 3
}

/// <summary>One active label design. Specimen and P-tag each have a single row.</summary>
public enum LabelLayoutKind
{
    Specimen = 0,
    Ptag = 1
}

/// <summary>What a specimen label design is printed for: the collected tube, or a tube split from it.</summary>
public enum SpecimenLabelPurpose
{
    Tube = 0,
    Aliquot = 1
}

public enum PrintJobStatus
{
    Queued = 0,
    Printed = 1,
    Failed = 2
}

public enum LabelFormat
{
    Zpl = 0,
    Preview = 1,
    Pdf = 2
}

public enum PrintDeliveryStatus
{
    NotSent = 0,
    Sent = 1,
    Failed = 2
}

/// <summary>How a saved Zebra printer is reached. USB and Windows driver both use a Windows queue.</summary>
public enum ZebraConnectionType
{
    NetworkTcp = 0,
    WindowsDriver = 1,
    Usb = 2,
    Serial = 3,
    Bluetooth = 4
}

public enum ZebraParity
{
    None = 0,
    Odd = 1,
    Even = 2,
    Mark = 3,
    Space = 4
}

public enum ZebraStopBits
{
    One = 0,
    OnePointFive = 1,
    Two = 2
}

public enum Hl7Direction
{
    Inbound = 0,
    Outbound = 1
}

public enum Hl7MessageStatus
{
    Received = 0,
    Processed = 1,
    Errored = 2,
    Acked = 3,
    Nacked = 4,
    Replayed = 5,

    /// <summary>Outbound message claimed by a sender and being transmitted now.</summary>
    Sending = 6
}

public enum InterfaceTransport
{
    Mllp = 0,
    File = 1
}

/// <summary>Clinical purpose of an HL7 interface endpoint.</summary>
public enum InterfaceType
{
    Adt = 0,
    Billing = 1,
    Orders = 2,
    Results = 3,
    Bpam = 4
}

/// <summary>Whether field mappings were applied from a vendor preset or edited by hand.</summary>
public enum InterfaceMappingMode
{
    Vendor = 0,
    Custom = 1
}

/// <summary>Whether a value-translation row applies to inbound, outbound, or both directions.</summary>
public enum InterfaceTranslationDirection
{
    Inbound = 0,
    Outbound = 1,
    Both = 2
}

public enum ComponentClass
{
    RedBloodCells = 0,
    Plasma = 1,
    Platelets = 2,
    Cryoprecipitate = 3,
    WholeBlood = 4,
    Granulocytes = 5,
    Other = 99
}

public enum LocationType
{
    Refrigerator = 0,
    Freezer = 1,
    Issue = 2,
    Transit = 3,
    External = 4,
    PlateletIncubator = 5,
    SatelliteRefrigerator = 6,
    Cooler = 7
}

/// <summary>
/// Types of audited actions. Every clinical create/update/verify/issue/return/
/// discard/override/reprint produces an <c>AuditEvent</c> (see docs/architecture.md 4.1).
/// </summary>
public enum AuditEventType
{
    Create = 0,
    Update = 1,
    Delete = 2,
    Verify = 3,
    Correct = 4,
    Issue = 5,
    Return = 6,
    Discard = 7,
    Override = 8,
    Reprint = 9,
    Activate = 10,
    Deactivate = 11,
    Clone = 12,
    Import = 13,
    Export = 14,
    Configure = 15,
    Modify = 16,
    Login = 17,
    Logout = 18,
    Lockout = 19,
    SignatureFailed = 20,
    Lookback = 21,
    ReactionInvestigation = 22,
    Deviation = 23,
    Merge = 24,
    PatientAccess = 25,
    Specimen = 26,
    OrderChange = 27,
    TestChange = 28,
    Result = 29,
    Antibody = 30,
    ProductStatus = 31,
    Assignment = 32,
    Crossmatch = 33,
    Transfusion = 34,
    EmergencyRelease = 35,
    Interface = 36,
    UserRole = 37,
    Invalidate = 38,
    Billing = 39,
    Print = 40,

    /// <summary>A saved or ad-hoc operational report was run. File export uses <see cref="Export"/>.</summary>
    ReportRun = 41,

    /// <summary>End-of-shift handoff packet created or acknowledged.</summary>
    ShiftHandoff = 42,

    /// <summary>Patient DAT/elution workup created, updated, completed, or voided.</summary>
    DatElution = 43,

    /// <summary>A patient merge was undone and history was restored to the duplicate record.</summary>
    Unmerge = 44,

    /// <summary>A massive transfusion protocol was activated or closed for a patient.</summary>
    MassiveTransfusionProtocol = 45
}

/// <summary>
/// A blood-product modification: transforms one or more source units into one or
/// more result units under an admin-configured <c>ModificationRule</c>.
/// Divide is 1 source -&gt; N results; Pool is N sources -&gt; 1 result; the rest are
/// 1 source -&gt; 1 result. See docs/erd.md and docs/workflows.md.
/// </summary>
public enum ModificationType
{
    Divide = 0,
    Pool = 1,
    Irradiate = 2,
    Thaw = 3,
    VolumeReduction = 4,
    Leukoreduction = 5,

    /// <summary>Saline washing to remove plasma proteins, for example for IgA deficient recipients.</summary>
    Wash = 6,

    /// <summary>Removes part of the volume into a new unit and leaves the parent available.</summary>
    Aliquot = 7,

    /// <summary>Glycerolizes and freezes red cells for long-term storage (loop 2 tick 3).</summary>
    Freeze = 8,

    /// <summary>Thaws and removes glycerol from frozen red cells (loop 2 tick 3).</summary>
    Deglycerolize = 9,

    /// <summary>Removes plasma from a unit, such as plasma-reduced platelets (loop 2 tick 3).</summary>
    PlasmaReduction = 10,

    /// <summary>Restores red cell 2,3-DPG and ATP with a rejuvenation solution (loop 2 tick 3).</summary>
    Rejuvenate = 11,

    /// <summary>
    /// Treats a unit with a pathogen reduction system, such as amotosalen and UVA light for platelets or plasma
    /// (end-user testing loop 3 tick 111). One unit in, one unit out, like irradiation.
    /// </summary>
    PathogenReduction = 12
}

/// <summary>Catalog category for a clinical <c>ActionDefinition</c>.</summary>
public enum ActionCategory
{
    Modification = 0,

    /// <summary>Antigen typing performed on a unit assigned to a patient.</summary>
    UnitAntigenTyping = 1
}

/// <summary>Lifecycle of an <c>OrderAction</c> attached to a product order.</summary>
public enum OrderActionStatus
{
    Pending = 0,
    Completed = 1,
    Cancelled = 2
}

/// <summary>Whether an allocation's in-place auto-thaw is waiting or already applied.</summary>
public enum AutoThawRequestStatus
{
    Pending = 0,
    Completed = 1
}

/// <summary>Whether a unit participated in a <c>UnitModification</c> as an input or an output.</summary>
public enum ModificationUnitRole
{
    Source = 0,
    Result = 1
}

/// <summary>
/// Anchor for an <c>ExpirationModificationCode</c> offset: either the modification
/// date/time or the unit's collection date/time.
/// </summary>
public enum ExpirationRelativeTo
{
    ModificationDateTime = 0,
    CollectionDateTime = 1
}

/// <summary>
/// Whether a specimen-type expiration lands at the same clock time as collection
/// or at 23:59 UTC on the final calendar day. Hours always use exact time.
/// </summary>
public enum SpecimenExpirationMode
{
    ExactTime = 0,
    EndOfDay = 1
}

/// <summary>
/// Action recorded against a versioned configuration record in
/// <c>ConfigurationChangeHistory</c>. Mirrors the admin lifecycle.
/// </summary>
public enum ConfigChangeAction
{
    Create = 0,
    Update = 1,
    Activate = 2,
    Deactivate = 3,
    Clone = 4,
    Import = 5,
    Export = 6,
    Approve = 7
}

/// <summary>Broad category of a blood bank test definition (see docs/architecture.md).</summary>
public enum TestCategory
{
    AboRh = 0,
    AntibodyScreen = 1,
    AntibodyIdentification = 2,
    DirectAntiglobulinTest = 3,
    Elution = 4,
    Crossmatch = 5,
    AntigenTyping = 6,
    ProductModification = 7,
    TransfusionReactionInvestigation = 8,
    AboRhRetype = 9,
    AntibodyTiter = 10,
    Other = 99
}

/// <summary>How a test definition's result value is captured/validated.</summary>
public enum ResultValueType
{
    Coded = 0,
    Numeric = 1,
    FreeText = 2,
    AboRh = 3,
    Subtest = 4,
    BloodAttribute = 5,
    Crossmatch = 6,
    ComplexCrossmatch = 7,
    // A doubling dilution series with an endpoint (and optional score).
    Titer = 8
}

/// <summary>
/// Presentation status for an active patient product allocation (does not replace
/// <see cref="AllocationStatus"/>).
/// </summary>
public enum ProductAllocationDisplayStatus
{
    Reserved = 0,
    Exception = 1,
    ReadyForIssue = 2,

    /// <summary>The unit was crossmatched compatible, but no compatible crossmatch is still in date.</summary>
    CrossmatchExpired = 3
}

/// <summary>Antigen typing result on a patient or unit.</summary>
public enum AntigenResult
{
    Positive = 0,
    Negative = 1,
    NotTested = 2
}

/// <summary>Whether a blood attribute record represents an antigen or antibody.</summary>
public enum BloodAttributeKind
{
    Antigen = 0,
    Antibody = 1
}

/// <summary>How an antigen or antibody typing was recorded on a unit.</summary>
public enum UnitAttributeTypingSource
{
    Supplier = 0,
    InHouse = 1,
    TestResult = 2
}

/// <summary>How a panel subtest result is captured at result entry.</summary>
public enum SubtestResultType
{
    GradedReaction = 0,
    FreeText = 1,
    PickList = 2
}

/// <summary>Positive/negative classification for graded-reaction choices used in interpretation logic.</summary>
public enum ReactionPolarity
{
    Negative = 0,
    Positive = 1,
    Neutral = 2
}

/// <summary>
/// How an interpretation logic row compares entered cell/phase reactions.
/// </summary>
public enum InterpretationMatchMode
{
    AllMatch = 0,
    AnyPositive = 1
}

/// <summary>
/// Which workflow stage a configurable <c>RuleDefinition</c> is evaluated at.
/// Order rules run when an order is created or updated; test rules run when a
/// result is verified. See docs/safety-rules.md.
/// </summary>
public enum RuleLevel
{
    Order = 0,
    Test = 1
}

/// <summary>Action a matched <c>RuleDefinition</c> performs.</summary>
public enum RuleActionKind
{
    /// <summary>Add a test line to the order if it is not already present.</summary>
    AddTest = 0,

    /// <summary>Deactivate a pending test line on the order.</summary>
    CancelTest = 1,

    /// <summary>Surface an overridable warning to the operator.</summary>
    Warn = 2,

    /// <summary>Hard-stop the order (order-level rules only).</summary>
    Block = 3
}

/// <summary>Workflow area a configurable exception rule applies to (used in later phases).</summary>
public enum WorkflowArea
{
    ResultEntry = 0,
    ResultVerification = 1,
    SpecimenAcceptance = 2,
    UnitSelection = 3,
    Crossmatch = 4,
    Allocation = 5,
    Issue = 6,
    Return = 7,
    Discard = 8,
    EmergencyRelease = 9,
    LabelPrinting = 10,
    PtagReprint = 11,
    Hl7Processing = 12,
    Billing = 13
}

/// <summary>Patient-level special transfusion requirement (AABB special needs / irradiated, CMV-neg, etc.).</summary>
public enum SpecialTransfusionRequirementType
{
    Irradiated = 0,
    CmvNegative = 1,
    Leukoreduced = 2,
    Washed = 3,
    AntigenNegative = 4,
    Other = 99
}

/// <summary>Independent identifier used to confirm patient or specimen identity.</summary>
public enum IdentityTokenType
{
    MedicalRecordNumber = 0,
    DateOfBirth = 1,
    FullName = 2,
    AccountNumber = 3,
    PriorMedicalRecordNumber = 4,
    /// <summary>Former legal or chart name retained after a demographics name change.</summary>
    PriorFullName = 5,
    Other = 99
}

/// <summary>Which reaction list an admin catalog entry belongs to (OCD-057).</summary>
public enum ReactionCatalogKind
{
    ReactionType = 0,
    Treatment = 1
}

public enum ReactionInvestigationStatus
{
    Open = 0,
    UnderReview = 1,
    Closed = 2
}

/// <summary>
/// How likely the transfusion caused the reaction (end-user testing pass 86), in the categories of the CDC NHSN
/// Hemovigilance Module protocol. Assigned by the investigator; the software does not decide it.
/// </summary>
public enum ReactionImputability
{
    NotDetermined = 0,
    Definite = 1,
    Probable = 2,
    Possible = 3,
    Doubtful = 4,
    RuledOut = 5
}

public enum ReactionSeverity
{
    Unknown = 0,
    Mild = 1,
    Moderate = 2,
    Severe = 3,
    Fatal = 4
}

public enum FatalityNotificationStatus
{
    NotApplicable = 0,
    Pending = 1,
    CberNotified = 2,
    WrittenReportSubmitted = 3
}

/// <summary>Post-transfusion DAT recorded on the AABB reaction workup checklist.</summary>
public enum DatWorkupResult
{
    NotRecorded = 0,
    Negative = 1,
    Positive = 2,
    NotPerformed = 3
}

/// <summary>
/// Standalone patient DAT/elution study. Does not identify antibodies.
/// </summary>
public enum DatElutionWorkupStatus
{
    Open = 0,
    Completed = 1,
    Voided = 2
}

/// <summary>What an eluate finding is (OCD-042). Only <see cref="Alloantibody"/> posts to antibody history.</summary>
public enum EluateFindingKind
{
    Alloantibody = 0,
    Autoantibody = 1,
    Panreactive = 2,
    Nonspecific = 3
}

public enum LookbackNotificationStatus
{
    Pending = 0,
    Attempted = 1,
    Completed = 2,
    NotApplicable = 3
}

/// <summary>
/// Whether a deviation is reportable to the FDA as a biological product deviation report (21 CFR 606.171), as the
/// quality reviewer determined it (end-user testing pass 73). Not determined until someone records it.
/// </summary>
/// <summary>
/// How an HL7 interface reads a time with no UTC offset and writes its times (OCD-088, decided 2026-11-14, option C).
/// A time that carries an offset is always read with it.
/// </summary>
public enum Hl7TimestampConvention
{
    /// <summary>Times without an offset are UTC; times are sent in UTC.</summary>
    Utc = 0,
    /// <summary>Times without an offset are the facility's local time; times are sent in local time with the offset.</summary>
    FacilityLocal = 1
}

public enum DeviationFdaReportability
{
    NotDetermined = 0,
    NotReportable = 1,
    Reportable = 2
}

public enum DeviationStatus
{
    Open = 0,
    UnderReview = 1,
    CorrectiveAction = 2,
    Closed = 3
}

public enum DeviationSeverity
{
    Minor = 0,
    Major = 1,
    Critical = 2
}

public enum ElectronicSignatureAuthenticationMethod
{
    Password = 0,
    Pin = 1,
    FederatedStepUp = 2,
    DevMode = 3
}

/// <summary>Role of a reagent red cell on an antibody-identification panel.</summary>
public enum PanelCellRole
{
    Panel = 0,
    Selected = 1,
    Autocontrol = 2
}

/// <summary>Known antigen expression on a panel cell (antigram typing).</summary>
public enum AntigenExpression
{
    NotTested = 0,
    Absent = 1,
    Present = 2,
    Heterozygous = 3,
    Homozygous = 4,
    Weak = 5
}

/// <summary>Graded serologic reaction recorded on a panel cell at a phase.</summary>
public enum ReactionGrade
{
    NotTested = 0,
    Negative = 1,
    Weak = 2,
    OnePlus = 3,
    TwoPlus = 4,
    ThreePlus = 5,
    FourPlus = 6,
    Microscopic = 7,
    Hemolysis = 8,
    MixedField = 9,
    Invalid = 10
}

/// <summary>Lifecycle of an antibody-identification workup.</summary>
public enum AntibodyWorkupStatus
{
    InProgress = 0,
    PendingInterpretation = 1,
    PendingSupervisorReview = 2,
    Completed = 3,
    Voided = 4
}

/// <summary>
/// Advisory next bench step for an open antibody-identification workup.
/// Does not identify antibodies.
/// </summary>
public enum AntibodyIdWorklistNextAction
{
    RecordReactions = 0,
    Interpret = 1,
    Review = 2,
    None = 3
}

/// <summary>
/// How a specificity is classified on a workup. Assist may emit Excluded,
/// Possible, CannotExclude, Inconclusive, or Historical — never Identified.
/// </summary>
public enum AntibodyIdClassification
{
    Excluded = 0,
    Possible = 1,
    Identified = 2,
    Historical = 3,
    Inconclusive = 4,
    CannotExclude = 5
}

/// <summary>Who asserted an antibody-identification finding.</summary>
public enum AntibodyIdSource
{
    Assist = 0,
    Technologist = 1,
    Supervisor = 2,
    History = 3
}

/// <summary>DAT context captured on an antibody-identification workup.</summary>
public enum AntibodyIdDatResult
{
    NotPerformed = 0,
    Negative = 1,
    PositiveIgG = 2,
    PositiveC3 = 3,
    PositiveBoth = 4,
    Pending = 5
}

/// <summary>Whether an instrument test mapping is an assay battery or an analyte/subtest.</summary>
public enum InstrumentMappingKind
{
    Assay = 0,
    Analyte = 1
}

/// <summary>How an interface decides that an R record is assay-level interpretation vs an analyte result.</summary>
public enum InstrumentInterpretationMatch
{
    AnalyteEqualsAssay = 0,
    AnalyteInList = 1,
    Never = 2
}

/// <summary>Processing state of a persisted ASTM instrument message.</summary>
public enum InstrumentMessageStatus
{
    Received = 0,
    Processed = 1,
    Failed = 2,
    Replayed = 3,
    /// <summary>
    /// Results for the instrument's own QC samples (end-user testing pass 84): recognised by the instrument's QC sample ID
    /// prefixes, not posted to any patient and not a failure.
    /// </summary>
    QualityControl = 4
}

/// <summary>High-level ASTM message kind derived from record types.</summary>
public enum InstrumentMessageKind
{
    Result = 0,
    Query = 1,
    Order = 2,
    Unknown = 3
}

/// <summary>Lifecycle of a supplier delivery that units are received against.</summary>
public enum DeliveryStatus
{
    Open = 0,
    Completed = 1
}

/// <summary>What exposure an RhIG evaluation follows.</summary>
public enum RhigContext
{
    Antepartum = 0,
    Postpartum = 1,
    OtherExposure = 2
}

/// <summary>Fetal bleed (fetomaternal hemorrhage) screen result on an RhIG evaluation.</summary>
public enum FetalBleedScreen
{
    NotDone = 0,
    Negative = 1,
    Positive = 2
}

/// <summary>The reviewer's RhIG decision (OCD-069: the criteria are the facility's).</summary>
public enum RhigDecision
{
    Undetermined = 0,
    Candidate = 1,
    NotCandidate = 2
}
