using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Application.PatientWorkspace;

public sealed record CreateEncounterRequest(
    string VisitNumber,
    EncounterType EncounterType,
    EncounterStatus Status,
    DateTime? AdmitUtc,
    DateTime? DischargeUtc,
    string? AccountNumber,
    long? AttendingProviderId,
    string? AdmissionLocation,
    string? CurrentLocation,
    string? DischargeDisposition,
    string? FinancialClass,
    string? SourceSystem,
    string? ExternalVisitId);

public sealed record UpdateEncounterRequest(
    EncounterType EncounterType,
    EncounterStatus Status,
    DateTime? AdmitUtc,
    DateTime? DischargeUtc,
    string? AccountNumber,
    long? AttendingProviderId,
    string? AdmissionLocation,
    string? CurrentLocation,
    string? DischargeDisposition,
    string? FinancialClass);

public sealed record EncounterDto(
    long Id,
    long PatientId,
    string VisitNumber,
    string? AccountNumber,
    EncounterType EncounterType,
    EncounterStatus Status,
    DateTime? AdmitUtc,
    DateTime? DischargeUtc,
    long? AttendingProviderId,
    string? AttendingProvider,
    string? AdmissionLocation,
    string? CurrentLocation,
    string? DischargeDisposition,
    string? FinancialClass,
    string? SourceSystem,
    string? ExternalVisitId,
    DateTime CreatedUtc,
    string CreatedBy)
{
    public static EncounterDto From(Encounter e) => new(
        e.Id, e.PatientId, e.VisitNumber, e.AccountNumber, e.EncounterType, e.Status,
        e.AdmitUtc, e.DischargeUtc, e.AttendingProviderId, e.AttendingProvider, e.AdmissionLocation, e.CurrentLocation,
        e.DischargeDisposition, e.FinancialClass, e.SourceSystem, e.ExternalVisitId,
        e.CreatedUtc, e.CreatedBy);
}

public sealed record OrderLineInputDto(
    OrderCategory LineCategory,
    string? TestCode,
    long? ProductTypeId,
    // Set when the line comes from expanding a test grouper.
    string? GrouperCode = null,
    // Pass 118: for a product line, the volume wanted in mL (an aliquot); null for a whole unit.
    int? RequestedVolumeMl = null);

public sealed record OrderLineDto(
    long Id,
    int LineNumber,
    OrderCategory LineCategory,
    string LineName,
    string? TestCode,
    OrderType OrderType,
    long? ProductTypeId,
    FulfillmentStatus? FulfillmentStatus,
    ResultStatus? ResultStatus,
    string? Comment = null,
    string? GrouperCode = null)
{
    /// <summary>The volume asked for on a product line, in mL; null for a whole unit (pass 118).</summary>
    public int? RequestedVolumeMl { get; init; }

    public static OrderLineDto From(OrderLine line) => new(
        line.Id, line.LineNumber, line.LineCategory, line.LineName, line.TestCode, line.OrderType,
        line.ProductTypeId, line.FulfillmentStatus, line.ResultStatus, line.Comment, line.GrouperCode)
    {
        RequestedVolumeMl = line.RequestedVolumeMl
    };
}

public sealed record CreateOrderRequest(
    long EncounterId,
    long OrderingLocationId,
    string OrderNumber,
    IReadOnlyList<OrderLineInputDto> Lines,
    OrderPriority Priority,
    DateTime OrderedUtc,
    long? OrderingProviderId,
    OrderSource Source,
    string? SourceSystem,
    string? OrderedByUser,
    long? SpecimenId = null,
    string? Comment = null,
    IReadOnlyList<long>? ActionDefinitionIds = null,
    IReadOnlyList<ProductIndicationInputDto>? Indications = null,
    // When it is needed (surgery start, scheduled transfusion); optional.
    DateTime? NeededByUtc = null);

/// <summary>Comment: loop 3 tick 192, required when the reason says so and appended to the stored reason text.</summary>
public sealed record CancelOrderRequest(string ReasonCode, string? Comment = null);

