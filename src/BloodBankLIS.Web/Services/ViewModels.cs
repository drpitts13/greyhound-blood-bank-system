using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Web.Services;

// View models for API responses whose source records live in the Api/Printing projects
// (not referenced by the UI). Shapes mirror the JSON the API emits.

/// <summary>An outbound message not yet acknowledged, with why it has not gone (Cycle 660).</summary>
public sealed record Hl7OutboundWaitingVm(
    long Id,
    string MessageType,
    string ControlId,
    DateTime QueuedUtc,
    int RetryCount,
    int MaxRetries,
    string Reason,
    bool Stuck);

public sealed record Hl7MessageVm(
    long Id,
    Hl7Direction Direction,
    string MessageType,
    string? TriggerEvent,
    string MessageControlId,
    Hl7MessageStatus Status,
    DateTime ReceivedUtc,
    DateTime? ProcessedUtc,
    string? AckCode,
    string? ErrorDetail,
    string? PatientMrn = null,
    string? PatientDisplayName = null,
    string? PlacerOrderNumber = null,
    string? TestCode = null,
    string? UnitNumber = null,
    long? PatientId = null,
    long? EndpointId = null,
    bool? ReplayAllowed = null,
    int? RetryCount = null,
    bool? RetriesExhausted = null,
    bool? ControlAlreadyApplied = null,
    long? AppliedByMessageId = null);

public sealed record Hl7MessageDetailVm(Hl7MessageVm Message, string? Raw);

public sealed record Hl7ErrorVm(
    long Id,
    long Hl7MessageId,
    string ErrorType,
    string ErrorDetail,
    int RetryCount,
    DateTime? NextRetryUtc,
    bool Resolved,
    string? MessageControlId = null,
    string? MessageType = null,
    string? TriggerEvent = null,
    string? AckCode = null,
    string? PatientMrn = null,
    string? PatientDisplayName = null,
    Hl7Direction? Direction = null,
    string? PlacerOrderNumber = null,
    string? TestCode = null,
    string? UnitNumber = null,
    long? PatientId = null,
    long? EndpointId = null,
    bool? ReplayAllowed = null,
    bool? RetriesExhausted = null,
    bool? ControlAlreadyApplied = null,
    string? ResolvedBy = null,
    DateTime? ResolvedUtc = null,
    string? ResolutionNote = null,
    DateTime? QueuedUtc = null,
    long? AppliedByMessageId = null);

public sealed record Hl7ReplayVm(string AckCode, string Ack, long LogId);

public sealed record Hl7FlushVm(int Sent);

public sealed record Hl7FileDropPollVm(int Processed);

public sealed record PrintJobVm(
    long Id,
    PrintJobType JobType,
    string TemplateCode,
    LabelFormat Format,
    string? TargetPrinter,
    string? ContextType,
    long? ContextId,
    PrintJobStatus Status,
    bool IsReprint,
    string? ReprintReason,
    string PrintedBy,
    DateTime? PrintedUtc,
    string? RenderedZpl,
    PrintDeliveryStatus DeliveryStatus,
    string? DeliveryError,
    bool HasPdf,
    string? ContextName = null);

public sealed record DeliverPrintRequestVm(long? PdfPrinterId = null, long? ZebraPrinterId = null);

public sealed record ZebraProbeVm(string Message);

public sealed record AuditEventVm(
    long Id,
    AuditEventType EventType,
    string EntityType,
    long? EntityId,
    string UserName,
    string? Workstation,
    DateTime OccurredUtc,
    string? OldValueJson,
    string? NewValueJson,
    string? Reason,
    long? SignatureId,
    string? EntityName = null);

public sealed record AuditPageVm(int Total, int Skip, int Take, List<AuditEventVm> Items);

public sealed record MeVm(string UserName, string DisplayName, int SecurityLevel, string[] Permissions);

public sealed record LoginResultVm(
    string? SessionToken,
    string UserName,
    string DisplayName,
    int SecurityLevel,
    string[] Permissions,
    LoginChallengeVm? Challenge = null);

/// <summary>Password accepted; a code ("Challenge") or authenticator setup ("EnrollmentRequired") is still needed.</summary>
public sealed record LoginChallengeVm(string Kind, string? SecretBase32 = null, string? ProvisioningUri = null, string? Message = null);

public sealed record LoginRequestVm(string UserName, string? Password = null, string? Workstation = null, string? OneTimeCode = null, string? NewPassword = null);

public sealed record ExpireDueVm(int Expired);

public sealed record SignatureCreatedVm(long Id);

public sealed record ModificationResultVm(long ModificationId, List<BloodUnitDto> ResultUnits);

public sealed record TransferRequestVm(long ToLocationId, string? Reason);
public sealed record ReasonRequestVm(string Reason);

public sealed record ConsentNoticeVm(string? Notice);
public sealed record DiscardUnitRequestVm(string Reason, string? SecondVerifier = null);

public sealed record AlertCountVm(int Open);

public sealed record DatabaseBackupVm(
    long Id,
    DateTime StartedUtc,
    DateTime? CompletedUtc,
    string Trigger,
    string RequestedBy,
    string Provider,
    string FileName,
    long? SizeBytes,
    string? Sha256,
    bool Succeeded,
    bool Verified,
    string? VerifyDetail,
    long? AuditEventCount,
    string? LastAuditHash,
    string? Error,
    DateTime? FileDeletedUtc);

public sealed record DatabaseBackupStatusVm(
    DateTime? LastGoodUtc,
    bool Overdue,
    int IntervalHours,
    int OverdueHours,
    int KeepCount,
    string Folder,
    List<DatabaseBackupVm> Recent);

public sealed record DiscardCodedUnitRequestVm(string ReasonCode, string? Comment = null, string? SecondVerifier = null);
public sealed record PrintRequestVm(LabelFormat Format = LabelFormat.Zpl, string? TemplateCode = null, string? TargetPrinter = null);

public sealed record SpecimenLabelTestPrintVm(BloodBankLIS.Application.Printing.LabelLayoutDocument Document, LabelFormat Format = LabelFormat.Pdf, long? PdfPrinterId = null, long? ZebraPrinterId = null);

public sealed record SpecimenLabelTestPrintResultVm(LabelFormat Format, string? Zpl, string? PdfBase64, string? SentTo);

public sealed record PrintAliquotLabelsVm(int Count, LabelFormat Format = LabelFormat.Zpl, string? TemplateCode = null, string? TargetPrinter = null);

public sealed record PtagIdRequiredVm(bool Required);

public sealed record SavedIdVm(long Id);

public sealed record DowntimeFiledVm(long Id, DowntimeEntryStatus Status, string? Problem);

public sealed record PrintManyRowVm(string Item, long? JobId, string? Problem);

public sealed record PrepareCompatibilityTagVm(long UnitId, long PatientId, IssueType IssueType, LabelFormat Format);
public sealed record SignatureRequestVm(
    string Action,
    string MeaningOfSignature,
    string? ContextType = null,
    long? ContextId = null,
    string? ReauthenticationSecret = null);