/// <summary>A new needed-by time for an open order (surgery moved); null clears it.</summary>
public sealed record SetOrderNeededByRequest(DateTime? NeededByUtc);

public sealed record LinkOrderSpecimenRequest(long SpecimenId);

public sealed record UpdateOrderRequest(
    long EncounterId,
    long OrderingLocationId,
    IReadOnlyList<OrderLineInputDto> Lines,
    OrderPriority Priority,
    long? OrderingProviderId,
    string? OverrideReason = null,
    string? AuthorizedBy = null,
    string? Comment = null,
    IReadOnlyList<long>? ActionDefinitionIds = null);

public sealed record AddOrderActionRequest(long ActionDefinitionId, long? OrderLineId = null);

public sealed record UnitAntigenTypingSessionDto(
    long AllocationId,
    long BloodUnitId,
    string UnitNumber,
    long PatientId,
    long ProductOrderId,
    long TestOrderId,
    long OrderLineId,
    long SpecimenId,
    long OrderActionId,
    string TestCode,
    OrderActionStatus ActionStatus);

public sealed record OrderActionDto(
    long Id,
    long OrderId,
    long? OrderLineId,
    long ActionDefinitionId,
    string ActionCode,
    string ActionName,
    ActionCategory Category,
    ModificationType? ModificationType,
    OrderActionStatus Status,
    long? SourceBloodUnitId,
    long? ResultBloodUnitId,
    long? UnitModificationId,
    DateTime? CompletedUtc,
    string? CompletedBy)
{
    public static OrderActionDto From(OrderAction action, ActionDefinition? definition) => new(
        action.Id,
        action.OrderId,
        action.OrderLineId,
        action.ActionDefinitionId,
        definition?.Code ?? string.Empty,
        definition?.Name ?? string.Empty,
        definition?.Category ?? ActionCategory.Modification,
        definition?.ModificationType,
        action.Status,
        action.SourceBloodUnitId,
        action.ResultBloodUnitId,
        action.UnitModificationId,
        action.CompletedUtc,
        action.CompletedBy);
}

public sealed record UpdateOrderLineCommentRequest(string? Comment);

public sealed record PatientOrderDto(
    long Id,
    long PatientId,
    long EncounterId,
    string VisitNumber,
    string OrderNumber,
    OrderCategory OrderCategory,
    string OrderName,
    OrderPriority Priority,
    OrderStatus Status,
    long OrderingLocationId,
    string OrderingLocationName,
    long? OrderingProviderId,
    string? OrderingProvider,
    long? SpecimenId,
    string? AccessionNumber,
    ResultStatus? ResultStatus,
    FulfillmentStatus? FulfillmentStatus,
    OrderSource Source,
    DateTime OrderedUtc,
    string? CancellationReason,
    IReadOnlyList<OrderLineDto> Lines,
    string? Comment = null,
    long? CurrentResultId = null,
    string? CurrentResultValue = null,
    ResultSource? CurrentResultSource = null,
    string? CurrentResultEnteredBy = null,
    string? CurrentResultTestCode = null,
    IReadOnlyList<OrderActionDto>? Actions = null,
    string? CancellationReasonCode = null,
    DateTime? NeededByUtc = null,
    // For an open order: its needed-by time has passed, or is within the facility's warning window (OCD-075) with the
    // minutes left, worded as on the worklists.
    bool NeededByPassed = false,
    bool NeededBySoon = false,
    int? NeededInMinutes = null)
{
    public bool IsUrgentPriority =>
        Priority is OrderPriority.Stat or OrderPriority.Urgent or OrderPriority.EmergencyRelease
            or OrderPriority.MassiveTransfusionProtocol;

    public bool IsActive =>
        Status is not (OrderStatus.Completed or OrderStatus.Cancelled or OrderStatus.Discontinued);

    public bool HasPostedInterfaceOrInstrumentValue =>
        ResultStatus is BloodBankLIS.Domain.Enums.ResultStatus.PendingVerification
        && CurrentResultId is not null
        && CurrentResultSource is ResultSource.Interface or ResultSource.Instrument;

    public string BenchActionLabel => HasPostedInterfaceOrInstrumentValue ? "Verify" : "Edit";
}

public sealed record PatientProductHistoryRowDto(
    long EventId,
    string EventSourceType,
    PatientProductHistoryEventType EventType,
    DateTime EventUtc,
    string? UnitNumber,
    string? ProductTypeName,
    string? UnitBloodType,
    string? PatientBloodType,
    string? VisitNumber,
    string? OrderNumber,
    string? AccessionNumber,
    string? CompatibilityStatus,
    string? PerformedBy,
    string? IssuedToLocation,
    string? ReturnedBy,
    DateTime? TransfusionStartUtc,
    DateTime? TransfusionStopUtc,
    decimal? VolumeTransfused,
    string? FinalDisposition,
    bool ReactionSuspected,
    bool HasMissingVisitContext,
    bool IsOpenAssignment,
    string? PatientIdentificationMethod = null,
    string? Transfusionist = null,
    long? UnitId = null,
    long? IssueId = null,
    DateTime? UnitExpiresUtc = null,
    string? ReturnReason = null,
    bool? ReissueEligible = null,
    string? IssuedTo = null,
    string? CoolerId = null,
    string? IssueType = null,
    string? EmergencyReleaseReason = null,
    string? SecondVerifier = null,
    string? EmergencyReleaseAuthorizer = null,
    string? IssueAppearance = null,
    string? WardAppearance = null,
    string? PtagCode = null,
    string? IssueCrossmatchStatus = null,
    // The patient's reaction investigation open when the unit was issued (Cycle 634).
    long? ReactionInvestigationOpenAtIssueId = null,
    // How the issue was entered (late, downtime back-entry, outside an outage, neonatal no crossmatch); empty otherwise.
    IReadOnlyList<string>? EntryNotes = null);

public sealed record PatientTestHistoryRowDto(
    long ResultId,
    DateTime VerifiedUtc,
    string TestCode,
    string TestName,
    string? Value,
    string? Interpretation,
    string AccessionNumber,
    long SpecimenId,
    long? OrderId,
    string? OrderNumber,
    int Version,
    string? VerifiedBy,
    ResultStatus Status,
    ResultSource Source,
    bool IsCurrent,
    string? Reason,
    string? EnteredBy = null,
    DateTime? EnteredUtc = null,
    string? InvalidatedBy = null,
    // Part of a correction or invalidation: a later version, a superseded one, or a corrected or invalidated status.
    bool HasRevision = false,
    string? Units = null,
    // Numeric results: L, H, LL, or HH against the test's ranges.
    string? AbnormalFlag = null,
    // Titers: the change from the previous titer of the same test ("2 dilutions higher than 1:8 on 2026-10-01").
    string? Trend = null);

/// <summary>Views over the chart's test history.</summary>
public static class PatientTestHistoryView
{
    /// <summary>
    /// Only results that were corrected or invalidated, every version of each, grouped by tube and test with the newest
    /// version first, so what changed reads as one chain.
    /// </summary>
    public static IReadOnlyList<PatientTestHistoryRowDto> RevisedOnly(IEnumerable<PatientTestHistoryRowDto> rows) =>
        rows.Where(r => r.HasRevision)
            .OrderBy(r => r.AccessionNumber, StringComparer.OrdinalIgnoreCase)
            .ThenBy(r => r.TestCode, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(r => r.Version)
            .ToList();

    public static string SourceLabel(ResultSource source) => source switch
    {
        ResultSource.Manual => "Manual",
        ResultSource.Instrument => "Instrument",
        ResultSource.Interface => "Interface",
        ResultSource.Calculated => "Calculated",
        _ => source.ToString()
    };
}
