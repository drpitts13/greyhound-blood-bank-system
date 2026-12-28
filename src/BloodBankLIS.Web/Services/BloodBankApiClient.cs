using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Audit;
using BloodBankLIS.Application.Governance;
using BloodBankLIS.Application.Quality;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BloodBankLIS.Application.Admin;
using BloodBankLIS.Application.Identity;
using BloodBankLIS.Application.Billing;
using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Immunohematology;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.Isbt128;
using BloodBankLIS.Application.Issuing;
using BloodBankLIS.Application.Modifications;
using BloodBankLIS.Application.PatientWorkspace;
using BloodBankLIS.Application.Patients;
using BloodBankLIS.Application.Printing;
using BloodBankLIS.Application.Reporting;
using BloodBankLIS.Domain.Reporting;
using BloodBankLIS.Application.Reference;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Application.Specimens;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Workspace;
using BloodBankLIS.Application.Desk;
using BloodBankLIS.Application.Supply;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Web.Services;

/// <summary>
/// Typed client over the Blood Bank HTTP API. Every method returns an
/// <see cref="ApiResult{T}"/> that normalizes success, non-blocking warnings, safety
/// gate blocks (422), and auth/validation failures so the UI handles them uniformly.
/// </summary>
public sealed class BloodBankApiClient
{
    public const string DefaultBaseUrl = "http://localhost:5177/";

    private readonly HttpClient _http;

    private static readonly JsonSerializerOptions Json = ClinicalJson.WebOptions;

    public BloodBankApiClient(HttpClient http)
    {
        _http = http;
    }

    // ---- Identity ----
    public Task<ApiResult<MeVm>> GetMeAsync(CancellationToken ct = default) =>
        SendAsync<MeVm>(HttpMethod.Get, "api/me", ct: ct);

    public Task<ApiResult<LoginResultVm>> LoginAsync(LoginRequestVm req, CancellationToken ct = default) =>
        SendAsync<LoginResultVm>(HttpMethod.Post, "api/auth/login", req, ct);

    public Task<ApiResult<object>> LogoutAsync(CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/auth/logout", ct: ct);

    // ---- Workspace ----
    public Task<ApiResult<List<SearchHitDto>>> SearchRecordsAsync(string query, CancellationToken ct = default) =>
        SendAsync<List<SearchHitDto>>(HttpMethod.Post, "api/workspace/search", new { query }, ct);

    public Task<ApiResult<List<SearchHitDto>>> GetRecentRecordsAsync(CancellationToken ct = default) =>
        SendAsync<List<SearchHitDto>>(HttpMethod.Get, "api/workspace/recent", ct: ct);

    public Task<ApiResult<object>> RecordOpenedAsync(string kind, long id, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/workspace/recent", new { kind, id }, ct);

    public Task<ApiResult<Dictionary<string, string>>> GetPreferencesAsync(CancellationToken ct = default) =>
        SendAsync<Dictionary<string, string>>(HttpMethod.Get, "api/workspace/preferences", ct: ct);

    public Task<ApiResult<object>> SavePreferenceAsync(string key, string? value, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Put, "api/workspace/preferences", new { key, value }, ct);

    // ---- Bench ----
    public Task<ApiResult<BatchOutcome>> AssignTestsAsync(AssignTestsRequest req, CancellationToken ct = default) =>
        SendAsync<BatchOutcome>(HttpMethod.Post, "api/bench/assignments", req, ct);

    public Task<ApiResult<List<string>>> GetBenchStaffAsync(CancellationToken ct = default) =>
        SendAsync<List<string>>(HttpMethod.Get, "api/bench/staff", ct: ct);

    public Task<ApiResult<byte[]>> PrintWorksheetAsync(string? testCode, CancellationToken ct = default) =>
        SendForFileAsync(HttpMethod.Post, $"api/bench/worksheet?testCode={Uri.EscapeDataString(testCode ?? "")}", ct);

    public Task<ApiResult<List<BatchItemResult>>> SaveBatchResultsAsync(IReadOnlyList<SaveTestResultRequest> rows, CancellationToken ct = default) =>
        SendAsync<List<BatchItemResult>>(HttpMethod.Post, "api/bench/results", rows, ct);

    public Task<ApiResult<List<AwaitingVerificationDto>>> GetAwaitingVerificationAsync(CancellationToken ct = default) =>
        SendAsync<List<AwaitingVerificationDto>>(HttpMethod.Get, "api/bench/awaiting-verification", ct: ct);

    public Task<ApiResult<List<BatchItemResult>>> VerifyBatchAsync(BatchVerifyRequest req, CancellationToken ct = default) =>
        SendAsync<List<BatchItemResult>>(HttpMethod.Post, "api/bench/verify", req, ct);

    public Task<ApiResult<List<TurnaroundRowDto>>> GetTurnaroundAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        SendAsync<List<TurnaroundRowDto>>(HttpMethod.Get, $"api/bench/turnaround?from={fromUtc:yyyy-MM-ddTHH:mm:ss}Z&to={toUtc:yyyy-MM-ddTHH:mm:ss}Z", ct: ct);

    public Task<ApiResult<List<AntibodyTiterDto>>> GetTitersAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<AntibodyTiterDto>>(HttpMethod.Get, $"api/patients/{patientId}/titers", ct: ct);

    public Task<ApiResult<object>> RecordTiterAsync(long patientId, RecordTiterRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/patients/{patientId}/titers", req, ct);

    public Task<ApiResult<object>> VoidTiterAsync(long patientId, long id, string reason, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/patients/{patientId}/titers/{id}/void", new VoidRequest(reason), ct);

    public Task<ApiResult<PagedResult<SendOutDto>>> GetSendOutsAsync(bool open, int skip, int take, CancellationToken ct = default) =>
        SendAsync<PagedResult<SendOutDto>>(HttpMethod.Get, $"api/send-outs?open={(open ? "true" : "false")}&skip={skip}&take={take}", ct: ct);

    public Task<ApiResult<object>> CreateSendOutAsync(CreateSendOutRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/send-outs", req, ct);

    public Task<ApiResult<object>> SendOutArrivedAsync(long id, SendOutArrivedRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/send-outs/{id}/arrived", req, ct);

    public Task<ApiResult<object>> SendOutResultAsync(long id, SendOutResultRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/send-outs/{id}/result", req, ct);

    public Task<ApiResult<object>> CancelSendOutAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/send-outs/{id}/cancel", new VoidRequest(reason), ct);

    public Task<ApiResult<List<StoredSpecimenDto>>> SearchSpecimenStorageAsync(string? query, bool discardDueOnly, CancellationToken ct = default) =>
        SendAsync<List<StoredSpecimenDto>>(HttpMethod.Post, "api/specimen-storage/search", new { query, discardDueOnly }, ct);

    public Task<ApiResult<object>> StoreSpecimenAsync(StoreSpecimenRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/specimen-storage", req, ct);

    public Task<ApiResult<object>> RetrieveSpecimenAsync(long specimenId, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/specimen-storage/{specimenId}/retrieve", new { }, ct);

    public Task<ApiResult<BatchOutcome>> DiscardSpecimensAsync(IReadOnlyList<long> specimenIds, CancellationToken ct = default) =>
        SendAsync<BatchOutcome>(HttpMethod.Post, "api/specimen-storage/discard", specimenIds, ct);

    public Task<ApiResult<List<CriticalResultDto>>> GetCriticalResultsAsync(CancellationToken ct = default) =>
        SendAsync<List<CriticalResultDto>>(HttpMethod.Get, "api/critical-results", ct: ct);

    public Task<ApiResult<PagedResult<CriticalNoticeDto>>> GetCriticalResultLogAsync(int skip, int take, CancellationToken ct = default) =>
        SendAsync<PagedResult<CriticalNoticeDto>>(HttpMethod.Get, $"api/critical-results/log?skip={skip}&take={take}", ct: ct);

    public Task<ApiResult<object>> RecordCriticalNoticeAsync(RecordNoticeRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/critical-results/notices", req, ct);

    public Task<ApiResult<List<CriticalDefinitionDto>>> GetCriticalDefinitionsAsync(CancellationToken ct = default) =>
        SendAsync<List<CriticalDefinitionDto>>(HttpMethod.Get, "api/critical-results/definitions", ct: ct);

    public Task<ApiResult<CriticalDefinitionDto>> SaveCriticalDefinitionAsync(long? id, SaveCriticalDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<CriticalDefinitionDto>(id is null ? HttpMethod.Post : HttpMethod.Put, $"api/critical-results/definitions{(id is null ? "" : $"/{id}")}", req, ct);

    public Task<ApiResult<List<OrderSetDto>>> GetOrderSetsAsync(bool includeInactive = false, CancellationToken ct = default) =>
        SendAsync<List<OrderSetDto>>(HttpMethod.Get, $"api/order-sets?includeInactive={(includeInactive ? "true" : "false")}", ct: ct);

    public Task<ApiResult<object>> SaveOrderSetAsync(long? id, SaveOrderSetRequest req, CancellationToken ct = default) =>
        SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, $"api/order-sets{(id is null ? "" : $"/{id}")}", req, ct);

    public Task<ApiResult<List<SurgicalCaseDto>>> GetSurgicalCasesAsync(bool closed, CancellationToken ct = default) =>
        SendAsync<List<SurgicalCaseDto>>(HttpMethod.Get, $"api/surgical-cases?closed={(closed ? "true" : "false")}", ct: ct);

    public Task<ApiResult<object>> SaveSurgicalCaseAsync(long? id, SaveSurgicalCaseRequest req, CancellationToken ct = default) =>
        SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, $"api/surgical-cases{(id is null ? "" : $"/{id}")}", req, ct);

    public Task<ApiResult<object>> CompleteSurgicalCaseAsync(long id, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/surgical-cases/{id}/complete", new { }, ct);

    public Task<ApiResult<object>> CancelSurgicalCaseAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/surgical-cases/{id}/cancel", new VoidRequest(reason), ct);

    // ---- Operations ----
    public Task<ApiResult<List<MtpEventDto>>> GetMtpEventsAsync(bool ended, CancellationToken ct = default) =>
        SendAsync<List<MtpEventDto>>(HttpMethod.Get, $"api/mtp/events?ended={(ended ? "true" : "false")}", ct: ct);

    public Task<ApiResult<object>> StartMtpAsync(StartMtpRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/mtp/events", req, ct);

    public Task<ApiResult<object>> RequestMtpPackAsync(long eventId, long packId, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/mtp/events/{eventId}/packs/{packId}", ct: ct);

    public Task<ApiResult<object>> EndMtpAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/mtp/events/{id}/end", new VoidRequest(reason), ct);

    public Task<ApiResult<object>> MtpRoundReadyAsync(long id, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/mtp/rounds/{id}/ready", ct: ct);

    public Task<ApiResult<object>> MtpRoundSentAsync(long id, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/mtp/rounds/{id}/sent", ct: ct);

    public Task<ApiResult<object>> CancelMtpRoundAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/mtp/rounds/{id}/cancel", new VoidRequest(reason), ct);

    public Task<ApiResult<List<MtpPackDto>>> GetMtpPacksAsync(CancellationToken ct = default) =>
        SendAsync<List<MtpPackDto>>(HttpMethod.Get, "api/mtp/packs", ct: ct);

    public Task<ApiResult<object>> SaveMtpPackAsync(long? id, SaveMtpPackRequest req, CancellationToken ct = default) =>
        SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/mtp/packs" : $"api/mtp/packs/{id}", req, ct);

    public Task<ApiResult<List<PickupDto>>> GetPickupsAsync(bool closed, CancellationToken ct = default) =>
        SendAsync<List<PickupDto>>(HttpMethod.Get, $"api/pickups?closed={(closed ? "true" : "false")}", ct: ct);

    public Task<ApiResult<object>> CreatePickupAsync(CreatePickupRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/pickups", req, ct);

    public Task<ApiResult<object>> MovePickupAsync(long id, PickupStatus status, string? text, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/pickups/{id}/{status}", new VoidRequest(text ?? string.Empty), ct);

    public Task<ApiResult<List<DeviationPlanDto>>> GetDeviationPlansAsync(CancellationToken ct = default) =>
        SendAsync<List<DeviationPlanDto>>(HttpMethod.Get, "api/deviations/plans", ct: ct);

    public Task<ApiResult<object>> SaveDeviationPlanAsync(long id, SaveDeviationPlanRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Put, $"api/deviations/{id}/plan", req, ct);

    public Task<ApiResult<object>> AddDeviationTaskAsync(long id, AddDeviationTaskRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/deviations/{id}/tasks", req, ct);

    public Task<ApiResult<object>> EndDeviationTaskAsync(long taskId, bool cancel, string reason, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/deviations/tasks/{taskId}/{(cancel ? "cancel" : "done")}", new { reason }, ct);

    public Task<ApiResult<object>> RecordDeviationEffectivenessAsync(long id, RecordEffectivenessRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/deviations/{id}/effectiveness", req, ct);

    public Task<ApiResult<List<EquipmentDto>>> GetEquipmentAsync(CancellationToken ct = default) =>
        SendAsync<List<EquipmentDto>>(HttpMethod.Get, "api/equipment", ct: ct);

    public Task<ApiResult<List<EquipmentWorkDto>>> GetEquipmentWorkAsync(long id, CancellationToken ct = default) =>
        SendAsync<List<EquipmentWorkDto>>(HttpMethod.Get, $"api/equipment/{id}/work", ct: ct);

    public Task<ApiResult<object>> SaveEquipmentAsync(long? id, SaveEquipmentRequest req, CancellationToken ct = default) =>
        SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/equipment" : $"api/equipment/{id}", req, ct);

    public Task<ApiResult<object>> SaveEquipmentTaskAsync(long equipmentId, long? id, SaveEquipmentTaskRequest req, CancellationToken ct = default) =>
        SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? $"api/equipment/{equipmentId}/tasks" : $"api/equipment/{equipmentId}/tasks/{id}", req, ct);

    public Task<ApiResult<object>> RecordEquipmentWorkAsync(long id, RecordEquipmentWorkRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/equipment/{id}/work", req, ct);

    public Task<ApiResult<object>> SetEquipmentStatusAsync(long id, SetEquipmentStatusRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/equipment/{id}/status", req, ct);

    public Task<ApiResult<List<CompetencyStatusDto>>> GetCompetencyStatusAsync(bool mine, CancellationToken ct = default) =>
        SendAsync<List<CompetencyStatusDto>>(HttpMethod.Get, $"api/competency/{(mine ? "mine" : "")}", ct: ct);

    /// <param name="userName">Null for the signed-in person.</param>
    public Task<ApiResult<List<CompetencyRecordDto>>> GetCompetencyHistoryAsync(string? userName, CancellationToken ct = default) =>
        SendAsync<List<CompetencyRecordDto>>(HttpMethod.Get, $"api/competency/{(userName is null ? "mine/history" : $"history?userName={Uri.EscapeDataString(userName)}")}", ct: ct);

    public Task<ApiResult<List<CompetencyDto>>> GetCompetenciesAsync(CancellationToken ct = default) =>
        SendAsync<List<CompetencyDto>>(HttpMethod.Get, "api/competency/definitions", ct: ct);

    public Task<ApiResult<object>> SaveCompetencyAsync(long? id, SaveCompetencyRequest req, CancellationToken ct = default) =>
        SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/competency/definitions" : $"api/competency/definitions/{id}", req, ct);

    public Task<ApiResult<object>> AssignCompetencyAsync(long id, AssignCompetencyRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/competency/definitions/{id}/assign", req, ct);

    public Task<ApiResult<object>> RecordCompetencyAsync(RecordCompetencyRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/competency/records", req, ct);

    public Task<ApiResult<object>> VoidCompetencyAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/competency/records/{id}/void", new { reason }, ct);

    public Task<ApiResult<ReagentTrendDto>> GetReagentTrendAsync(long reagentId, int days, CancellationToken ct = default) =>
        SendAsync<ReagentTrendDto>(HttpMethod.Get, $"api/reagents/{reagentId}/trend?days={days}", ct: ct);

    public Task<ApiResult<object>> RecordLotComparisonAsync(RecordLotComparisonRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/reagents/lot-comparisons", req, ct);

    public Task<ApiResult<List<QualityIndicatorDto>>> GetQualityIndicatorsAsync(int months, CancellationToken ct = default) =>
        SendAsync<List<QualityIndicatorDto>>(HttpMethod.Get, $"api/quality-indicators?months={months}", ct: ct);

    public Task<ApiResult<object>> SaveQualityTargetAsync(QualityIndicator indicator, decimal? target, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Put, $"api/quality-indicators/{indicator}/target", new SaveQualityTargetRequest(target), ct);

    public Task<ApiResult<HemovigilanceSummaryDto>> GetHemovigilanceAsync(DateOnly from, DateOnly to, CancellationToken ct = default) =>
        SendAsync<HemovigilanceSummaryDto>(HttpMethod.Get, $"api/hemovigilance?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", ct: ct);

    public Task<ApiResult<byte[]>> ExportHemovigilanceAsync(DateOnly from, DateOnly to, bool cases, CancellationToken ct = default) =>
        SendForFileAsync(HttpMethod.Get, $"api/hemovigilance/export?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&cases={cases}", ct);

    public Task<ApiResult<List<Domain.Entities.HemovigilanceTerm>>> GetHemovigilanceTermsAsync(CancellationToken ct = default) =>
        SendAsync<List<Domain.Entities.HemovigilanceTerm>>(HttpMethod.Get, "api/hemovigilance/terms", ct: ct);

    public Task<ApiResult<object>> SaveHemovigilanceTermAsync(long? id, SaveHemovigilanceTermRequest req, CancellationToken ct = default) =>
        SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/hemovigilance/terms" : $"api/hemovigilance/terms/{id}", req, ct);

    public Task<ApiResult<object>> ClassifyReactionAsync(long id, ClassifyReactionRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Put, $"api/hemovigilance/cases/{id}", req, ct);

    public Task<ApiResult<List<ReportScheduleDto>>> GetReportSchedulesAsync(CancellationToken ct = default) =>
        SendAsync<List<ReportScheduleDto>>(HttpMethod.Get, "api/report-schedules", ct: ct);

    public Task<ApiResult<object>> SaveReportScheduleAsync(long? id, SaveReportScheduleRequest req, CancellationToken ct = default) =>
        SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/report-schedules" : $"api/report-schedules/{id}", req, ct);

    public Task<ApiResult<object>> RunReportScheduleAsync(long id, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/report-schedules/{id}/run", ct: ct);

    public Task<ApiResult<List<StoredReportDto>>> GetStoredReportsAsync(CancellationToken ct = default) =>
        SendAsync<List<StoredReportDto>>(HttpMethod.Get, "api/report-schedules/files", ct: ct);

    public Task<ApiResult<byte[]>> OpenStoredReportAsync(long id, CancellationToken ct = default) =>
        SendForFileAsync(HttpMethod.Get, $"api/report-schedules/files/{id}", ct);

    public Task<ApiResult<DowntimePacketStatusDto>> GetDowntimePacketsAsync(CancellationToken ct = default) =>
        SendAsync<DowntimePacketStatusDto>(HttpMethod.Get, "api/downtime-packet", ct: ct);

    public Task<ApiResult<object>> BuildDowntimePacketAsync(CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/downtime-packet", ct: ct);

    public Task<ApiResult<byte[]>> OpenDowntimePacketAsync(long id, CancellationToken ct = default) =>
        SendForFileAsync(HttpMethod.Get, $"api/downtime-packet/{id}", ct);

    public Task<ApiResult<List<InterfaceHealthDto>>> GetInterfaceHealthAsync(CancellationToken ct = default) =>
        SendAsync<List<InterfaceHealthDto>>(HttpMethod.Get, "api/hl7/health", ct: ct);

    public Task<ApiResult<object>> SendStoppedAgainAsync(long? endpointId, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/hl7/health/send-again?endpointId={endpointId}", ct: ct);

    public Task<ApiResult<AuditChainStatusDto>> GetAuditChainAsync(CancellationToken ct = default) =>
        SendAsync<AuditChainStatusDto>(HttpMethod.Get, "api/audit-chain", ct: ct);

    public Task<ApiResult<AuditChainCheckDto>> CheckAuditChainAsync(CancellationToken ct = default) =>
        SendAsync<AuditChainCheckDto>(HttpMethod.Post, "api/audit-chain", ct: ct);

    public Task<ApiResult<List<CoolerDto>>> GetCoolersAsync(CancellationToken ct = default) =>
        SendAsync<List<CoolerDto>>(HttpMethod.Get, "api/coolers", ct: ct);

    public Task<ApiResult<List<CoolerTripDto>>> GetCoolerTripsAsync(CancellationToken ct = default) =>
        SendAsync<List<CoolerTripDto>>(HttpMethod.Get, "api/coolers/trips", ct: ct);

    public Task<ApiResult<object>> SaveCoolerAsync(long? id, SaveCoolerRequest req, CancellationToken ct = default) =>
        SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/coolers" : $"api/coolers/{id}", req, ct);

    public Task<ApiResult<object>> SendCoolerAsync(long id, SendCoolerRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/coolers/{id}/send", req, ct);

    public Task<ApiResult<object>> ReturnCoolerAsync(long tripId, ReturnCoolerRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/coolers/trips/{tripId}/return", req, ct);

    public Task<ApiResult<List<VitalsDto>>> GetVitalsAsync(long issueId, CancellationToken ct = default) =>
        SendAsync<List<VitalsDto>>(HttpMethod.Get, $"api/issues/{issueId}/vitals", ct: ct);

    public Task<ApiResult<object>> RecordVitalsAsync(long issueId, RecordVitalsRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/issues/{issueId}/vitals", req, ct);

    public Task<ApiResult<object>> VoidVitalsAsync(long issueId, long id, string reason, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/issues/{issueId}/vitals/{id}/void", new VoidRequest(reason), ct);

    public Task<ApiResult<List<BatchItemResult>>> IssueSeveralAsync(IReadOnlyList<IssueUnitRequest> req, CancellationToken ct = default) =>
        SendAsync<List<BatchItemResult>>(HttpMethod.Post, "api/issues/batch", req, ct);

    public Task<ApiResult<List<BatchItemResult>>> BatchTransferAsync(BatchTransferRequest req, CancellationToken ct = default) =>
        SendAsync<List<BatchItemResult>>(HttpMethod.Post, "api/inventory/units/batch/transfer", req, ct);

    public Task<ApiResult<List<BatchItemResult>>> BatchQuarantineAsync(BatchQuarantineRequest req, CancellationToken ct = default) =>
        SendAsync<List<BatchItemResult>>(HttpMethod.Post, "api/inventory/units/batch/quarantine", req, ct);

    public Task<ApiResult<List<BatchItemResult>>> BatchDiscardAsync(BatchDiscardRequest req, CancellationToken ct = default) =>
        SendAsync<List<BatchItemResult>>(HttpMethod.Post, "api/inventory/units/batch/discard", req, ct);

    public Task<ApiResult<FindUnitsChoices>> GetFindUnitsChoicesAsync(CancellationToken ct = default) =>
        SendAsync<FindUnitsChoices>(HttpMethod.Get, "api/inventory/find/choices", ct: ct);

    public Task<ApiResult<FindUnitsResult>> FindUnitsAsync(FindUnitsRequest req, CancellationToken ct = default) =>
        SendAsync<FindUnitsResult>(HttpMethod.Post, "api/inventory/find", req, ct);

    public Task<ApiResult<ParForecastDto>> GetParForecastAsync(int? days, int? cover, CancellationToken ct = default) =>
        SendAsync<ParForecastDto>(HttpMethod.Get, days is null || cover is null ? "api/stock-par/forecast" : $"api/stock-par/forecast?days={days}&cover={cover}", ct: ct);

    public Task<ApiResult<List<CountSummaryDto>>> GetCountsAsync(CancellationToken ct = default) =>
        SendAsync<List<CountSummaryDto>>(HttpMethod.Get, "api/inventory-counts", ct: ct);

    public Task<ApiResult<CountDetailDto>> GetCountAsync(long id, CancellationToken ct = default) =>
        SendAsync<CountDetailDto>(HttpMethod.Get, $"api/inventory-counts/{id}", ct: ct);

    public Task<ApiResult<CreatedId>> StartCountAsync(StartCountRequest req, CancellationToken ct = default) =>
        SendAsync<CreatedId>(HttpMethod.Post, "api/inventory-counts", req, ct);

    public Task<ApiResult<CountScanResult>> ScanCountAsync(long id, string text, CancellationToken ct = default) =>
        SendAsync<CountScanResult>(HttpMethod.Post, $"api/inventory-counts/{id}/scans", new VoidRequest(text), ct);

    public Task<ApiResult<object>> CloseCountAsync(long id, string? comment, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/inventory-counts/{id}/close", new VoidRequest(comment ?? string.Empty), ct);

    public Task<ApiResult<DonationListResult>> CheckDonationListAsync(DonationListRequest req, CancellationToken ct = default) =>
        SendAsync<DonationListResult>(HttpMethod.Post, "api/lookback-list/check", req, ct);

    public Task<ApiResult<DonationListResult>> RecallDonationListAsync(DonationListRequest req, CancellationToken ct = default) =>
        SendAsync<DonationListResult>(HttpMethod.Post, "api/lookback-list/recall", req, ct);

    public Task<ApiResult<List<DerivativeProductDto>>> GetDerivativesAsync(bool includeInactive, CancellationToken ct = default) =>
        SendAsync<List<DerivativeProductDto>>(HttpMethod.Get, $"api/derivatives?includeInactive={(includeInactive ? "true" : "false")}", ct: ct);

    public Task<ApiResult<List<DerivativeLotDto>>> FindDerivativeLotsAsync(string number, CancellationToken ct = default) =>
        SendAsync<List<DerivativeLotDto>>(HttpMethod.Get, $"api/derivatives/lots?number={Uri.EscapeDataString(number)}", ct: ct);

    public Task<ApiResult<DerivativeLotDetailDto>> GetDerivativeLotAsync(long id, CancellationToken ct = default) =>
        SendAsync<DerivativeLotDetailDto>(HttpMethod.Get, $"api/derivatives/lots/{id}", ct: ct);

    public Task<ApiResult<object>> SaveDerivativeProductAsync(long? id, SaveDerivativeProductRequest req, CancellationToken ct = default) =>
        SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/derivatives/products" : $"api/derivatives/products/{id}", req, ct);

    public Task<ApiResult<object>> ReceiveDerivativeAsync(ReceiveDerivativeRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/derivatives/receive", req, ct);

    public Task<ApiResult<object>> DispenseDerivativeAsync(DispenseDerivativeRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/derivatives/dispense", req, ct);

    public Task<ApiResult<object>> ReturnDerivativeAsync(long id, ReturnDerivativeBody req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/derivatives/dispenses/{id}/return", req, ct);

    public Task<ApiResult<object>> AdjustDerivativeAsync(long id, DerivativeStockRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/derivatives/lots/{id}/stock", req, ct);

    public Task<ApiResult<object>> HoldDerivativeAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/derivatives/lots/{id}/hold", new VoidRequest(reason ?? string.Empty), ct);

    // ---- Patients ----
    public Task<ApiResult<PagedResult<PatientDto>>> SearchPatientsAsync(string? query, int skip, int take, CancellationToken ct = default) =>
        SendAsync<PagedResult<PatientDto>>(HttpMethod.Post, "api/patients/search", new { query, skip, take }, ct);

    public Task<ApiResult<List<PatientDto>>> GetPatientsAsync(CancellationToken ct = default) =>
        SendAsync<List<PatientDto>>(HttpMethod.Get, "api/patients", ct: ct);

    public Task<ApiResult<PatientDto>> GetPatientAsync(long id, CancellationToken ct = default) =>
        SendAsync<PatientDto>(HttpMethod.Get, $"api/patients/{id}", ct: ct);

    public Task<ApiResult<PatientDto>> CreatePatientAsync(CreatePatientRequest req, CancellationToken ct = default) =>
        SendAsync<PatientDto>(HttpMethod.Post, "api/patients", req, ct);

    public Task<ApiResult<PatientDto>> UpdatePatientAsync(long id, UpdatePatientRequest req, CancellationToken ct = default) =>
        SendAsync<PatientDto>(HttpMethod.Put, $"api/patients/{id}", req, ct);

    public Task<ApiResult<PatientDto>> MergePatientAsync(long survivorId, MergePatientsRequest req, CancellationToken ct = default) =>
        SendAsync<PatientDto>(HttpMethod.Post, $"api/patients/{survivorId}/merge", req, ct);

    public Task<ApiResult<MergePreviewDto>> PreviewMergeAsync(long survivorId, string duplicateMrn, CancellationToken ct = default) =>
        SendAsync<MergePreviewDto>(HttpMethod.Post, $"api/patients/{survivorId}/merge/preview", new MergePatientsRequest(duplicateMrn, string.Empty), ct);

    public Task<ApiResult<List<DuplicateCandidateDto>>> GetDuplicatePatientsAsync(CancellationToken ct = default) =>
        SendAsync<List<DuplicateCandidateDto>>(HttpMethod.Get, "api/patients/duplicates", ct: ct);

    public Task<ApiResult<object>> MarkNotDuplicateAsync(NotDuplicateRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/patients/duplicates/not-duplicate", req, ct);

    public Task<ApiResult<List<TimelineEntryDto>>> GetPatientTimelineAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<TimelineEntryDto>>(HttpMethod.Get, $"api/patients/{patientId}/timeline", ct: ct);

    public Task<ApiResult<List<PatientTransplantDto>>> GetTransplantsAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<PatientTransplantDto>>(HttpMethod.Get, $"api/patients/{patientId}/transplants", ct: ct);

    public Task<ApiResult<PatientTransplantDto>> SaveTransplantAsync(long patientId, SaveTransplantRequest req, CancellationToken ct = default) =>
        SendAsync<PatientTransplantDto>(HttpMethod.Put, $"api/patients/{patientId}/transplants", req, ct);

    public Task<ApiResult<PatientTransplantDto>> EndTransplantAsync(long patientId, long id, EndTransplantRequest req, CancellationToken ct = default) =>
        SendAsync<PatientTransplantDto>(HttpMethod.Post, $"api/patients/{patientId}/transplants/{id}/end", req, ct);

    public Task<ApiResult<PagedResult<HistoricalImportRowDto>>> GetHistoryImportAsync(HistoricalImportStatus status, int skip, int take, CancellationToken ct = default) =>
        SendAsync<PagedResult<HistoricalImportRowDto>>(HttpMethod.Get, $"api/history-import?status={status}&skip={skip}&take={take}", ct: ct);

    public Task<ApiResult<object>> UploadHistoryImportAsync(UploadHistoryRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/history-import", req, ct);

    public Task<ApiResult<ReviewHistoryResult>> ReviewHistoryImportAsync(ReviewHistoryRequest req, CancellationToken ct = default) =>
        SendAsync<ReviewHistoryResult>(HttpMethod.Post, "api/history-import/review", req, ct);

    public Task<ApiResult<byte[]>> PrintAntibodyCardAsync(long patientId, CancellationToken ct = default) =>
        SendForFileAsync(HttpMethod.Post, $"api/patients/{patientId}/antibody-card", ct);

    public Task<ApiResult<List<RecordNoteDto>>> GetNotesAsync(RecordKind kind, long recordId, CancellationToken ct = default) =>
        SendAsync<List<RecordNoteDto>>(HttpMethod.Get, $"api/notes?kind={(int)kind}&recordId={recordId}", ct: ct);

    public Task<ApiResult<Dictionary<long, List<RecordNoteDto>>>> GetNotesAsync(RecordKind kind, IEnumerable<long> recordIds, CancellationToken ct = default) =>
        SendAsync<Dictionary<long, List<RecordNoteDto>>>(HttpMethod.Get, $"api/notes/many?kind={(int)kind}{string.Concat(recordIds.Distinct().Take(300).Select(id => $"&id={id}"))}", ct: ct);

    public Task<ApiResult<object>> AddNoteAsync(AddNoteRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, "api/notes", request, ct: ct);

    public Task<ApiResult<object>> EndNoteAsync(long id, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/notes/{id}/end", ct: ct);

    public Task<ApiResult<List<AnnouncementDto>>> GetAnnouncementsAsync(bool all = false, CancellationToken ct = default) =>
        SendAsync<List<AnnouncementDto>>(HttpMethod.Get, all ? "api/announcements/all" : "api/announcements", ct: ct);

    public Task<ApiResult<object>> PostAnnouncementAsync(PostAnnouncementRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, "api/announcements", request, ct: ct);

    public Task<ApiResult<object>> WithdrawAnnouncementAsync(long id, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/announcements/{id}/withdraw", ct: ct);

    public Task<ApiResult<object>> MarkAnnouncementReadAsync(long id, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/announcements/{id}/read", ct: ct);

    public Task<ApiResult<List<StaffTaskDto>>> GetStaffTasksAsync(bool everyone, bool closed, CancellationToken ct = default) =>
        SendAsync<List<StaffTaskDto>>(HttpMethod.Get, $"api/tasks?everyone={everyone}&closed={closed}", ct: ct);

    public Task<ApiResult<List<StaffPersonDto>>> GetStaffPeopleAsync(CancellationToken ct = default) => SendAsync<List<StaffPersonDto>>(HttpMethod.Get, "api/tasks/people", ct: ct);

    public Task<ApiResult<object>> SaveStaffTaskAsync(long? id, SaveStaffTaskRequest request, CancellationToken ct = default) =>
        SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/tasks" : $"api/tasks/{id}", request, ct: ct);

    public Task<ApiResult<object>> EndStaffTaskAsync(long id, EndStaffTaskRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/tasks/{id}/end", request, ct: ct);

    public Task<ApiResult<List<RecordFileDto>>> GetFilesAsync(RecordKind kind, long recordId, CancellationToken ct = default) =>
        SendAsync<List<RecordFileDto>>(HttpMethod.Get, $"api/files?kind={(int)kind}&recordId={recordId}", ct: ct);

    public Task<ApiResult<object>> AddFileAsync(RecordKind kind, long recordId, string fileName, string? description, byte[] content, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/files?kind={(int)kind}&recordId={recordId}&fileName={Uri.EscapeDataString(fileName)}&description={Uri.EscapeDataString(description ?? string.Empty)}", new ByteArrayContent(content), ct: ct);

    public Task<ApiResult<byte[]>> OpenFileAsync(long id, CancellationToken ct = default) => SendForFileAsync(HttpMethod.Get, $"api/files/{id}/content", ct);

    public Task<ApiResult<object>> RemoveFileAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/files/{id}/remove", new { reason }, ct: ct);

    public Task<ApiResult<List<AccessKeyDto>>> GetAccessKeysAsync(CancellationToken ct = default) => SendAsync<List<AccessKeyDto>>(HttpMethod.Get, "api/admin/access-keys", ct: ct);

    public Task<ApiResult<NewAccessKeyDto>> CreateAccessKeyAsync(CreateAccessKeyRequest request, CancellationToken ct = default) => SendAsync<NewAccessKeyDto>(HttpMethod.Post, "api/admin/access-keys", request, ct: ct);

    public Task<ApiResult<object>> RevokeAccessKeyAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/admin/access-keys/{id}/revoke", new { reason }, ct: ct);

    public Task<ApiResult<WallDto>> GetWallAsync(string key, CancellationToken ct = default) =>
        SendAsync<WallDto>(HttpMethod.Get, "api/wall", ct: ct, extraHeaders: new Dictionary<string, string> { ["X-Access-Key"] = key });

    public Task<ApiResult<object>> RecordTableExportAsync(string page, string columns, int rows, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/table-exports", new { page, columns, rows }, ct: ct);

    // ---- Patient care ----
    public Task<ApiResult<List<ConsentDto>>> GetConsentsAsync(long patientId, CancellationToken ct = default) => SendAsync<List<ConsentDto>>(HttpMethod.Get, $"api/patients/{patientId}/consents", ct: ct);
    public Task<ApiResult<ConsentNoticeVm>> GetConsentNoticeAsync(long patientId, CancellationToken ct = default) => SendAsync<ConsentNoticeVm>(HttpMethod.Get, $"api/patients/{patientId}/consent-notice", ct: ct);
    public Task<ApiResult<object>> AddConsentAsync(long patientId, SaveConsentRequest r, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patients/{patientId}/consents", r, ct);
    public Task<ApiResult<object>> EndConsentAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patient-care/consents/{id}/end", new ReasonRequestVm(reason), ct);
    public Task<ApiResult<FamilyDto>> GetFamilyAsync(long patientId, CancellationToken ct = default) => SendAsync<FamilyDto>(HttpMethod.Get, $"api/patients/{patientId}/family", ct: ct);
    public Task<ApiResult<object>> LinkMotherAsync(long patientId, string mrn, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patients/{patientId}/family/mother", new LinkMotherRequest(mrn), ct);
    public Task<ApiResult<object>> EndFamilyLinkAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patient-care/family/{id}/end", new ReasonRequestVm(reason), ct);
    public Task<ApiResult<List<CordWorkupDto>>> GetCordWorkupsAsync(long patientId, CancellationToken ct = default) => SendAsync<List<CordWorkupDto>>(HttpMethod.Get, $"api/patients/{patientId}/cord-blood", ct: ct);
    public Task<ApiResult<object>> SaveCordWorkupAsync(long patientId, long? id, SaveCordWorkupRequest r, CancellationToken ct = default) => SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, $"api/patients/{patientId}/cord-blood{(id is null ? "" : $"/{id}")}", r, ct);
    public Task<ApiResult<object>> CompleteCordWorkupAsync(long id, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patient-care/cord-blood/{id}/complete", ct: ct);
    public Task<ApiResult<object>> VoidCordWorkupAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patient-care/cord-blood/{id}/void", new ReasonRequestVm(reason), ct);
    public Task<ApiResult<List<GenotypeReportDto>>> GetGenotypesAsync(long patientId, CancellationToken ct = default) => SendAsync<List<GenotypeReportDto>>(HttpMethod.Get, $"api/patients/{patientId}/genotypes", ct: ct);
    public Task<ApiResult<object>> AddGenotypeAsync(long patientId, SaveGenotypeRequest r, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patients/{patientId}/genotypes", r, ct);
    public Task<ApiResult<object>> ReviewGenotypeAsync(long id, ReviewGenotypeRequest r, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patient-care/genotypes/{id}/review", r, ct);
    public Task<ApiResult<List<LabValueDto>>> GetLabValuesAsync(long patientId, int days = 90, CancellationToken ct = default) => SendAsync<List<LabValueDto>>(HttpMethod.Get, $"api/patients/{patientId}/lab-values?days={days}", ct: ct);
    public Task<ApiResult<object>> AddLabValueAsync(long patientId, AddLabValueRequest r, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patients/{patientId}/lab-values", r, ct);
    public Task<ApiResult<Dictionary<string, string>>> GetLabCodesAsync(CancellationToken ct = default) => SendAsync<Dictionary<string, string>>(HttpMethod.Get, $"api/patient-care/lab-codes", ct: ct);
    public Task<ApiResult<PlateletSheetDto>> GetPlateletResponsesAsync(long patientId, CancellationToken ct = default) => SendAsync<PlateletSheetDto>(HttpMethod.Get, $"api/patients/{patientId}/platelet-responses", ct: ct);
    public Task<ApiResult<object>> AddPlateletResponseAsync(long patientId, SavePlateletResponseRequest r, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patients/{patientId}/platelet-responses", r, ct);
    public Task<ApiResult<object>> VoidPlateletResponseAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patient-care/platelet-responses/{id}/void", new ReasonRequestVm(reason), ct);
    public Task<ApiResult<List<CarePlanDto>>> GetCarePlansAsync(long patientId, CancellationToken ct = default) => SendAsync<List<CarePlanDto>>(HttpMethod.Get, $"api/patients/{patientId}/care-plans", ct: ct);
    public Task<ApiResult<List<CarePlanDto>>> GetDueCarePlansAsync(int days, CancellationToken ct = default) => SendAsync<List<CarePlanDto>>(HttpMethod.Get, $"api/patient-care/care-plans?days={days}", ct: ct);
    public Task<ApiResult<object>> SaveCarePlanAsync(long patientId, long? id, SaveCarePlanRequest r, CancellationToken ct = default) => SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, $"api/patients/{patientId}/care-plans{(id is null ? "" : $"/{id}")}", r, ct);
    public Task<ApiResult<object>> CarePlanTransfusedAsync(long id, DateOnly on, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patient-care/care-plans/{id}/transfused", new { On = on }, ct);
    public Task<ApiResult<object>> EndCarePlanAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patient-care/care-plans/{id}/end", new ReasonRequestVm(reason), ct);
    public Task<ApiResult<AdsorptionSheetDto>> GetAdsorptionsAsync(long patientId, CancellationToken ct = default) => SendAsync<AdsorptionSheetDto>(HttpMethod.Get, $"api/patients/{patientId}/adsorptions", ct: ct);
    public Task<ApiResult<object>> SaveAdsorptionAsync(long patientId, long? id, SaveAdsorptionRequest r, CancellationToken ct = default) => SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, $"api/patients/{patientId}/adsorptions{(id is null ? "" : $"/{id}")}", r, ct);
    public Task<ApiResult<object>> CompleteAdsorptionAsync(long id, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patient-care/adsorptions/{id}/complete", ct: ct);
    public Task<ApiResult<object>> VoidAdsorptionAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/patient-care/adsorptions/{id}/void", new ReasonRequestVm(reason), ct);
    public Task<ApiResult<List<ExpiringSpecimenDto>>> GetExpiringSpecimensAsync(CancellationToken ct = default) => SendAsync<List<ExpiringSpecimenDto>>(HttpMethod.Get, $"api/specimen-follow-up/expiring", ct: ct);
    public Task<ApiResult<List<RecollectionDto>>> GetRecollectionsAsync(CancellationToken ct = default) => SendAsync<List<RecollectionDto>>(HttpMethod.Get, $"api/specimen-follow-up/recollections", ct: ct);
    public Task<ApiResult<object>> RecollectionNotifiedAsync(long id, string person, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/specimen-follow-up/recollections/{id}/notified", new RejectionNotifiedRequest(person), ct);
    public Task<ApiResult<object>> CloseRecollectionAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/specimen-follow-up/recollections/{id}/close", new ReasonRequestVm(reason), ct);
    public Task<ApiResult<RejectionReportDto>> GetSpecimenRejectionsAsync(DateOnly from, DateOnly to, CancellationToken ct = default) => SendAsync<RejectionReportDto>(HttpMethod.Get, $"api/specimen-follow-up/rejections?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", ct: ct);

    // ---- Downtime forms, holds, preparation, ward status, override review ----

    public Task<ApiResult<List<OutageDto>>> GetOutagesAsync(CancellationToken ct = default) => SendAsync<List<OutageDto>>(HttpMethod.Get, "api/downtime/outages", ct: ct);
    public Task<ApiResult<SavedIdVm>> SaveOutageAsync(long? id, OpenOutageRequest req, CancellationToken ct = default) => SendAsync<SavedIdVm>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/downtime/outages" : $"api/downtime/outages/{id}", req, ct);
    public Task<ApiResult<object>> CloseOutageAsync(long id, string? comment, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/downtime/outages/{id}/close", new CloseOutageRequest(comment), ct);
    public Task<ApiResult<List<DowntimeEntryDto>>> GetDowntimeEntriesAsync(long outageId, CancellationToken ct = default) => SendAsync<List<DowntimeEntryDto>>(HttpMethod.Get, $"api/downtime/outages/{outageId}/entries", ct: ct);
    public Task<ApiResult<DowntimeFiledVm>> SaveDowntimeEntryAsync(long outageId, long? id, SaveDowntimeEntryRequest req, CancellationToken ct = default) => SendAsync<DowntimeFiledVm>(id is null ? HttpMethod.Post : HttpMethod.Put, $"api/downtime/outages/{outageId}/entries" + (id is null ? "" : $"/{id}"), req, ct);
    public Task<ApiResult<DowntimeFiledVm>> FileDowntimeEntryAsync(long id, CancellationToken ct = default) => SendAsync<DowntimeFiledVm>(HttpMethod.Post, $"api/downtime/entries/{id}/file", new { }, ct);
    public Task<ApiResult<DowntimeFiledVm>> CheckDowntimeEntryAsync(long id, CancellationToken ct = default) => SendAsync<DowntimeFiledVm>(HttpMethod.Post, $"api/downtime/entries/{id}/check", new { }, ct);
    public Task<ApiResult<DowntimeFiledVm>> SetAsideDowntimeEntryAsync(long id, string reason, CancellationToken ct = default) => SendAsync<DowntimeFiledVm>(HttpMethod.Post, $"api/downtime/entries/{id}/set-aside", new ReasonRequestVm(reason), ct);

    public Task<ApiResult<HoldListDto>> GetHoldsAsync(CancellationToken ct = default) => SendAsync<HoldListDto>(HttpMethod.Get, "api/holds", ct: ct);
    public Task<ApiResult<object>> ExtendHoldAsync(long id, DateTime untilUtc, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/holds/{id}/extend", new ExtendHoldRequest(untilUtc), ct);

    public Task<ApiResult<PreparationBoardDto>> GetPreparationAsync(CancellationToken ct = default) => SendAsync<PreparationBoardDto>(HttpMethod.Get, "api/preparation", ct: ct);
    public Task<ApiResult<object>> RequestPreparationAsync(RequestPreparationRequest req, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, "api/preparation", req, ct);
    public Task<ApiResult<object>> StartPreparationAsync(long id, int minutes, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/preparation/{id}/start", new StartPreparationRequest(minutes), ct);
    public Task<ApiResult<object>> CancelPreparationAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/preparation/{id}/cancel", new ReasonRequestVm(reason), ct);

    public Task<ApiResult<WardStatusDto>> GetWardStatusAsync(string? location, string? mrn, CancellationToken ct = default) => SendAsync<WardStatusDto>(HttpMethod.Get, $"api/ward-status?location={Uri.EscapeDataString(location ?? "")}&mrn={Uri.EscapeDataString(mrn ?? "")}", ct: ct);

    public Task<ApiResult<List<OverrideReviewRowDto>>> GetOverrideReviewsAsync(bool reviewed, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) => SendAsync<List<OverrideReviewRowDto>>(HttpMethod.Get, $"api/override-reviews?reviewed={(reviewed ? "true" : "false")}&from={fromUtc:yyyy-MM-ddTHH:mm:ss}Z&to={toUtc:yyyy-MM-ddTHH:mm:ss}Z", ct: ct);
    public Task<ApiResult<List<string>>> ReviewOverridesAsync(ReviewOverridesRequest req, CancellationToken ct = default) => SendAsync<List<string>>(HttpMethod.Post, "api/override-reviews", req, ct);

    public Task<ApiResult<List<PrintManyRowVm>>> PrintManyAsync(PrintJobType type, IReadOnlyList<string> items, LabelFormat format, CancellationToken ct = default) => SendAsync<List<PrintManyRowVm>>(HttpMethod.Post, "api/print/many", new { JobType = type, Items = items, Format = format }, ct);
    public Task<ApiResult<byte[]>> GetManyLabelsPdfAsync(IReadOnlyList<long> ids, CancellationToken ct = default) => SendForFileAsync(HttpMethod.Post, "api/print/many/pdf", ct, ids);

    public Task<ApiResult<List<ShelfDto>>> GetShelvesAsync(CancellationToken ct = default) => SendAsync<List<ShelfDto>>(HttpMethod.Get, "api/shelves", ct: ct);

    public Task<ApiResult<object>> SaveShelfAsync(long? id, SaveShelfRequest request, CancellationToken ct = default) => SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/shelves" : $"api/shelves/{id}", request, ct: ct);

    public Task<ApiResult<PutAwayDto>> PutAwayAsync(long shelfId, string unit, CancellationToken ct = default) => SendAsync<PutAwayDto>(HttpMethod.Post, $"api/shelves/{shelfId}/units", new PutAwayRequest(unit), ct: ct);

    public Task<ApiResult<byte[]>> GetShelfLabelsAsync(IReadOnlyList<long> ids, CancellationToken ct = default) => SendForFileAsync(HttpMethod.Post, "api/shelves/labels", ct, ids);

    public Task<ApiResult<List<ShortDatedUnitDto>>> GetShortDatedAsync(int days, CancellationToken ct = default) => SendAsync<List<ShortDatedUnitDto>>(HttpMethod.Get, $"api/short-dated?days={days}", ct: ct);

    public Task<ApiResult<int>> OfferUnitsAsync(OfferUnitsRequest request, CancellationToken ct = default) => SendAsync<int>(HttpMethod.Post, "api/short-dated/offers", request, ct: ct);

    public Task<ApiResult<object>> AnswerOfferAsync(long id, AnswerOfferRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/short-dated/offers/{id}/answer", request, ct: ct);

    public Task<ApiResult<object>> ShipOfferAsync(long id, long? locationId, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/short-dated/offers/{id}/ship", new ShipOfferRequest(locationId), ct: ct);

    public Task<ApiResult<DiscrepancyBoardDto>> GetDiscrepanciesAsync(CancellationToken ct = default) => SendAsync<DiscrepancyBoardDto>(HttpMethod.Get, "api/delivery-discrepancies", ct: ct);

    public Task<ApiResult<List<SupplierScoreDto>>> GetSupplierScorecardAsync(DateOnly from, DateOnly to, CancellationToken ct = default) => SendAsync<List<SupplierScoreDto>>(HttpMethod.Get, $"api/delivery-discrepancies/scorecard?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", ct: ct);

    public Task<ApiResult<object>> RecordDiscrepancyAsync(RecordDiscrepancyRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, "api/delivery-discrepancies", request, ct: ct);

    public Task<ApiResult<object>> ClaimCreditAsync(long id, ClaimCreditRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/delivery-discrepancies/{id}/claim", request, ct: ct);

    public Task<ApiResult<object>> SettleClaimAsync(long id, SettleClaimRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/delivery-discrepancies/{id}/settle", request, ct: ct);

    public Task<ApiResult<List<StandingOrderDto>>> GetStandingOrdersAsync(CancellationToken ct = default) => SendAsync<List<StandingOrderDto>>(HttpMethod.Get, "api/standing-orders", ct: ct);

    public Task<ApiResult<object>> SaveStandingOrderAsync(long? id, SaveStandingOrderRequest request, CancellationToken ct = default) => SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/standing-orders" : $"api/standing-orders/{id}", request, ct: ct);

    public Task<ApiResult<List<ProductCostDto>>> GetProductCostsAsync(CancellationToken ct = default) => SendAsync<List<ProductCostDto>>(HttpMethod.Get, "api/product-costs", ct: ct);

    public Task<ApiResult<CostReportDto>> GetCostReportAsync(DateOnly from, DateOnly to, CancellationToken ct = default) => SendAsync<CostReportDto>(HttpMethod.Get, $"api/product-costs/report?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", ct: ct);

    public Task<ApiResult<object>> AddProductCostAsync(SaveProductCostRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, "api/product-costs", request, ct: ct);

    public Task<ApiResult<object>> VoidProductCostAsync(long id, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/product-costs/{id}/void", null, ct: ct);

    public Task<ApiResult<List<SupplyItemDto>>> GetSuppliesAsync(CancellationToken ct = default) => SendAsync<List<SupplyItemDto>>(HttpMethod.Get, "api/supplies", ct: ct);

    public Task<ApiResult<List<SupplyMoveDto>>> GetSupplyMovesAsync(long lotId, CancellationToken ct = default) => SendAsync<List<SupplyMoveDto>>(HttpMethod.Get, $"api/supplies/lots/{lotId}/moves", ct: ct);

    public Task<ApiResult<object>> SaveSupplyAsync(long? id, SaveSupplyItemRequest request, CancellationToken ct = default) => SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/supplies" : $"api/supplies/{id}", request, ct: ct);

    public Task<ApiResult<object>> ReceiveSupplyAsync(long id, ReceiveSupplyRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/supplies/{id}/lots", request, ct: ct);

    public Task<ApiResult<object>> MoveSupplyAsync(long lotId, MoveSupplyRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/supplies/lots/{lotId}/moves", request, ct: ct);

    public Task<ApiResult<object>> HoldSupplyAsync(long lotId, string? reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/supplies/lots/{lotId}/hold", new ReasonRequestVm(reason ?? ""), ct: ct);

    public Task<ApiResult<List<TemperatureImportDto>>> GetTemperatureImportsAsync(CancellationToken ct = default) => SendAsync<List<TemperatureImportDto>>(HttpMethod.Get, "api/temperature-files", ct: ct);

    public Task<ApiResult<TemperatureFilePreviewDto>> PreviewTemperatureFileAsync(TemperatureFileRequest request, CancellationToken ct = default) => SendAsync<TemperatureFilePreviewDto>(HttpMethod.Post, "api/temperature-files/preview", request, ct: ct);

    public Task<ApiResult<TemperatureImportDto>> ImportTemperatureFileAsync(TemperatureFileRequest request, CancellationToken ct = default) => SendAsync<TemperatureImportDto>(HttpMethod.Post, "api/temperature-files", request, ct: ct);

    public Task<ApiResult<List<RunDto>>> GetRunsAsync(DateOnly from, DateOnly to, CancellationToken ct = default) => SendAsync<List<RunDto>>(HttpMethod.Get, $"api/modification-runs?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", ct: ct);

    public Task<ApiResult<RunDto>> RecordRunAsync(RecordRunRequest request, CancellationToken ct = default) => SendAsync<RunDto>(HttpMethod.Post, "api/modification-runs", request, ct: ct);

    public Task<ApiResult<List<ProcedureDto>>> GetProceduresAsync(bool manage, CancellationToken ct = default) => SendAsync<List<ProcedureDto>>(HttpMethod.Get, manage ? "api/procedures/all" : "api/procedures", ct: ct);

    public Task<ApiResult<object>> SaveProcedureAsync(long? id, SaveProcedureRequest request, CancellationToken ct = default) => SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/procedures" : $"api/procedures/{id}", request, ct: ct);

    public Task<ApiResult<object>> AddProcedureVersionAsync(long id, string label, string change, string fileName, byte[] content, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/procedures/{id}/versions?label={Uri.EscapeDataString(label)}&change={Uri.EscapeDataString(change)}&fileName={Uri.EscapeDataString(fileName)}", new ByteArrayContent(content), ct: ct);

    public Task<ApiResult<object>> ApproveProcedureAsync(long id, ApproveProcedureRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/procedures/versions/{id}/approve", request, ct: ct);

    public Task<ApiResult<object>> SignProcedureAsync(long id, SignProcedureRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/procedures/versions/{id}/sign", request, ct: ct);

    public Task<ApiResult<object>> WithdrawProcedureAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/procedures/versions/{id}/withdraw", new ReasonRequestVm(reason), ct: ct);

    public Task<ApiResult<object>> ReviewProcedureAsync(long id, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/procedures/versions/{id}/review", null, ct: ct);

    public Task<ApiResult<List<SurveyDto>>> GetSurveysAsync(CancellationToken ct = default) => SendAsync<List<SurveyDto>>(HttpMethod.Get, "api/proficiency", ct: ct);

    public Task<ApiResult<object>> SaveSurveyAsync(long? id, SaveSurveyRequest request, CancellationToken ct = default) => SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/proficiency" : $"api/proficiency/{id}", request, ct: ct);

    public Task<ApiResult<object>> SaveProficiencyResultAsync(long surveyId, long? id, SaveProficiencyResultRequest request, CancellationToken ct = default) =>
        SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? $"api/proficiency/{surveyId}/results" : $"api/proficiency/{surveyId}/results/{id}", request, ct: ct);

    public Task<ApiResult<object>> SubmitSurveyAsync(long id, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/proficiency/{id}/submit", null, ct: ct);

    public Task<ApiResult<object>> EvaluateSurveyAsync(long id, EvaluateSurveyRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/proficiency/{id}/evaluate", request, ct: ct);

    public Task<ApiResult<InspectionBoardDto>> GetInspectionsAsync(CancellationToken ct = default) => SendAsync<InspectionBoardDto>(HttpMethod.Get, "api/inspections", ct: ct);

    public Task<ApiResult<object>> SaveInspectionFormAsync(long? id, SaveInspectionFormRequest request, CancellationToken ct = default) => SendAsync<object>(id is null ? HttpMethod.Post : HttpMethod.Put, id is null ? "api/inspections/forms" : $"api/inspections/forms/{id}", request, ct: ct);

    public Task<ApiResult<object>> StartInspectionAsync(long formId, StartInspectionRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/inspections/forms/{formId}/start", request, ct: ct);

    public Task<ApiResult<object>> AnswerInspectionAsync(long answerId, SaveInspectionAnswerRequest request, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Put, $"api/inspections/answers/{answerId}", request, ct: ct);

    public Task<ApiResult<object>> FinishInspectionAsync(long id, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/inspections/{id}/finish", null, ct: ct);

    public Task<ApiResult<object>> CancelInspectionAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/inspections/{id}/cancel", new ReasonRequestVm(reason), ct: ct);

    public Task<ApiResult<List<TransfusionUseGroupDto>>> GetTransfusionUseAsync(DateOnly from, DateOnly to, TransfusionGrouping by, CancellationToken ct = default) => SendAsync<List<TransfusionUseGroupDto>>(HttpMethod.Get, $"api/transfusion-use?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&by={(int)by}", ct: ct);

    public Task<ApiResult<byte[]>> PrintTransfusionUseAsync(DateOnly from, DateOnly to, TransfusionGrouping by, string name, CancellationToken ct = default) =>
        SendForFileAsync(HttpMethod.Get, $"api/transfusion-use/pdf?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&by={(int)by}&name={Uri.EscapeDataString(name)}", ct);

    public Task<ApiResult<WorkloadDto>> GetWorkloadAsync(DateOnly from, DateOnly to, CancellationToken ct = default) => SendAsync<WorkloadDto>(HttpMethod.Get, $"api/workload?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", ct: ct);

    // ---- Governance ----
    public Task<ApiResult<HeldChangesVm>> GetHeldChangesAsync(bool decided, CancellationToken ct = default) => SendAsync<HeldChangesVm>(HttpMethod.Get, $"api/admin/held-changes?decided={(decided ? "true" : "false")}", ct: ct);

    public Task<ApiResult<object>> ApproveChangeAsync(long id, string password, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/admin/held-changes/{id}/approve", new { password }, ct);

    public Task<ApiResult<object>> CloseChangeAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/admin/held-changes/{id}/close", new { reason }, ct);

    public Task<ApiResult<byte[]>> ExportSettingsAsync(CancellationToken ct = default) => SendForFileAsync(HttpMethod.Get, "api/admin/config-transfer/export", ct);

    public Task<ApiResult<TransferComparisonVm>> CompareSettingsAsync(string file, CancellationToken ct = default) => SendAsync<TransferComparisonVm>(HttpMethod.Post, "api/admin/config-transfer/compare", new { file }, ct);

    public Task<ApiResult<object>> ImportSettingsAsync(string file, string reason, IReadOnlyCollection<string> only, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, "api/admin/config-transfer/import", new { file, reason, only }, ct);

    public Task<ApiResult<List<SetupStepVm>>> GetSetupAsync(CancellationToken ct = default) => SendAsync<List<SetupStepVm>>(HttpMethod.Get, "api/admin/setup", ct: ct);

    public Task<ApiResult<object>> AnswerSetupAsync(string key, SetupAnswer answer, string? note, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Put, $"api/admin/setup/{key}", new { answer, note }, ct);

    public Task<ApiResult<object>> ClearSetupAsync(string key, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/admin/setup/{key}/clear", ct: ct);

    public Task<ApiResult<ChartAccessReportDto>> GetChartAccessAsync(DateOnly from, DateOnly through, string? mrn, string? userName, CancellationToken ct = default) => SendAsync<ChartAccessReportDto>(HttpMethod.Post, "api/chart-access/search", new { from, through, mrn, userName }, ct);

    public Task<ApiResult<byte[]>> PrintChartAccessAsync(DateOnly from, DateOnly through, string? mrn, string? userName, CancellationToken ct = default) => SendForFileAsync(HttpMethod.Post, "api/chart-access/pdf", ct, new { from, through, mrn, userName });

    public Task<ApiResult<AccessReviewBoardDto>> GetAccessReviewsAsync(CancellationToken ct = default) => SendAsync<AccessReviewBoardDto>(HttpMethod.Get, "api/admin/access-reviews", ct: ct);

    public Task<ApiResult<object>> StartAccessReviewAsync(CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, "api/admin/access-reviews", ct: ct);

    public Task<ApiResult<object>> DecideAccessAsync(long itemId, AccountDecision decision, string? note, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Put, $"api/admin/access-reviews/items/{itemId}", new DecideAccessRequest(decision, note), ct);

    public Task<ApiResult<object>> FinishAccessReviewAsync(long id, string password, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/admin/access-reviews/{id}/finish", new { password }, ct);

    public Task<ApiResult<object>> CancelAccessReviewAsync(long id, string reason, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, $"api/admin/access-reviews/{id}/cancel", new { reason }, ct);

    public Task<ApiResult<NewAccessKeyDto>> ReplaceAccessKeyAsync(long id, ReplaceAccessKeyRequest request, CancellationToken ct = default) => SendAsync<NewAccessKeyDto>(HttpMethod.Post, $"api/admin/access-keys/{id}/replace", request, ct);

    public Task<ApiResult<List<RestoreTestVm>>> GetRestoreTestsAsync(CancellationToken ct = default) => SendAsync<List<RestoreTestVm>>(HttpMethod.Get, "api/admin/backups/restore-tests", ct: ct);

    public Task<ApiResult<RestoreTestVm>> RunRestoreTestAsync(CancellationToken ct = default) => SendAsync<RestoreTestVm>(HttpMethod.Post, "api/admin/backups/restore-tests", ct: ct);

    public Task<ApiResult<EnvironmentVm>> GetEnvironmentAsync(CancellationToken ct = default) => SendAsync<EnvironmentVm>(HttpMethod.Get, "api/environment", ct: ct);

    public Task<ApiResult<object>> LockScreenAsync(CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, "api/auth/lock", ct: ct);

    public Task<ApiResult<object>> UnlockScreenAsync(string password, CancellationToken ct = default) => SendAsync<object>(HttpMethod.Post, "api/auth/unlock", new { password }, ct);

    public Task<ApiResult<Hl7TrialVm>> TryHl7Async(string message, long? endpointId, CancellationToken ct = default) => SendAsync<Hl7TrialVm>(HttpMethod.Post, "api/hl7/test", new { message, endpointId }, ct);

    public Task<ApiResult<List<NamedIdVm>>> GetHl7TestConnectionsAsync(CancellationToken ct = default) => SendAsync<List<NamedIdVm>>(HttpMethod.Get, "api/hl7/test/connections", ct: ct);

    private async Task<ApiResult<byte[]>> SendForFileAsync(HttpMethod method, string path, CancellationToken ct, object? body = null)
    {
        try
        {
            using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body) };
            using var response = await _http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                return ApiResult<byte[]>.Ok(await response.Content.ReadAsByteArrayAsync(ct));
            }

            var error = await response.Content.ReadAsStringAsync(ct);
            try
            {
                using var json = System.Text.Json.JsonDocument.Parse(error);
                if (json.RootElement.TryGetProperty("error", out var text)) error = text.GetString() ?? error;
            }
            catch (System.Text.Json.JsonException)
            {
                // Not JSON: show what the server sent.
            }

            return ApiResult<byte[]>.Fail(string.IsNullOrWhiteSpace(error) ? "The file is not available." : error, (int)response.StatusCode);
        }
        catch (HttpRequestException ex)
        {
            return ApiResult<byte[]>.Fail($"Could not reach the API: {ex.Message}", 0);
        }
    }

    public Task<ApiResult<PatientDto>> UnmergePatientAsync(long duplicateId, UnmergePatientRequest req, CancellationToken ct = default) =>
        SendAsync<PatientDto>(HttpMethod.Post, $"api/patients/{duplicateId}/unmerge", req, ct);

    // ---- Patient workspace ----
    public Task<ApiResult<List<EncounterDto>>> GetPatientEncountersAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<EncounterDto>>(HttpMethod.Get, $"api/patients/{patientId}/encounters", ct: ct);

    public Task<ApiResult<List<PatientOrderDto>>> GetPatientOrdersAsync(
        long patientId,
        long? encounterId = null,
        string? category = null,
        bool? activeOnly = null,
        string? q = null,
        CancellationToken ct = default)
    {
        var query = new List<string>();
        if (encounterId.HasValue) query.Add($"encounterId={encounterId}");
        if (!string.IsNullOrWhiteSpace(category)) query.Add($"category={Uri.EscapeDataString(category)}");
        if (activeOnly.HasValue) query.Add($"activeOnly={activeOnly.Value.ToString().ToLowerInvariant()}");
        if (!string.IsNullOrWhiteSpace(q)) query.Add($"q={Uri.EscapeDataString(q)}");
        var qs = query.Count > 0 ? "?" + string.Join("&", query) : string.Empty;
        return SendAsync<List<PatientOrderDto>>(HttpMethod.Get, $"api/patients/{patientId}/orders{qs}", ct: ct);
    }

    public Task<ApiResult<List<PatientProductHistoryRowDto>>> GetPatientProductHistoryAsync(
        long patientId,
        long? encounterId = null,
        CancellationToken ct = default)
    {
        var qs = encounterId.HasValue ? $"?encounterId={encounterId}" : string.Empty;
        return SendAsync<List<PatientProductHistoryRowDto>>(HttpMethod.Get, $"api/patients/{patientId}/product-history{qs}", ct: ct);
    }

    public Task<ApiResult<List<PatientTestHistoryRowDto>>> GetPatientTestHistoryAsync(
        long patientId,
        CancellationToken ct = default) =>
        SendAsync<List<PatientTestHistoryRowDto>>(HttpMethod.Get, $"api/patients/{patientId}/test-history", ct: ct);

    public Task<ApiResult<List<PatientAllocationRowDto>>> GetPatientAllocationsAsync(
        long patientId,
        bool includeIssuedTransfused = false,
        CancellationToken ct = default) =>
        SendAsync<List<PatientAllocationRowDto>>(
            HttpMethod.Get,
            $"api/patients/{patientId}/allocations{(includeIssuedTransfused ? "?includeIssuedTransfused=true" : string.Empty)}",
            ct: ct);

    public Task<ApiResult<List<AllocatableOrderDto>>> GetPatientAllocatableOrdersAsync(
        long patientId,
        long productTypeId,
        CancellationToken ct = default) =>
        SendAsync<List<AllocatableOrderDto>>(
            HttpMethod.Get,
            $"api/patients/{patientId}/allocatable-orders?productTypeId={productTypeId}",
            ct: ct);

    public Task<ApiResult<List<AllocatableOrderDto>>> GetUnitAllocatableOrdersAsync(
        long unitId,
        CancellationToken ct = default) =>
        SendAsync<List<AllocatableOrderDto>>(
            HttpMethod.Get,
            $"api/inventory/units/{unitId}/allocatable-orders",
            ct: ct);

    public Task<ApiResult<ElectronicCrossmatchEligibilityDto>> GetPatientElectronicCrossmatchEligibilityAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<ElectronicCrossmatchEligibilityDto>(HttpMethod.Get, $"api/patients/{patientId}/electronic-crossmatch-eligibility", ct: ct);

    public Task<ApiResult<List<CompatibleUnitDto>>> GetPatientCompatibleUnitsAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<CompatibleUnitDto>>(HttpMethod.Get, $"api/patients/{patientId}/compatible-units", ct: ct);

    public Task<ApiResult<List<CrossmatchTestOptionDto>>> GetPatientCrossmatchTestsAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<CrossmatchTestOptionDto>>(HttpMethod.Get, $"api/patients/{patientId}/crossmatch-tests", ct: ct);

    public Task<ApiResult<UnitAntigenTypingSessionDto>> StartUnitAntigenTypingAsync(
        long patientId,
        long allocationId,
        CancellationToken ct = default) =>
        SendAsync<UnitAntigenTypingSessionDto>(
            HttpMethod.Post,
            $"api/patients/{patientId}/allocations/{allocationId}/unit-antigen-typing",
            ct: ct);

    public Task<ApiResult<AllocatePatientUnitResultDto>> AllocatePatientUnitAsync(
        long patientId,
        AllocatePatientUnitRequest req,
        CancellationToken ct = default) =>
        SendAsync<AllocatePatientUnitResultDto>(HttpMethod.Post, $"api/patients/{patientId}/allocations", req, ct);

    public Task<ApiResult<AutoThawResultDto>> ApplyAutoThawAsync(
        long patientId,
        long allocationId,
        DateTime thawUtc,
        CancellationToken ct = default) =>
        SendAsync<AutoThawResultDto>(
            HttpMethod.Post,
            $"api/patients/{patientId}/allocations/{allocationId}/auto-thaw",
            new ApplyAutoThawRequest(thawUtc),
            ct);

    public Task<ApiResult<ManualCrossmatchLineDto>> EnsureManualCrossmatchLineAsync(
        long patientId,
        long allocationId,
        string testCode,
        CancellationToken ct = default) =>
        SendAsync<ManualCrossmatchLineDto>(
            HttpMethod.Post,
            $"api/patients/{patientId}/allocations/{allocationId}/crossmatch-line",
            new EnsureManualCrossmatchLineRequest(testCode),
            ct);

    public Task<ApiResult<object>> DeclineAutoThawAsync(
        long patientId,
        long allocationId,
        CancellationToken ct = default) =>
        SendAsync<object>(
            HttpMethod.Post,
            $"api/patients/{patientId}/allocations/{allocationId}/auto-thaw/decline",
            ct: ct);

    public Task<ApiResult<EncounterDto>> CreatePatientEncounterAsync(long patientId, CreateEncounterRequest req, CancellationToken ct = default) =>
        SendAsync<EncounterDto>(HttpMethod.Post, $"api/patients/{patientId}/encounters", req, ct);

    public Task<ApiResult<object>> CreatePatientOrderAsync(long patientId, CreateOrderRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/patients/{patientId}/orders", req, ct);

    public Task<ApiResult<OrderActionDto>> AddPatientOrderActionAsync(
        long patientId,
        long orderId,
        AddOrderActionRequest req,
        CancellationToken ct = default) =>
        SendAsync<OrderActionDto>(HttpMethod.Post, $"api/patients/{patientId}/orders/{orderId}/actions", req, ct);

    public Task<ApiResult<object>> RemovePatientOrderActionAsync(
        long patientId,
        long orderId,
        long orderActionId,
        CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Delete, $"api/patients/{patientId}/orders/{orderId}/actions/{orderActionId}", ct: ct);

    public Task<ApiResult<object>> UpdatePatientOrderAsync(long patientId, long orderId, UpdateOrderRequest req, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Put, $"api/patients/{patientId}/orders/{orderId}", req, ct);

    public Task<ApiResult<object>> CancelPatientOrderAsync(
        long patientId, long orderId, string reasonCode, CancellationToken ct = default) =>
        SendAsync<object>(
            HttpMethod.Post,
            $"api/patients/{patientId}/orders/{orderId}/cancel",
            new CancelOrderRequest(reasonCode),
            ct);

    public Task<ApiResult<List<OrderCancellationReasonRefDto>>> GetOrderCancellationReasonsAsync(CancellationToken ct = default) =>
        SendAsync<List<OrderCancellationReasonRefDto>>(HttpMethod.Get, "api/reference/order-cancellation-reasons", ct: ct);

    public Task<ApiResult<OrderLineDto>> UpdatePatientOrderLineCommentAsync(
        long patientId,
        long orderId,
        long lineId,
        UpdateOrderLineCommentRequest req,
        CancellationToken ct = default) =>
        SendAsync<OrderLineDto>(HttpMethod.Put, $"api/patients/{patientId}/orders/{orderId}/lines/{lineId}/comment", req, ct);

    public Task<ApiResult<PatientOrderDto>> LinkPatientOrderSpecimenAsync(
        long patientId,
        long orderId,
        LinkOrderSpecimenRequest req,
        CancellationToken ct = default) =>
        SendAsync<PatientOrderDto>(HttpMethod.Put, $"api/patients/{patientId}/orders/{orderId}/specimen", req, ct);

    // ---- Specimens ----
    public Task<ApiResult<SpecimenDto>> AccessionSpecimenAsync(AccessionSpecimenRequest req, CancellationToken ct = default) =>
        SendAsync<SpecimenDto>(HttpMethod.Post, "api/specimens", req, ct);

    public Task<ApiResult<SpecimenDto>> UpdateSpecimenAsync(long id, UpdateSpecimenRequest req, CancellationToken ct = default) =>
        SendAsync<SpecimenDto>(HttpMethod.Put, $"api/specimens/{id}", req, ct);

    public Task<ApiResult<SpecimenDto>> RelabelSpecimenAsync(long id, RelabelSpecimenRequest req, CancellationToken ct = default) =>
        SendAsync<SpecimenDto>(HttpMethod.Post, $"api/specimens/{id}/relabel", req, ct);

    public Task<ApiResult<SpecimenDto>> GetSpecimenAsync(long id, CancellationToken ct = default) =>
        SendAsync<SpecimenDto>(HttpMethod.Get, $"api/specimens/{id}", ct: ct);

    public Task<ApiResult<SpecimenDto>> GetSpecimenByAccessionAsync(string accessionNumber, CancellationToken ct = default) =>
        SendAsync<SpecimenDto>(HttpMethod.Get, $"api/specimens/by-accession/{Uri.EscapeDataString(accessionNumber.Trim())}", ct: ct);

    public Task<ApiResult<SpecimenDto>> RejectSpecimenAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<SpecimenDto>(HttpMethod.Post, $"api/specimens/{id}/reject", new ReasonRequestVm(reason), ct);

    public Task<ApiResult<List<PendingSpecimenWorkItemDto>>> GetPendingSpecimensAsync(CancellationToken ct = default) =>
        SendAsync<List<PendingSpecimenWorkItemDto>>(HttpMethod.Get, "api/specimens/pending", ct: ct);

    public Task<ApiResult<SpecimenDto>> ReceiveSpecimenAsync(long id, CancellationToken ct = default) =>
        SendAsync<SpecimenDto>(HttpMethod.Post, $"api/specimens/{id}/receive", ct: ct);

    public Task<ApiResult<SpecimenDto>> AcceptSpecimenAsync(long id, CancellationToken ct = default) =>
        SendAsync<SpecimenDto>(HttpMethod.Post, $"api/specimens/{id}/accept", ct: ct);

    public Task<ApiResult<List<SpecimenDto>>> GetPatientSpecimensAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<SpecimenDto>>(HttpMethod.Get, $"api/patients/{patientId}/specimens", ct: ct);

    // ---- Results ----
    public Task<ApiResult<TestResultDto>> EnterResultAsync(EnterResultRequest req, CancellationToken ct = default) =>
        SendAsync<TestResultDto>(HttpMethod.Post, "api/results", req, ct);

    public Task<ApiResult<TestResultDto>> EnterAboRhAsync(EnterAboRhRequest req, CancellationToken ct = default) =>
        SendAsync<TestResultDto>(HttpMethod.Post, "api/results/abo-rh", req, ct);

    public Task<ApiResult<TestResultDto>> VerifyResultAsync(long id, VerifyResultRequest? req = null, long? signatureId = null, CancellationToken ct = default)
    {
        var headers = signatureId is not null
            ? new Dictionary<string, string> { ["X-Esignature-Id"] = signatureId.Value.ToString() }
            : null;
        return SendAsync<TestResultDto>(HttpMethod.Post, $"api/results/{id}/verify", req ?? new VerifyResultRequest(), ct, headers);
    }

    public Task<ApiResult<TestResultDto>> CorrectResultAsync(long id, CorrectResultRequest req, CancellationToken ct = default) =>
        SendAsync<TestResultDto>(HttpMethod.Post, $"api/results/{id}/correct", req, ct);

    public Task<ApiResult<TestResultDto>> SubmitResultForVerificationAsync(long id, CancellationToken ct = default) =>
        SendAsync<TestResultDto>(HttpMethod.Post, $"api/results/{id}/submit-for-verification", ct: ct);

    public Task<ApiResult<TestResultDto>> InvalidateResultAsync(long id, InvalidateResultRequest req, CancellationToken ct = default) =>
        SendAsync<TestResultDto>(HttpMethod.Post, $"api/results/{id}/invalidate", req, ct);

    public Task<ApiResult<List<TestResultDto>>> GetSpecimenResultsAsync(long specimenId, CancellationToken ct = default) =>
        SendAsync<List<TestResultDto>>(HttpMethod.Get, $"api/specimens/{specimenId}/results", ct: ct);

    public Task<ApiResult<TestResultDto>> SaveTestResultAsync(SaveTestResultRequest req, long? signatureId = null, CancellationToken ct = default)
    {
        var headers = signatureId is not null
            ? new Dictionary<string, string> { ["X-Esignature-Id"] = signatureId.Value.ToString() }
            : null;
        return SendAsync<TestResultDto>(HttpMethod.Post, "api/results/save", req, ct, headers);
    }

    public Task<ApiResult<List<TestWorkItemDto>>> GetPatientTestWorklistAsync(
        long patientId,
        string status = "pending",
        string? q = null,
        CancellationToken ct = default)
    {
        var query = new List<string> { $"status={Uri.EscapeDataString(status)}" };
        if (!string.IsNullOrWhiteSpace(q)) query.Add($"q={Uri.EscapeDataString(q)}");
        return SendAsync<List<TestWorkItemDto>>(HttpMethod.Get, $"api/patients/{patientId}/test-worklist?{string.Join("&", query)}", ct: ct);
    }

    public Task<ApiResult<List<TestWorkItemDto>>> GetPendingTestWorklistAsync(CancellationToken ct = default) =>
        SendAsync<List<TestWorkItemDto>>(HttpMethod.Get, "api/test-worklist/pending", ct: ct);

    public Task<ApiResult<List<TestWorkItemDto>>> GetSpecimenTestWorklistAsync(
        long specimenId,
        string status = "all",
        CancellationToken ct = default) =>
        SendAsync<List<TestWorkItemDto>>(HttpMethod.Get, $"api/specimens/{specimenId}/test-worklist?status={Uri.EscapeDataString(status)}", ct: ct);

    // ---- Immunohematology ----
    public Task<ApiResult<BloodTypeDto>> GetCurrentBloodTypeAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<BloodTypeDto>(HttpMethod.Get, $"api/patients/{patientId}/blood-type", ct: ct);

    public Task<ApiResult<List<BloodTypeDto>>> GetBloodTypeHistoryAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<BloodTypeDto>>(HttpMethod.Get, $"api/patients/{patientId}/blood-type/history", ct: ct);

    public Task<ApiResult<BloodTypeDto>> RecordBloodTypeAsync(long patientId, RecordBloodTypeRequest req, CancellationToken ct = default) =>
        SendAsync<BloodTypeDto>(HttpMethod.Post, $"api/patients/{patientId}/blood-type", req, ct);

    public Task<ApiResult<List<AntibodyDto>>> GetActiveAntibodiesAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<AntibodyDto>>(HttpMethod.Get, $"api/patients/{patientId}/antibodies", ct: ct);

    public Task<ApiResult<List<AntibodyDto>>> GetAntibodyHistoryAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<AntibodyDto>>(HttpMethod.Get, $"api/patients/{patientId}/antibodies/history", ct: ct);

    public Task<ApiResult<AntibodyDto>> AddAntibodyAsync(long patientId, AddAntibodyRequest req, CancellationToken ct = default) =>
        SendAsync<AntibodyDto>(HttpMethod.Post, $"api/patients/{patientId}/antibodies", req, ct);

    public Task<ApiResult<AntibodyDto>> DeactivateAntibodyAsync(long antibodyId, string reason, CancellationToken ct = default) =>
        SendAsync<AntibodyDto>(HttpMethod.Post, $"api/antibodies/{antibodyId}/deactivate", new ReasonRequestVm(reason), ct);

    public Task<ApiResult<List<DatElutionWorkupDto>>> GetDatElutionWorkupsAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<DatElutionWorkupDto>>(HttpMethod.Get, $"api/patients/{patientId}/dat-elution", ct: ct);

    public Task<ApiResult<DatElutionWorkupDto>> CreateDatElutionWorkupAsync(
        long patientId, CreateDatElutionWorkupRequest req, CancellationToken ct = default) =>
        SendAsync<DatElutionWorkupDto>(HttpMethod.Post, $"api/patients/{patientId}/dat-elution", req, ct);

    public Task<ApiResult<DatElutionWorkupDto>> UpdateDatElutionWorkupAsync(
        long id, UpdateDatElutionWorkupRequest req, CancellationToken ct = default) =>
        SendAsync<DatElutionWorkupDto>(HttpMethod.Put, $"api/dat-elution/{id}", req, ct);

    public Task<ApiResult<DatElutionWorkupDto>> CompleteDatElutionWorkupAsync(long id, CancellationToken ct = default) =>
        SendAsync<DatElutionWorkupDto>(HttpMethod.Post, $"api/dat-elution/{id}/complete", ct: ct);

    public Task<ApiResult<DatElutionWorkupDto>> VoidDatElutionWorkupAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<DatElutionWorkupDto>(HttpMethod.Post, $"api/dat-elution/{id}/void", new VoidDatElutionWorkupRequest(reason), ct);

    public Task<ApiResult<List<AntigenProfileDto>>> GetAntigenProfilesAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<AntigenProfileDto>>(HttpMethod.Get, $"api/patients/{patientId}/antigen-profiles", ct: ct);

    public Task<ApiResult<AntigenProfileDto>> SaveAntigenProfileAsync(long patientId, SaveAntigenProfileRequest req, CancellationToken ct = default) =>
        SendAsync<AntigenProfileDto>(HttpMethod.Post, $"api/patients/{patientId}/antigen-profiles", req, ct);

    public Task<ApiResult<List<AntibodyPanelLotListItemDto>>> GetAntibodyIdLotsAsync(bool includeExpired = false, CancellationToken ct = default) =>
        SendAsync<List<AntibodyPanelLotListItemDto>>(HttpMethod.Get, $"api/antibody-id/lots?includeExpired={includeExpired.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<List<AntibodyIdWorkupListItemDto>>> GetOpenAntibodyIdWorkupsAsync(CancellationToken ct = default) =>
        SendAsync<List<AntibodyIdWorkupListItemDto>>(HttpMethod.Get, "api/antibody-id", ct: ct);

    public Task<ApiResult<AntibodyIdOpenWorklistSummaryDto>> GetOpenAntibodyIdSummaryAsync(CancellationToken ct = default) =>
        SendAsync<AntibodyIdOpenWorklistSummaryDto>(HttpMethod.Get, "api/antibody-id/summary", ct: ct);

    public Task<ApiResult<List<AntibodyIdWorkupListItemDto>>> GetAntibodyIdWorkupsAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<AntibodyIdWorkupListItemDto>>(HttpMethod.Get, $"api/patients/{patientId}/antibody-id", ct: ct);

    public Task<ApiResult<AntibodyIdWorkupDetailDto>> CreateAntibodyIdWorkupAsync(long patientId, CreateAntibodyIdWorkupRequest req, CancellationToken ct = default) =>
        SendAsync<AntibodyIdWorkupDetailDto>(HttpMethod.Post, $"api/patients/{patientId}/antibody-id", req, ct);

    public Task<ApiResult<AntibodyIdWorkupDetailDto>> GetAntibodyIdWorkupAsync(long workupId, CancellationToken ct = default) =>
        SendAsync<AntibodyIdWorkupDetailDto>(HttpMethod.Get, $"api/antibody-id/{workupId}", ct: ct);

    public Task<ApiResult<AntibodyIdWorkupDetailDto>> LinkAntibodyIdSpecimenAsync(long workupId, LinkAntibodyIdSpecimenRequest req, CancellationToken ct = default) =>
        SendAsync<AntibodyIdWorkupDetailDto>(HttpMethod.Post, $"api/antibody-id/{workupId}/specimen", req, ct);

    public Task<ApiResult<AntibodyIdWorkupDetailDto>> AttachAntibodyIdLotsAsync(long workupId, AttachAntibodyIdLotsRequest req, CancellationToken ct = default) =>
        SendAsync<AntibodyIdWorkupDetailDto>(HttpMethod.Post, $"api/antibody-id/{workupId}/lots", req, ct);

    public Task<ApiResult<AntibodyIdWorkupDetailDto>> RecordAntibodyIdReactionsAsync(long workupId, IReadOnlyList<RecordAntibodyIdReactionRequest> req, CancellationToken ct = default) =>
        SendAsync<AntibodyIdWorkupDetailDto>(HttpMethod.Post, $"api/antibody-id/{workupId}/reactions", req, ct);

    public Task<ApiResult<AntibodyIdWorkupDetailDto>> RecordAntibodyIdDatAsync(long workupId, RecordAntibodyIdDatRequest req, CancellationToken ct = default) =>
        SendAsync<AntibodyIdWorkupDetailDto>(HttpMethod.Post, $"api/antibody-id/{workupId}/dat", req, ct);

    public Task<ApiResult<AntibodyIdWorkupDetailDto>> RecordAntibodyIdCommentAsync(long workupId, string? comment, CancellationToken ct = default) =>
        SendAsync<AntibodyIdWorkupDetailDto>(HttpMethod.Post, $"api/antibody-id/{workupId}/comment", new AntibodyIdCommentRequest(comment), ct);

    public Task<ApiResult<AntibodyIdAssistDto>> RunAntibodyIdAssistAsync(long workupId, CancellationToken ct = default) =>
        SendAsync<AntibodyIdAssistDto>(HttpMethod.Post, $"api/antibody-id/{workupId}/assist", ct: ct);

    public Task<ApiResult<AntibodyIdWorkupDetailDto>> RecordAntibodyIdInterpretationAsync(long workupId, RecordAntibodyIdInterpretationRequest req, CancellationToken ct = default) =>
        SendAsync<AntibodyIdWorkupDetailDto>(HttpMethod.Post, $"api/antibody-id/{workupId}/interpretation", req, ct);

    public Task<ApiResult<AntibodyIdWorkupDetailDto>> ReviewAntibodyIdWorkupAsync(long workupId, ReviewAntibodyIdWorkupRequest req, CancellationToken ct = default) =>
        SendAsync<AntibodyIdWorkupDetailDto>(HttpMethod.Post, $"api/antibody-id/{workupId}/review", req, ct);

    public Task<ApiResult<AntibodyIdWorkupDetailDto>> CompleteAntibodyIdWorkupAsync(long workupId, CompleteAntibodyIdWorkupRequest? req = null, CancellationToken ct = default) =>
        SendAsync<AntibodyIdWorkupDetailDto>(HttpMethod.Post, $"api/antibody-id/{workupId}/complete", req ?? new CompleteAntibodyIdWorkupRequest(), ct);

    public Task<ApiResult<AntibodyIdWorkupDetailDto>> VoidAntibodyIdWorkupAsync(long workupId, VoidAntibodyIdWorkupRequest req, CancellationToken ct = default) =>
        SendAsync<AntibodyIdWorkupDetailDto>(HttpMethod.Post, $"api/antibody-id/{workupId}/void", req, ct);

    // ---- Inventory ----
    public Task<ApiResult<List<BloodUnitDto>>> SearchUnitsAsync(InventorySearchCriteria c, CancellationToken ct = default) =>
        SendAsync<List<BloodUnitDto>>(HttpMethod.Get, $"api/inventory/units{UnitQuery(c)}", ct: ct);

    public Task<ApiResult<PagedResult<BloodUnitDto>>> SearchUnitPageAsync(InventorySearchCriteria c, int skip, int take, CancellationToken ct = default) =>
        SendAsync<PagedResult<BloodUnitDto>>(HttpMethod.Get, $"api/inventory/units/page{UnitQuery(c, $"skip={skip}", $"take={take}")}", ct: ct);

    private static string UnitQuery(InventorySearchCriteria c, params string[] more)
    {
        var q = new List<string>(more);
        if (!string.IsNullOrWhiteSpace(c.UnitNumber)) q.Add($"unitNumber={Uri.EscapeDataString(c.UnitNumber)}");
        if (c.Status is not null) q.Add($"status={c.Status}");
        if (c.Statuses is { Count: > 0 })
        {
            foreach (var s in c.Statuses)
            {
                q.Add($"statuses={s}");
            }
        }
        if (c.Abo is not null) q.Add($"abo={c.Abo}");
        if (c.RhD is not null) q.Add($"rh={c.RhD}");
        if (c.ProductTypeId is not null) q.Add($"productTypeId={c.ProductTypeId}");
        if (c.LocationId is not null) q.Add($"locationId={c.LocationId}");
        if (c.ExpiringBeforeUtc is not null) q.Add($"expiringBeforeUtc={Uri.EscapeDataString(c.ExpiringBeforeUtc.Value.ToString("o"))}");
        if (c.ExcludeIssuedAndTransfused) q.Add("excludeIssuedAndTransfused=true");
        return q.Count > 0 ? "?" + string.Join("&", q) : string.Empty;
    }

    public Task<ApiResult<BloodUnitDto>> GetUnitAsync(long id, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Get, $"api/inventory/units/{id}", ct: ct);

    public Task<ApiResult<List<InventoryStatusHistoryDto>>> GetUnitHistoryAsync(long id, CancellationToken ct = default) =>
        SendAsync<List<InventoryStatusHistoryDto>>(HttpMethod.Get, $"api/inventory/units/{id}/history", ct: ct);

    public Task<ApiResult<List<UnitActivityDto>>> GetUnitActivityAsync(long id, CancellationToken ct = default) =>
        SendAsync<List<UnitActivityDto>>(HttpMethod.Get, $"api/inventory/units/{id}/activity", ct: ct);

    public Task<ApiResult<ReturnDto>> ChangeIssuedUnitStatusAsync(long unitId, ReturnUnitRequest req, CancellationToken ct = default) =>
        SendAsync<ReturnDto>(HttpMethod.Post, $"api/inventory/units/{unitId}/change-status", req, ct);

    public Task<ApiResult<List<UnitBloodAttributeDto>>> GetUnitBloodAttributesAsync(long unitId, CancellationToken ct = default) =>
        SendAsync<List<UnitBloodAttributeDto>>(HttpMethod.Get, $"api/inventory/units/{unitId}/blood-attributes", ct: ct);

    public Task<ApiResult<UnitBloodAttributeDto>> SaveUnitBloodAttributeAsync(long unitId, SaveUnitBloodAttributeRequest req, CancellationToken ct = default) =>
        SendAsync<UnitBloodAttributeDto>(HttpMethod.Post, $"api/inventory/units/{unitId}/blood-attributes", req, ct);

    public Task<ApiResult<List<OpenDeliveryDto>>> GetOpenDeliveriesAsync(CancellationToken ct = default) =>
        SendAsync<List<OpenDeliveryDto>>(HttpMethod.Get, "api/inventory/deliveries/open", ct: ct);

    public Task<ApiResult<DeliveryDetailDto>> GetDeliveryAsync(long id, CancellationToken ct = default) =>
        SendAsync<DeliveryDetailDto>(HttpMethod.Get, $"api/inventory/deliveries/{id}", ct: ct);

    public Task<ApiResult<DeliveryDetailDto>> CreateDeliveryAsync(CreateDeliveryRequest req, CancellationToken ct = default) =>
        SendAsync<DeliveryDetailDto>(HttpMethod.Post, "api/inventory/deliveries", req, ct);

    public Task<ApiResult<DeliveryDetailDto>> UpdateDeliveryAsync(long id, UpdateDeliveryRequest req, CancellationToken ct = default) =>
        SendAsync<DeliveryDetailDto>(HttpMethod.Put, $"api/inventory/deliveries/{id}", req, ct);

    public Task<ApiResult<DeliveryDetailDto>> CompleteDeliveryAsync(long id, CancellationToken ct = default) =>
        SendAsync<DeliveryDetailDto>(HttpMethod.Post, $"api/inventory/deliveries/{id}/complete", ct: ct);

    public Task<ApiResult<BloodUnitDto>> ReceiveUnitAsync(ReceiveUnitRequest req, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, "api/inventory/units", req, ct);

    public Task<ApiResult<BloodUnitDto>> ExpectUnitAsync(ReceiveUnitRequest req, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, "api/inventory/units/expected", req, ct);

    public Task<ApiResult<List<ExpectedInboundWorkItemDto>>> GetExpectedInboundAsync(CancellationToken ct = default) =>
        SendAsync<List<ExpectedInboundWorkItemDto>>(HttpMethod.Get, "api/inventory/units/expected", ct: ct);

    public Task<ApiResult<List<NearExpiryWorkItemDto>>> GetNearExpiryUnitsAsync(CancellationToken ct = default) =>
        SendAsync<List<NearExpiryWorkItemDto>>(HttpMethod.Get, "api/inventory/units/near-expiry", ct: ct);

    public Task<ApiResult<List<QuarantineWorkItemDto>>> GetQuarantineUnitsAsync(CancellationToken ct = default) =>
        SendAsync<List<QuarantineWorkItemDto>>(HttpMethod.Get, "api/inventory/units/quarantine", ct: ct);

    public Task<ApiResult<List<DiscrepancyWorkItemDto>>> GetDiscrepancyUnitsAsync(CancellationToken ct = default) =>
        SendAsync<List<DiscrepancyWorkItemDto>>(HttpMethod.Get, "api/inventory/units/discrepancy", ct: ct);

    public Task<ApiResult<List<OnHoldWorkItemDto>>> GetOnHoldUnitsAsync(CancellationToken ct = default) =>
        SendAsync<List<OnHoldWorkItemDto>>(HttpMethod.Get, "api/inventory/units/on-hold", ct: ct);

    public Task<ApiResult<BloodUnitDto>> ReceiveExpectedUnitAsync(long id, ReceiveExpectedUnitRequest req, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/receive-expected", req, ct);

    public Task<ApiResult<BloodUnitDto>> CancelExpectedUnitAsync(long id, CancelExpectedUnitRequest req, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/cancel-expected", req, ct);

    public Task<ApiResult<BloodUnitDto>> ReleaseUnitAsync(long id, ReleaseFromQuarantineRequest? req = null, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/release", req ?? new ReleaseFromQuarantineRequest(), ct);

    public Task<ApiResult<BloodUnitDto>> QuarantineUnitAsync(
        long id, UnitQuarantineReason reasonCode, string? notes = null, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/quarantine", new QuarantineUnitRequest(reasonCode, notes), ct);

    public Task<ApiResult<BloodUnitDto>> HoldUnitAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/hold", new ReasonRequestVm(reason), ct);

    public Task<ApiResult<BloodUnitDto>> ReleaseHoldAsync(long id, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/release-hold", ct: ct);

    public Task<ApiResult<BloodUnitDto>> MarkMissingAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/missing", new ReasonRequestVm(reason), ct);

    public Task<ApiResult<BloodUnitDto>> LocateMissingAsync(long id, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/locate", ct: ct);

    public Task<ApiResult<BloodUnitDto>> MarkDamagedAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/damaged", new ReasonRequestVm(reason), ct);

    public Task<ApiResult<BloodUnitDto>> InspectDamagedAsync(long id, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/inspect-damaged", ct: ct);

    public Task<ApiResult<BloodUnitDto>> ReturnToSupplierAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/return-to-supplier", new ReasonRequestVm(reason), ct);

    public Task<ApiResult<BloodUnitDto>> ConvertDirectedToAllogeneicAsync(
        long id, string reason, string? secondVerifier = null, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/convert-directed", new DiscardUnitRequestVm(reason, secondVerifier), ct);

    public Task<ApiResult<BloodUnitDto>> TransferUnitAsync(long id, long toLocationId, string? reason, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/transfer", new TransferRequestVm(toLocationId, reason), ct);

    public Task<ApiResult<BloodUnitDto>> DiscardUnitAsync(long id, string reasonCode, string? comment, string? secondVerifier = null, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, $"api/inventory/units/{id}/discard", new DiscardCodedUnitRequestVm(reasonCode, comment, secondVerifier), ct);

    public Task<ApiResult<ExpireDueVm>> ExpireDueAsync(CancellationToken ct = default) =>
        SendAsync<ExpireDueVm>(HttpMethod.Post, "api/inventory/expire-due", ct: ct);

    public Task<ApiResult<List<ProductRetypeWorkItemDto>>> GetPendingRetypesAsync(CancellationToken ct = default) =>
        SendAsync<List<ProductRetypeWorkItemDto>>(HttpMethod.Get, "api/inventory/retypes/pending", ct: ct);

    public Task<ApiResult<ProductRetypeDetailDto>> GetUnitRetypeAsync(long unitId, CancellationToken ct = default) =>
        SendAsync<ProductRetypeDetailDto>(HttpMethod.Get, $"api/inventory/units/{unitId}/retype", ct: ct);

    public Task<ApiResult<ProductRetypeDetailDto>> RecordUnitRetypeAsync(long unitId, RecordProductRetypeRequest req, CancellationToken ct = default) =>
        SendAsync<ProductRetypeDetailDto>(HttpMethod.Post, $"api/inventory/units/{unitId}/retype", req, ct);

    public Task<ApiResult<ProductRetypeDetailDto>> VerifyUnitRetypeAsync(long unitId, long resultId, CancellationToken ct = default) =>
        SendAsync<ProductRetypeDetailDto>(HttpMethod.Post, $"api/inventory/units/{unitId}/retype/{resultId}/verify", ct: ct);

    // ---- ISBT 128 ----
    public Task<ApiResult<ParseIsbtInputResponse>> ParseIsbtAsync(ParseIsbtInputRequest req, CancellationToken ct = default) =>
        SendAsync<ParseIsbtInputResponse>(HttpMethod.Post, "api/isbt/parse", req, ct);

    public Task<ApiResult<ScanSessionDto>> StartIsbtScanSessionAsync(StartScanSessionRequest req, CancellationToken ct = default) =>
        SendAsync<ScanSessionDto>(HttpMethod.Post, "api/isbt/scan-sessions", req, ct);

    public Task<ApiResult<ScanSessionDto>> AddIsbtScanAsync(AddScanRequest req, CancellationToken ct = default) =>
        SendAsync<ScanSessionDto>(HttpMethod.Post, "api/isbt/scan-sessions/scans", req, ct);

    public Task<ApiResult<BloodUnitDto>> CompleteIsbtScanSessionAsync(CompleteScanSessionRequest req, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, "api/isbt/scan-sessions/complete", req, ct);

    public Task<ApiResult<BloodUnitDto>> CreateIsbtManualAsync(ManualComponentEntryRequest req, CancellationToken ct = default) =>
        SendAsync<BloodUnitDto>(HttpMethod.Post, "api/isbt/manual-entry", req, ct);

    // ---- Compatibility ----
    public Task<ApiResult<CrossmatchDto>> RecordCrossmatchAsync(RecordCrossmatchRequest req, CancellationToken ct = default) =>
        SendAsync<CrossmatchDto>(HttpMethod.Post, "api/crossmatches", req, ct);

    public Task<ApiResult<AllocationDto>> AllocateUnitAsync(AllocateUnitRequest req, CancellationToken ct = default) =>
        SendAsync<AllocationDto>(HttpMethod.Post, "api/allocations", req, ct);

    public Task<ApiResult<AllocationDto>> ReleaseAllocationAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<AllocationDto>(HttpMethod.Post, $"api/allocations/{id}/release", new ReasonRequestVm(reason), ct);

    // ---- Issuing ----
    public Task<ApiResult<IssueDto>> IssueUnitAsync(IssueUnitRequest req, long? signatureId = null, CancellationToken ct = default)
    {
        var headers = signatureId is not null
            ? new Dictionary<string, string> { ["X-Esignature-Id"] = signatureId.Value.ToString() }
            : null;
        return SendAsync<IssueDto>(HttpMethod.Post, "api/issues", req, ct, headers);
    }

    public Task<ApiResult<List<RetrospectiveCrossmatchWorkItemDto>>> GetPendingRetrospectiveCrossmatchesAsync(
        CancellationToken ct = default) =>
        SendAsync<List<RetrospectiveCrossmatchWorkItemDto>>(
            HttpMethod.Get, "api/issues/pending-retrospective-crossmatch", ct: ct);

    public Task<ApiResult<List<InTransitWorkItemDto>>> GetInTransitIssuesAsync(CancellationToken ct = default) =>
        SendAsync<List<InTransitWorkItemDto>>(HttpMethod.Get, "api/issues/in-transit", ct: ct);

    public Task<ApiResult<List<OutstandingIssueWorkItemDto>>> GetOutstandingIssuesAsync(CancellationToken ct = default) =>
        SendAsync<List<OutstandingIssueWorkItemDto>>(HttpMethod.Get, "api/issues/outstanding", ct: ct);

    public Task<ApiResult<List<OverdueDispositionWorkItemDto>>> GetOverdueDispositionAsync(CancellationToken ct = default) =>
        SendAsync<List<OverdueDispositionWorkItemDto>>(HttpMethod.Get, "api/issues/overdue-disposition", ct: ct);

    public Task<ApiResult<List<SecondAboWorkItemDto>>> GetPendingSecondAboAsync(CancellationToken ct = default) =>
        SendAsync<List<SecondAboWorkItemDto>>(HttpMethod.Get, "api/issues/pending-second-abo", ct: ct);

    public Task<ApiResult<List<ReadyToIssueWorkItemDto>>> GetReadyToIssueAllocationsAsync(CancellationToken ct = default) =>
        SendAsync<List<ReadyToIssueWorkItemDto>>(HttpMethod.Get, "api/issues/ready-to-issue", ct: ct);

    public Task<ApiResult<IssueDto>> GetLatestIssueForUnitAsync(string unitNumber, CancellationToken ct = default) =>
        SendAsync<IssueDto>(HttpMethod.Get, $"api/issues/latest-for-unit/{Uri.EscapeDataString(unitNumber.Trim())}", ct: ct);

    public Task<ApiResult<IssueDto>> GetIssueAsync(long id, CancellationToken ct = default) =>
        SendAsync<IssueDto>(HttpMethod.Get, $"api/issues/{id}", ct: ct);

    public Task<ApiResult<IssueDto>> RecordWardReceiptAsync(long issueId, WardReceiptRequest req, CancellationToken ct = default) =>
        SendAsync<IssueDto>(HttpMethod.Post, $"api/issues/{issueId}/ward-receipt", req, ct);

    public Task<ApiResult<ReturnDto>> ReturnUnitAsync(long issueId, ReturnUnitRequest req, CancellationToken ct = default) =>
        SendAsync<ReturnDto>(HttpMethod.Post, $"api/issues/{issueId}/return", req, ct);

    public Task<ApiResult<TransfusionEventDto>> DocumentTransfusionAsync(long issueId, DocumentTransfusionRequest req, CancellationToken ct = default) =>
        SendAsync<TransfusionEventDto>(HttpMethod.Post, $"api/issues/{issueId}/transfusion", req, ct);

    public Task<ApiResult<TransfusionEventDto>> MarkIssueTransfusedAsync(long issueId, CancellationToken ct = default) =>
        SendAsync<TransfusionEventDto>(HttpMethod.Post, $"api/issues/{issueId}/mark-transfused", ct: ct);

    // ---- Signatures ----
    public Task<ApiResult<SignatureCreatedVm>> RecordSignatureAsync(SignatureRequestVm req, CancellationToken ct = default) =>
        SendAsync<SignatureCreatedVm>(HttpMethod.Post, "api/signatures", req, ct);

    // ---- HL7 ----
    public async Task<ApiResult<string>> SendInboundHl7Async(string raw, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/hl7/inbound")
        {
            Content = new StringContent(raw, Encoding.UTF8, "text/plain")
        };
        try
        {
            using var response = await _http.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            return response.IsSuccessStatusCode
                ? ApiResult<string>.Ok(body)
                : ApiResult<string>.Fail(body, (int)response.StatusCode);
        }
        catch (Exception ex)
        {
            return ApiResult<string>.Fail(ex.Message, 0);
        }
    }

    public Task<ApiResult<PagedResult<Hl7MessageVm>>> GetHl7MessagesAsync(string? text, Hl7Direction? direction, Hl7MessageStatus? status, int skip, int take, CancellationToken ct = default) =>
        SendAsync<PagedResult<Hl7MessageVm>>(HttpMethod.Get,
            $"api/hl7/messages?skip={skip}&take={take}&q={Uri.EscapeDataString(text ?? "")}{(direction is null ? "" : $"&direction={direction}")}{(status is null ? "" : $"&status={status}")}", ct: ct);

    public Task<ApiResult<Hl7MessageDetailVm>> GetHl7MessageAsync(long id, CancellationToken ct = default) =>
        SendAsync<Hl7MessageDetailVm>(HttpMethod.Get, $"api/hl7/messages/{id}", ct: ct);

    public Task<ApiResult<Hl7ReplayVm>> ReplayHl7Async(long id, CancellationToken ct = default) =>
        SendAsync<Hl7ReplayVm>(HttpMethod.Post, $"api/hl7/messages/{id}/replay", ct: ct);

    public Task<ApiResult<List<Hl7ErrorVm>>> GetHl7ErrorsAsync(CancellationToken ct = default) =>
        SendAsync<List<Hl7ErrorVm>>(HttpMethod.Get, "api/hl7/errors", ct: ct);

    public Task<ApiResult<Hl7ErrorVm>> ResolveHl7ErrorAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<Hl7ErrorVm>(HttpMethod.Post, $"api/hl7/errors/{id}/resolve", new ReasonRequestVm(reason), ct);

    public Task<ApiResult<Hl7MessageVm>> QueueOutboundOruAsync(long resultId, CancellationToken ct = default) =>
        SendAsync<Hl7MessageVm>(HttpMethod.Post, $"api/hl7/outbound/results/{resultId}", ct: ct);

    public Task<ApiResult<Hl7MessageVm>> SendOutboundHl7Async(long id, CancellationToken ct = default) =>
        SendAsync<Hl7MessageVm>(HttpMethod.Post, $"api/hl7/messages/{id}/send", ct: ct);

    public Task<ApiResult<Hl7FlushVm>> FlushOutboundHl7Async(CancellationToken ct = default) =>
        SendAsync<Hl7FlushVm>(HttpMethod.Post, "api/hl7/outbound/flush", ct: ct);

    public Task<ApiResult<Hl7FileDropPollVm>> PollHl7FileDropAsync(CancellationToken ct = default) =>
        SendAsync<Hl7FileDropPollVm>(HttpMethod.Post, "api/hl7/file-drop/poll", ct: ct);

    // ---- Printing ----
    public Task<ApiResult<PrintJobVm>> PrintSpecimenLabelAsync(long specimenId, PrintRequestVm req, CancellationToken ct = default) =>
        SendAsync<PrintJobVm>(HttpMethod.Post, $"api/print/specimen-labels/{specimenId}", req, ct);

    public Task<ApiResult<PrintJobVm>> PrintCompatibilityTagAsync(long issueId, PrintRequestVm req, CancellationToken ct = default) =>
        SendAsync<PrintJobVm>(HttpMethod.Post, $"api/print/compatibility-tags/{issueId}", req, ct);

    public Task<ApiResult<PtagIdRequiredVm>> GetPtagIdRequiredAsync(CancellationToken ct = default) =>
        SendAsync<PtagIdRequiredVm>(HttpMethod.Get, "api/print/ptag-id-required", ct: ct);

    public Task<ApiResult<PrintJobVm>> PrepareCompatibilityTagAsync(
        long unitId, long patientId, IssueType issueType, CancellationToken ct = default) =>
        SendAsync<PrintJobVm>(HttpMethod.Post, "api/print/compatibility-tags/prepare",
            new PrepareCompatibilityTagVm(unitId, patientId, issueType, LabelFormat.Pdf), ct);

    public Task<ApiResult<PrintJobVm>> PrintComponentLabelAsync(long unitId, PrintRequestVm req, CancellationToken ct = default) =>
        SendAsync<PrintJobVm>(HttpMethod.Post, $"api/print/component-labels/{unitId}", req, ct);

    public Task<ApiResult<PrintJobVm>> ReprintJobAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<PrintJobVm>(HttpMethod.Post, $"api/print/jobs/{id}/reprint", new ReasonRequestVm(reason), ct);

    public Task<ApiResult<PagedResult<PrintJobVm>>> GetPrintJobsAsync(int skip, int take, CancellationToken ct = default) =>
        SendAsync<PagedResult<PrintJobVm>>(HttpMethod.Get, $"api/print/jobs?skip={skip}&take={take}", ct: ct);

    public Task<ApiResult<PrintJobVm>> GetPrintJobAsync(long id, CancellationToken ct = default) =>
        SendAsync<PrintJobVm>(HttpMethod.Get, $"api/print/jobs/{id}", ct: ct);

    public async Task<ApiResult<byte[]>> GetPrintJobPdfAsync(long id, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/print/jobs/{id}/pdf");
        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, ct);
        }
        catch (Exception ex)
        {
            return ApiResult<byte[]>.Fail($"Could not reach the API: {ex.Message}", 0);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(ct);
                return ApiResult<byte[]>.Fail(string.IsNullOrWhiteSpace(error) ? "PDF preview is not available." : error, (int)response.StatusCode);
            }

            return ApiResult<byte[]>.Ok(await response.Content.ReadAsByteArrayAsync(ct));
        }
    }

    public Task<ApiResult<List<PrinterChoiceDto>>> GetActivePdfPrintersAsync(CancellationToken ct = default) =>
        SendAsync<List<PrinterChoiceDto>>(HttpMethod.Get, "api/print/pdf-printers", ct: ct);

    public Task<ApiResult<List<PrinterChoiceDto>>> GetActiveZebraPrintersAsync(CancellationToken ct = default) =>
        SendAsync<List<PrinterChoiceDto>>(HttpMethod.Get, "api/print/zebra-printers", ct: ct);

    public Task<ApiResult<PrintJobVm>> DeliverPrintJobAsync(long id, DeliverPrintRequestVm request, CancellationToken ct = default) =>
        SendAsync<PrintJobVm>(HttpMethod.Post, $"api/print/jobs/{id}/deliver", request, ct);

    // ---- Billing ----
    public Task<ApiResult<List<BillingEventDto>>> GetBillingQueueAsync(CancellationToken ct = default) =>
        SendAsync<List<BillingEventDto>>(HttpMethod.Get, "api/billing/charges", ct: ct);

    public Task<ApiResult<BillingEventDto>> ReviewChargeAsync(long id, CancellationToken ct = default) =>
        SendAsync<BillingEventDto>(HttpMethod.Post, $"api/billing/charges/{id}/review", ct: ct);

    public Task<ApiResult<BillingEventDto>> CancelChargeAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<BillingEventDto>(HttpMethod.Post, $"api/billing/charges/{id}/cancel", new ReasonRequestVm(reason), ct);

    public Task<ApiResult<BillingEventDto>> ExportChargeAsync(long id, CancellationToken ct = default) =>
        SendAsync<BillingEventDto>(HttpMethod.Post, $"api/billing/charges/{id}/export", ct: ct);

    // ---- Reference ----
    public Task<ApiResult<ReceivePolicyDto>> GetReceivePolicyAsync(CancellationToken ct = default) =>
        SendAsync<ReceivePolicyDto>(HttpMethod.Get, "api/reference/receive-policy", ct: ct);

    /// <summary>Exception definition (minimum override level) readable by any signed-in user.</summary>
    public Task<ApiResult<ExceptionDefinitionDto>> GetExceptionDefinitionAsync(string ruleCode, CancellationToken ct = default) =>
        SendAsync<ExceptionDefinitionDto>(HttpMethod.Get, $"api/reference/exceptions/{Uri.EscapeDataString(ruleCode)}", ct: ct);

    /// <summary>A yes/no facility policy from the bench-readable list.</summary>
    public Task<ApiResult<FacilityPolicyValueDto>> GetFacilityPolicyFlagAsync(string key, CancellationToken ct = default) =>
        SendAsync<FacilityPolicyValueDto>(HttpMethod.Get, $"api/reference/policies/{Uri.EscapeDataString(key)}", ct: ct);

    public Task<ApiResult<List<ProductTypeDto>>> GetProductTypesAsync(CancellationToken ct = default) =>
        SendAsync<List<ProductTypeDto>>(HttpMethod.Get, "api/reference/product-types", ct: ct);

    public Task<ApiResult<List<ActionDefinitionDto>>> GetReferenceActionsAsync(CancellationToken ct = default) =>
        SendAsync<List<ActionDefinitionDto>>(HttpMethod.Get, "api/reference/actions", ct: ct);

    public Task<ApiResult<List<InventoryLocationDto>>> GetLocationsAsync(CancellationToken ct = default) =>
        SendAsync<List<InventoryLocationDto>>(HttpMethod.Get, "api/reference/locations", ct: ct);

    public Task<ApiResult<TestDefinitionForEntryDto>> GetTestDefinitionForEntryAsync(string testCode, CancellationToken ct = default) =>
        SendAsync<TestDefinitionForEntryDto>(HttpMethod.Get, $"api/reference/test-definitions/{Uri.EscapeDataString(testCode)}", ct: ct);

    public Task<ApiResult<List<OrderingLocationRefDto>>> GetOrderingLocationsAsync(CancellationToken ct = default) =>
        SendAsync<List<OrderingLocationRefDto>>(HttpMethod.Get, "api/reference/ordering-locations", ct: ct);

    public Task<ApiResult<List<OrderingProviderRefDto>>> GetOrderingProvidersAsync(CancellationToken ct = default) =>
        SendAsync<List<OrderingProviderRefDto>>(HttpMethod.Get, "api/reference/ordering-providers", ct: ct);

    public Task<ApiResult<List<DirectoryUserDto>>> GetDirectoryUsersAsync(CancellationToken ct = default) =>
        SendAsync<List<DirectoryUserDto>>(HttpMethod.Get, "api/reference/users", ct: ct);

    public Task<ApiResult<List<TestDefinitionListItemDto>>> GetTestDefinitionsListAsync(CancellationToken ct = default) =>
        SendAsync<List<TestDefinitionListItemDto>>(HttpMethod.Get, "api/reference/test-definitions", ct: ct);

    // ---- Audit ----
    public Task<ApiResult<AuditPageVm>> GetAuditEventsAsync(
        string? entityType = null,
        long? entityId = null,
        int skip = 0,
        int take = 200,
        string? eventType = null,
        string? userName = null,
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken ct = default)
    {
        var q = new List<string>
        {
            $"skip={skip}",
            $"take={take}"
        };
        if (!string.IsNullOrWhiteSpace(entityType)) q.Add($"entityType={Uri.EscapeDataString(entityType)}");
        if (entityId is not null) q.Add($"entityId={entityId}");
        if (!string.IsNullOrWhiteSpace(eventType)) q.Add($"eventType={Uri.EscapeDataString(eventType)}");
        if (!string.IsNullOrWhiteSpace(userName)) q.Add($"userName={Uri.EscapeDataString(userName)}");
        if (fromUtc is not null) q.Add($"fromUtc={Uri.EscapeDataString(fromUtc.Value.ToUniversalTime().ToString("o"))}");
        if (toUtc is not null) q.Add($"toUtc={Uri.EscapeDataString(toUtc.Value.ToUniversalTime().ToString("o"))}");
        return SendAsync<AuditPageVm>(HttpMethod.Get, $"api/audit-events?{string.Join("&", q)}", ct: ct);
    }

    /// <summary>CSV of the audit trail with the same filters as the search; the export is audited by the API.</summary>
    public async Task<ApiResult<byte[]>> ExportAuditCsvAsync(
        string? entityType,
        long? entityId,
        string? eventType,
        string? userName,
        DateTime? fromUtc,
        DateTime? toUtc,
        CancellationToken ct = default)
    {
        var q = new List<string>();
        if (!string.IsNullOrWhiteSpace(entityType)) q.Add($"entityType={Uri.EscapeDataString(entityType)}");
        if (entityId is not null) q.Add($"entityId={entityId}");
        if (!string.IsNullOrWhiteSpace(eventType)) q.Add($"eventType={Uri.EscapeDataString(eventType)}");
        if (!string.IsNullOrWhiteSpace(userName)) q.Add($"userName={Uri.EscapeDataString(userName)}");
        if (fromUtc is not null) q.Add($"fromUtc={Uri.EscapeDataString(fromUtc.Value.ToUniversalTime().ToString("o"))}");
        if (toUtc is not null) q.Add($"toUtc={Uri.EscapeDataString(toUtc.Value.ToUniversalTime().ToString("o"))}");

        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync($"api/audit-events/export?{string.Join("&", q)}", ct);
        }
        catch (Exception ex)
        {
            return ApiResult<byte[]>.Fail($"Could not reach the API: {ex.Message}", 0);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(ct);
                return ApiResult<byte[]>.Fail(string.IsNullOrWhiteSpace(error) ? "Export failed." : error, (int)response.StatusCode);
            }

            return ApiResult<byte[]>.Ok(await response.Content.ReadAsByteArrayAsync(ct));
        }
    }

    /// <summary>Entity types that appear in the audit trail, for the exact-match filter.</summary>
    public Task<ApiResult<List<string>>> GetAuditEntityTypesAsync(CancellationToken ct = default) =>
        SendAsync<List<string>>(HttpMethod.Get, "api/audit-events/entity-types", ct: ct);

    /// <summary>User names that appear in the audit trail, for the exact-match user filter.</summary>
    public Task<ApiResult<List<string>>> GetAuditUsersAsync(CancellationToken ct = default) =>
        SendAsync<List<string>>(HttpMethod.Get, "api/audit-events/users", ct: ct);

    public Task<ApiResult<DowntimeReconciliationSnapshot>> GetDowntimeReconciliationAsync(
        CancellationToken ct = default) =>
        SendAsync<DowntimeReconciliationSnapshot>(
            HttpMethod.Get, "api/compliance/downtime-reconciliation", ct: ct);

    public Task<ApiResult<List<ShiftHandoffDto>>> GetShiftHandoffsAsync(CancellationToken ct = default) =>
        SendAsync<List<ShiftHandoffDto>>(HttpMethod.Get, "api/shift-handoffs", ct: ct);

    public Task<ApiResult<ShiftHandoffDto?>> GetOpenShiftHandoffAsync(CancellationToken ct = default) =>
        SendAsync<ShiftHandoffDto?>(HttpMethod.Get, "api/shift-handoffs/open", ct: ct);

    public Task<ApiResult<ShiftHandoffDto>> CreateShiftHandoffAsync(
        CreateShiftHandoffRequest req, CancellationToken ct = default) =>
        SendAsync<ShiftHandoffDto>(HttpMethod.Post, "api/shift-handoffs", req, ct);

    public Task<ApiResult<ShiftHandoffDto>> AcknowledgeShiftHandoffAsync(long id, CancellationToken ct = default) =>
        SendAsync<ShiftHandoffDto>(HttpMethod.Post, $"api/shift-handoffs/{id}/acknowledge", ct: ct);

    public Task<ApiResult<List<SupervisorQueueItemDto>>> GetSupervisorQueueAsync(CancellationToken ct = default) =>
        SendAsync<List<SupervisorQueueItemDto>>(HttpMethod.Get, "api/supervisor-queue", ct: ct);

    public Task<ApiResult<List<SpecialRequirementDto>>> GetSpecialRequirementsAsync(long patientId, CancellationToken ct = default) =>
        SendAsync<List<SpecialRequirementDto>>(HttpMethod.Get, $"api/patients/{patientId}/special-requirements", ct: ct);

    public Task<ApiResult<SpecialRequirementDto>> AddSpecialRequirementAsync(long patientId, AddSpecialRequirementRequest req, CancellationToken ct = default) =>
        SendAsync<SpecialRequirementDto>(HttpMethod.Post, $"api/patients/{patientId}/special-requirements", req, ct);

    public Task<ApiResult<SpecialRequirementDto>> DeactivateSpecialRequirementAsync(long id, string reason, CancellationToken ct = default) =>
        SendAsync<SpecialRequirementDto>(HttpMethod.Post, $"api/special-requirements/{id}/deactivate", new ReasonRequestVm(reason), ct);

    public Task<ApiResult<List<LookbackNotificationDto>>> GetOpenLookbackNotificationsAsync(CancellationToken ct = default) =>
        SendAsync<List<LookbackNotificationDto>>(HttpMethod.Get, "api/lookback/notifications", ct: ct);

    public Task<ApiResult<LookbackReportDto>> LookbackAsync(string din, CancellationToken ct = default) =>
        SendAsync<LookbackReportDto>(HttpMethod.Get, $"api/lookback/{Uri.EscapeDataString(din)}", ct: ct);

    public Task<ApiResult<RecipientTraceReportDto>> LookbackByRecipientAsync(
        string? mrn, long? patientId = null, CancellationToken ct = default)
    {
        var q = new List<string>();
        if (!string.IsNullOrWhiteSpace(mrn)) q.Add($"mrn={Uri.EscapeDataString(mrn)}");
        if (patientId is > 0) q.Add($"patientId={patientId}");
        return SendAsync<RecipientTraceReportDto>(
            HttpMethod.Get, $"api/lookback/recipient?{string.Join("&", q)}", ct: ct);
    }

    public Task<ApiResult<LookbackReportDto>> RecallByDinAsync(string din, string reason, CancellationToken ct = default) =>
        SendAsync<LookbackReportDto>(HttpMethod.Post, $"api/lookback/{Uri.EscapeDataString(din)}/recall", new ReasonRequestVm(reason), ct);

    public Task<ApiResult<LookbackNotificationDto>> RecordLookbackAttemptAsync(long id, RecordLookbackAttemptRequest req, CancellationToken ct = default) =>
        SendAsync<LookbackNotificationDto>(HttpMethod.Post, $"api/lookback/notifications/{id}", req, ct);

    public Task<ApiResult<List<ReactionInvestigationDto>>> GetReactionInvestigationsAsync(CancellationToken ct = default) =>
        SendAsync<List<ReactionInvestigationDto>>(HttpMethod.Get, "api/reaction-investigations", ct: ct);

    public Task<ApiResult<ReactionInvestigationDto>> UpdateReactionInvestigationAsync(long id, UpdateReactionInvestigationRequest req, CancellationToken ct = default) =>
        SendAsync<ReactionInvestigationDto>(HttpMethod.Put, $"api/reaction-investigations/{id}", req, ct);

    public Task<ApiResult<ReactionInvestigationDto>> RecordCberNotificationAsync(long id, CancellationToken ct = default) =>
        SendAsync<ReactionInvestigationDto>(HttpMethod.Post, $"api/reaction-investigations/{id}/cber-notified", ct: ct);

    public Task<ApiResult<ReactionInvestigationDto>> RecordWrittenReportAsync(long id, CancellationToken ct = default) =>
        SendAsync<ReactionInvestigationDto>(HttpMethod.Post, $"api/reaction-investigations/{id}/written-report", ct: ct);

    public Task<ApiResult<List<DeviationDto>>> GetDeviationsAsync(CancellationToken ct = default) =>
        SendAsync<List<DeviationDto>>(HttpMethod.Get, "api/deviations", ct: ct);

    public Task<ApiResult<DeviationDto>> CreateDeviationAsync(CreateDeviationRequest req, CancellationToken ct = default) =>
        SendAsync<DeviationDto>(HttpMethod.Post, "api/deviations", req, ct);

    public Task<ApiResult<DeviationDto>> UpdateDeviationStatusAsync(long id, DeviationStatus status, string? correctiveAction = null, CancellationToken ct = default) =>
        SendAsync<DeviationDto>(HttpMethod.Post, $"api/deviations/{id}/status", new { status, correctiveAction }, ct);

    // ---- Admin: Tests ----
    public Task<ApiResult<List<TestDefinitionDto>>> GetAdminTestsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<TestDefinitionDto>>(HttpMethod.Get, $"api/admin/tests?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<TestDefinitionDto>> GetAdminTestAsync(long id, CancellationToken ct = default) =>
        SendAsync<TestDefinitionDto>(HttpMethod.Get, $"api/admin/tests/{id}", ct: ct);

    public Task<ApiResult<TestDefinitionDto>> CreateAdminTestAsync(SaveTestDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<TestDefinitionDto>(HttpMethod.Post, "api/admin/tests", req, ct);

    public Task<ApiResult<TestDefinitionDto>> UpdateAdminTestAsync(long id, SaveTestDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<TestDefinitionDto>(HttpMethod.Put, $"api/admin/tests/{id}", req, ct);

    public Task<ApiResult<TestDefinitionDto>> ActivateAdminTestAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<TestDefinitionDto>(HttpMethod.Post, $"api/admin/tests/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<TestDefinitionDto>> DeactivateAdminTestAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<TestDefinitionDto>(HttpMethod.Post, $"api/admin/tests/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<TestDefinitionDto>> CloneAdminTestAsync(long id, string newCode, CancellationToken ct = default) =>
        SendAsync<TestDefinitionDto>(HttpMethod.Post, $"api/admin/tests/{id}/clone", new CloneRequest(newCode), ct);

    // ---- Admin: Blood attributes ----
    public Task<ApiResult<List<AntibodyPanelLotListItemDto>>> GetAdminAntibodyPanelLotsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<AntibodyPanelLotListItemDto>>(HttpMethod.Get, $"api/admin/antibody-panel-lots?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<AntibodyPanelLotDetailDto>> GetAdminAntibodyPanelLotAsync(long id, CancellationToken ct = default) =>
        SendAsync<AntibodyPanelLotDetailDto>(HttpMethod.Get, $"api/admin/antibody-panel-lots/{id}", ct: ct);

    public Task<ApiResult<List<AntibodyPanelManufacturerListItemDto>>> GetAdminAntibodyPanelManufacturersAsync(bool includeInactive = false, CancellationToken ct = default) =>
        SendAsync<List<AntibodyPanelManufacturerListItemDto>>(HttpMethod.Get, $"api/admin/antibody-panel-lots/manufacturers?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<AntibodyPanelManufacturerDetailDto>> GetAdminAntibodyPanelManufacturerAsync(long id, CancellationToken ct = default) =>
        SendAsync<AntibodyPanelManufacturerDetailDto>(HttpMethod.Get, $"api/admin/antibody-panel-lots/manufacturers/{id}", ct: ct);

    public Task<ApiResult<AntibodyPanelManufacturerListItemDto>> CreateAntibodyPanelManufacturerAsync(CreateAntibodyPanelManufacturerRequest req, CancellationToken ct = default) =>
        SendAsync<AntibodyPanelManufacturerListItemDto>(HttpMethod.Post, "api/admin/antibody-panel-lots/manufacturers", req, ct);

    public Task<ApiResult<AntibodyPanelManufacturerListItemDto>> ActivateAntibodyPanelManufacturerAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<AntibodyPanelManufacturerListItemDto>(HttpMethod.Post, $"api/admin/antibody-panel-lots/manufacturers/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<AntibodyPanelManufacturerListItemDto>> DeactivateAntibodyPanelManufacturerAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<AntibodyPanelManufacturerListItemDto>(HttpMethod.Post, $"api/admin/antibody-panel-lots/manufacturers/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<AntibodyPanelLotListItemDto>> CreateAntibodyPanelLotAsync(CreateAntibodyPanelLotRequest req, CancellationToken ct = default) =>
        SendAsync<AntibodyPanelLotListItemDto>(HttpMethod.Post, "api/admin/antibody-panel-lots", req, ct);

    public Task<ApiResult<AntibodyPanelLotListItemDto>> ActivateAntibodyPanelLotAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<AntibodyPanelLotListItemDto>(HttpMethod.Post, $"api/admin/antibody-panel-lots/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<AntibodyPanelLotListItemDto>> DeactivateAntibodyPanelLotAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<AntibodyPanelLotListItemDto>(HttpMethod.Post, $"api/admin/antibody-panel-lots/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<List<BloodAttributeDefinitionDto>>> GetAdminBloodAttributesAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<BloodAttributeDefinitionDto>>(HttpMethod.Get, $"api/admin/blood-attributes?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<BloodAttributeDefinitionDto>> GetAdminBloodAttributeAsync(long id, CancellationToken ct = default) =>
        SendAsync<BloodAttributeDefinitionDto>(HttpMethod.Get, $"api/admin/blood-attributes/{id}", ct: ct);

    public Task<ApiResult<BloodAttributeDefinitionDto>> CreateAdminBloodAttributeAsync(SaveBloodAttributeDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<BloodAttributeDefinitionDto>(HttpMethod.Post, "api/admin/blood-attributes", req, ct);

    public Task<ApiResult<BloodAttributeDefinitionDto>> UpdateAdminBloodAttributeAsync(long id, SaveBloodAttributeDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<BloodAttributeDefinitionDto>(HttpMethod.Put, $"api/admin/blood-attributes/{id}", req, ct);

    public Task<ApiResult<BloodAttributeDefinitionDto>> ActivateAdminBloodAttributeAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<BloodAttributeDefinitionDto>(HttpMethod.Post, $"api/admin/blood-attributes/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<BloodAttributeDefinitionDto>> DeactivateAdminBloodAttributeAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<BloodAttributeDefinitionDto>(HttpMethod.Post, $"api/admin/blood-attributes/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<List<SpecialRequirementDefinitionDto>>> GetAdminSpecialRequirementsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<SpecialRequirementDefinitionDto>>(HttpMethod.Get, $"api/admin/special-requirements?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<SpecialRequirementDefinitionDto>> GetAdminSpecialRequirementAsync(long id, CancellationToken ct = default) =>
        SendAsync<SpecialRequirementDefinitionDto>(HttpMethod.Get, $"api/admin/special-requirements/{id}", ct: ct);

    public Task<ApiResult<SpecialRequirementDefinitionDto>> CreateAdminSpecialRequirementAsync(SaveSpecialRequirementDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<SpecialRequirementDefinitionDto>(HttpMethod.Post, "api/admin/special-requirements", req, ct);

    public Task<ApiResult<SpecialRequirementDefinitionDto>> UpdateAdminSpecialRequirementAsync(long id, SaveSpecialRequirementDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<SpecialRequirementDefinitionDto>(HttpMethod.Put, $"api/admin/special-requirements/{id}", req, ct);

    public Task<ApiResult<SpecialRequirementDefinitionDto>> ActivateAdminSpecialRequirementAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<SpecialRequirementDefinitionDto>(HttpMethod.Post, $"api/admin/special-requirements/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<SpecialRequirementDefinitionDto>> DeactivateAdminSpecialRequirementAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<SpecialRequirementDefinitionDto>(HttpMethod.Post, $"api/admin/special-requirements/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<List<SpecialRequirementDefinitionDto>>> GetReferenceSpecialRequirementsAsync(CancellationToken ct = default) =>
        SendAsync<List<SpecialRequirementDefinitionDto>>(HttpMethod.Get, "api/reference/special-requirements", ct: ct);

    public Task<ApiResult<List<BloodAttributeListItemDto>>> GetReferenceBloodAttributesAsync(CancellationToken ct = default) =>
        SendAsync<List<BloodAttributeListItemDto>>(HttpMethod.Get, "api/reference/blood-attributes", ct: ct);

    // ---- Admin: Specimen types ----
    public Task<ApiResult<List<SpecimenTypeDefinitionDto>>> GetAdminSpecimenTypesAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<SpecimenTypeDefinitionDto>>(HttpMethod.Get, $"api/admin/specimen-types?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<SpecimenTypeDefinitionDto>> GetAdminSpecimenTypeAsync(long id, CancellationToken ct = default) =>
        SendAsync<SpecimenTypeDefinitionDto>(HttpMethod.Get, $"api/admin/specimen-types/{id}", ct: ct);

    public Task<ApiResult<SpecimenTypeDefinitionDto>> CreateAdminSpecimenTypeAsync(SaveSpecimenTypeDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<SpecimenTypeDefinitionDto>(HttpMethod.Post, "api/admin/specimen-types", req, ct);

    public Task<ApiResult<SpecimenTypeDefinitionDto>> UpdateAdminSpecimenTypeAsync(long id, SaveSpecimenTypeDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<SpecimenTypeDefinitionDto>(HttpMethod.Put, $"api/admin/specimen-types/{id}", req, ct);

    public Task<ApiResult<SpecimenTypeDefinitionDto>> ActivateAdminSpecimenTypeAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<SpecimenTypeDefinitionDto>(HttpMethod.Post, $"api/admin/specimen-types/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<SpecimenTypeDefinitionDto>> DeactivateAdminSpecimenTypeAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<SpecimenTypeDefinitionDto>(HttpMethod.Post, $"api/admin/specimen-types/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<List<SpecimenTypeListItemDto>>> GetReferenceSpecimenTypesAsync(CancellationToken ct = default) =>
        SendAsync<List<SpecimenTypeListItemDto>>(HttpMethod.Get, "api/reference/specimen-types", ct: ct);

    // ---- Admin: Subtests ----
    public Task<ApiResult<List<PhaseDefinitionDto>>> GetAdminPhasesAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<PhaseDefinitionDto>>(HttpMethod.Get, $"api/admin/phases?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<PhaseDefinitionDto>> GetAdminPhaseAsync(long id, CancellationToken ct = default) =>
        SendAsync<PhaseDefinitionDto>(HttpMethod.Get, $"api/admin/phases/{id}", ct: ct);

    public Task<ApiResult<PhaseDefinitionDto>> CreateAdminPhaseAsync(SavePhaseDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<PhaseDefinitionDto>(HttpMethod.Post, "api/admin/phases", req, ct);

    public Task<ApiResult<PhaseDefinitionDto>> UpdateAdminPhaseAsync(long id, SavePhaseDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<PhaseDefinitionDto>(HttpMethod.Put, $"api/admin/phases/{id}", req, ct);

    public Task<ApiResult<PhaseDefinitionDto>> ActivateAdminPhaseAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<PhaseDefinitionDto>(HttpMethod.Post, $"api/admin/phases/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<PhaseDefinitionDto>> DeactivateAdminPhaseAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<PhaseDefinitionDto>(HttpMethod.Post, $"api/admin/phases/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<List<PhaseListItemDto>>> GetReferencePhasesAsync(CancellationToken ct = default) =>
        SendAsync<List<PhaseListItemDto>>(HttpMethod.Get, "api/reference/phases", ct: ct);

    public Task<ApiResult<List<SubtestDefinitionDto>>> GetAdminSubtestsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<SubtestDefinitionDto>>(HttpMethod.Get, $"api/admin/subtests?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<SubtestDefinitionDto>> GetAdminSubtestAsync(long id, CancellationToken ct = default) =>
        SendAsync<SubtestDefinitionDto>(HttpMethod.Get, $"api/admin/subtests/{id}", ct: ct);

    public Task<ApiResult<SubtestDefinitionDto>> CreateAdminSubtestAsync(SaveSubtestDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<SubtestDefinitionDto>(HttpMethod.Post, "api/admin/subtests", req, ct);

    public Task<ApiResult<SubtestDefinitionDto>> UpdateAdminSubtestAsync(long id, SaveSubtestDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<SubtestDefinitionDto>(HttpMethod.Put, $"api/admin/subtests/{id}", req, ct);

    public Task<ApiResult<SubtestDefinitionDto>> ActivateAdminSubtestAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<SubtestDefinitionDto>(HttpMethod.Post, $"api/admin/subtests/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<SubtestDefinitionDto>> DeactivateAdminSubtestAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<SubtestDefinitionDto>(HttpMethod.Post, $"api/admin/subtests/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    // ---- Admin: Test groupers ----
    public Task<ApiResult<List<TestGrouperDto>>> GetAdminTestGroupersAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<TestGrouperDto>>(HttpMethod.Get, $"api/admin/test-groupers?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<TestGrouperDto>> GetAdminTestGrouperAsync(long id, CancellationToken ct = default) =>
        SendAsync<TestGrouperDto>(HttpMethod.Get, $"api/admin/test-groupers/{id}", ct: ct);

    public Task<ApiResult<TestGrouperDto>> CreateAdminTestGrouperAsync(SaveTestGrouperRequest req, CancellationToken ct = default) =>
        SendAsync<TestGrouperDto>(HttpMethod.Post, "api/admin/test-groupers", req, ct);

    public Task<ApiResult<TestGrouperDto>> UpdateAdminTestGrouperAsync(long id, SaveTestGrouperRequest req, CancellationToken ct = default) =>
        SendAsync<TestGrouperDto>(HttpMethod.Put, $"api/admin/test-groupers/{id}", req, ct);

    public Task<ApiResult<TestGrouperDto>> ActivateAdminTestGrouperAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<TestGrouperDto>(HttpMethod.Post, $"api/admin/test-groupers/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<TestGrouperDto>> DeactivateAdminTestGrouperAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<TestGrouperDto>(HttpMethod.Post, $"api/admin/test-groupers/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    // ---- Admin: Reflex rules ----
    public Task<ApiResult<List<ReflexRuleDto>>> GetAdminReflexRulesAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<ReflexRuleDto>>(HttpMethod.Get, $"api/admin/reflex-rules?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<ReflexRuleDto>> GetAdminReflexRuleAsync(long id, CancellationToken ct = default) =>
        SendAsync<ReflexRuleDto>(HttpMethod.Get, $"api/admin/reflex-rules/{id}", ct: ct);

    public Task<ApiResult<ReflexRuleDto>> CreateAdminReflexRuleAsync(SaveReflexRuleRequest req, CancellationToken ct = default) =>
        SendAsync<ReflexRuleDto>(HttpMethod.Post, "api/admin/reflex-rules", req, ct);

    public Task<ApiResult<ReflexRuleDto>> UpdateAdminReflexRuleAsync(long id, SaveReflexRuleRequest req, CancellationToken ct = default) =>
        SendAsync<ReflexRuleDto>(HttpMethod.Put, $"api/admin/reflex-rules/{id}", req, ct);

    public Task<ApiResult<ReflexRuleDto>> ActivateAdminReflexRuleAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<ReflexRuleDto>(HttpMethod.Post, $"api/admin/reflex-rules/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<ReflexRuleDto>> DeactivateAdminReflexRuleAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<ReflexRuleDto>(HttpMethod.Post, $"api/admin/reflex-rules/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    // ---- Admin: Order and test rules ----
    public Task<ApiResult<List<RuleDefinitionDto>>> GetAdminRulesAsync(
        bool includeInactive = true,
        RuleLevel? level = null,
        CancellationToken ct = default)
    {
        var query = $"includeInactive={includeInactive.ToString().ToLowerInvariant()}";
        if (level is not null)
        {
            query += $"&level={level}";
        }

        return SendAsync<List<RuleDefinitionDto>>(HttpMethod.Get, $"api/admin/rules?{query}", ct: ct);
    }

    public Task<ApiResult<RuleDefinitionDto>> GetAdminRuleAsync(long id, CancellationToken ct = default) =>
        SendAsync<RuleDefinitionDto>(HttpMethod.Get, $"api/admin/rules/{id}", ct: ct);

    public Task<ApiResult<RuleVocabularyDto>> GetAdminRuleVocabularyAsync(RuleLevel level, CancellationToken ct = default) =>
        SendAsync<RuleVocabularyDto>(HttpMethod.Get, $"api/admin/rules/vocabulary?level={level}", ct: ct);

    public Task<ApiResult<RuleHelpDto>> GetAdminRuleHelpAsync(CancellationToken ct = default) =>
        SendAsync<RuleHelpDto>(HttpMethod.Get, "api/admin/rules/help", ct: ct);

    public Task<ApiResult<RuleValidationDto>> ValidateAdminRuleAsync(ValidateRuleRequest req, CancellationToken ct = default) =>
        SendAsync<RuleValidationDto>(HttpMethod.Post, "api/admin/rules/validate", req, ct);

    public Task<ApiResult<RuleDefinitionDto>> CreateAdminRuleAsync(SaveRuleDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<RuleDefinitionDto>(HttpMethod.Post, "api/admin/rules", req, ct);

    public Task<ApiResult<RuleDefinitionDto>> UpdateAdminRuleAsync(long id, SaveRuleDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<RuleDefinitionDto>(HttpMethod.Put, $"api/admin/rules/{id}", req, ct);

    public Task<ApiResult<RuleDefinitionDto>> ActivateAdminRuleAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<RuleDefinitionDto>(HttpMethod.Post, $"api/admin/rules/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<RuleDefinitionDto>> DeactivateAdminRuleAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<RuleDefinitionDto>(HttpMethod.Post, $"api/admin/rules/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<List<SubtestListItemDto>>> GetReferenceSubtestsAsync(CancellationToken ct = default) =>
        SendAsync<List<SubtestListItemDto>>(HttpMethod.Get, "api/reference/subtests", ct: ct);

    public Task<ApiResult<List<TestGrouperListItemDto>>> GetReferenceTestGroupersAsync(CancellationToken ct = default) =>
        SendAsync<List<TestGrouperListItemDto>>(HttpMethod.Get, "api/reference/test-groupers", ct: ct);

    // ---- Admin: Providers ----
    public Task<ApiResult<List<ExceptionDefinitionDto>>> GetAdminExceptionsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<ExceptionDefinitionDto>>(HttpMethod.Get, $"api/admin/exceptions?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<ExceptionDefinitionDto>> GetAdminExceptionByCodeAsync(string ruleCode, CancellationToken ct = default) =>
        SendAsync<ExceptionDefinitionDto>(HttpMethod.Get, $"api/admin/exceptions/by-code/{Uri.EscapeDataString(ruleCode)}", ct: ct);

    public Task<ApiResult<ExceptionDefinitionDto>> CreateAdminExceptionAsync(SaveExceptionDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<ExceptionDefinitionDto>(HttpMethod.Post, "api/admin/exceptions", req, ct);

    public Task<ApiResult<ExceptionDefinitionDto>> UpdateAdminExceptionAsync(long id, SaveExceptionDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<ExceptionDefinitionDto>(HttpMethod.Put, $"api/admin/exceptions/{id}", req, ct);

    public Task<ApiResult<ExceptionDefinitionDto>> SetAdminExceptionActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<ExceptionDefinitionDto>(HttpMethod.Post, $"api/admin/exceptions/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    public Task<ApiResult<List<CodedCommentDefinitionDto>>> GetAdminCodedCommentsAsync(
        bool includeInactive = true, CommentPage? page = null, CancellationToken ct = default)
    {
        var url = $"api/admin/coded-comments?includeInactive={includeInactive.ToString().ToLowerInvariant()}";
        if (page is not null)
        {
            url += $"&page={page}";
        }

        return SendAsync<List<CodedCommentDefinitionDto>>(HttpMethod.Get, url, ct: ct);
    }

    public Task<ApiResult<List<OrderCancellationReasonDto>>> GetAdminOrderCancellationReasonsAsync(
        bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<OrderCancellationReasonDto>>(
            HttpMethod.Get,
            $"api/admin/order-cancellation-reasons?includeInactive={includeInactive.ToString().ToLowerInvariant()}",
            ct: ct);

    public Task<ApiResult<OrderCancellationReasonDto>> CreateAdminOrderCancellationReasonAsync(
        SaveOrderCancellationReasonRequest req, CancellationToken ct = default) =>
        SendAsync<OrderCancellationReasonDto>(HttpMethod.Post, "api/admin/order-cancellation-reasons", req, ct);

    public Task<ApiResult<OrderCancellationReasonDto>> UpdateAdminOrderCancellationReasonAsync(
        long id, SaveOrderCancellationReasonRequest req, CancellationToken ct = default) =>
        SendAsync<OrderCancellationReasonDto>(HttpMethod.Put, $"api/admin/order-cancellation-reasons/{id}", req, ct);

    public Task<ApiResult<OrderCancellationReasonDto>> SetAdminOrderCancellationReasonActiveAsync(
        long id, bool active, CancellationToken ct = default) =>
        SendAsync<OrderCancellationReasonDto>(
            HttpMethod.Post,
            $"api/admin/order-cancellation-reasons/{id}/{(active ? "activate" : "deactivate")}",
            ct: ct);

    public Task<ApiResult<List<UnitDiscardReasonDto>>> GetAdminUnitDiscardReasonsAsync(
        bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<UnitDiscardReasonDto>>(
            HttpMethod.Get,
            $"api/admin/discard-reasons?includeInactive={includeInactive.ToString().ToLowerInvariant()}",
            ct: ct);

    public Task<ApiResult<UnitDiscardReasonDto>> CreateAdminUnitDiscardReasonAsync(
        SaveUnitDiscardReasonRequest req, CancellationToken ct = default) =>
        SendAsync<UnitDiscardReasonDto>(HttpMethod.Post, "api/admin/discard-reasons", req, ct);

    public Task<ApiResult<UnitDiscardReasonDto>> UpdateAdminUnitDiscardReasonAsync(
        long id, SaveUnitDiscardReasonRequest req, CancellationToken ct = default) =>
        SendAsync<UnitDiscardReasonDto>(HttpMethod.Put, $"api/admin/discard-reasons/{id}", req, ct);

    public Task<ApiResult<UnitDiscardReasonDto>> SetAdminUnitDiscardReasonActiveAsync(
        long id, bool active, CancellationToken ct = default) =>
        SendAsync<UnitDiscardReasonDto>(
            HttpMethod.Post,
            $"api/admin/discard-reasons/{id}/{(active ? "activate" : "deactivate")}",
            ct: ct);

    public Task<ApiResult<List<UnitDiscardReasonRefDto>>> GetDiscardReasonsAsync(CancellationToken ct = default) =>
        SendAsync<List<UnitDiscardReasonRefDto>>(HttpMethod.Get, "api/reference/discard-reasons", ct: ct);

    public Task<ApiResult<CodedCommentDefinitionDto>> CreateAdminCodedCommentAsync(
        SaveCodedCommentDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<CodedCommentDefinitionDto>(HttpMethod.Post, "api/admin/coded-comments", req, ct);

    public Task<ApiResult<CodedCommentDefinitionDto>> UpdateAdminCodedCommentAsync(
        long id, SaveCodedCommentDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<CodedCommentDefinitionDto>(HttpMethod.Put, $"api/admin/coded-comments/{id}", req, ct);

    public Task<ApiResult<CodedCommentDefinitionDto>> SetAdminCodedCommentActiveAsync(
        long id, bool active, CancellationToken ct = default) =>
        SendAsync<CodedCommentDefinitionDto>(
            HttpMethod.Post, $"api/admin/coded-comments/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    public Task<ApiResult<List<CodedCommentRefDto>>> GetReferenceCodedCommentsAsync(
        CommentPage page, CancellationToken ct = default) =>
        SendAsync<List<CodedCommentRefDto>>(HttpMethod.Get, $"api/reference/coded-comments?page={page}", ct: ct);

    public Task<ApiResult<List<OrderingProviderDto>>> GetAdminProvidersAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<OrderingProviderDto>>(HttpMethod.Get, $"api/admin/providers?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<OrderingProviderDto>> CreateAdminProviderAsync(SaveOrderingProviderRequest req, CancellationToken ct = default) =>
        SendAsync<OrderingProviderDto>(HttpMethod.Post, "api/admin/providers", req, ct);

    public Task<ApiResult<OrderingProviderDto>> UpdateAdminProviderAsync(long id, SaveOrderingProviderRequest req, CancellationToken ct = default) =>
        SendAsync<OrderingProviderDto>(HttpMethod.Put, $"api/admin/providers/{id}", req, ct);

    public Task<ApiResult<OrderingProviderDto>> SetAdminProviderActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<OrderingProviderDto>(HttpMethod.Post, $"api/admin/providers/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    // ---- Admin: Ordering locations ----
    public Task<ApiResult<List<string>>> GetInstalledPrintersAsync(CancellationToken ct = default) =>
        SendAsync<List<string>>(HttpMethod.Get, "api/admin/pdf-printers/installed", ct: ct);

    public Task<ApiResult<List<PdfPrinterDto>>> GetAdminPdfPrintersAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<PdfPrinterDto>>(HttpMethod.Get, $"api/admin/pdf-printers?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<PdfPrinterDto>> CreateAdminPdfPrinterAsync(SavePdfPrinterRequest req, CancellationToken ct = default) =>
        SendAsync<PdfPrinterDto>(HttpMethod.Post, "api/admin/pdf-printers", req, ct);

    public Task<ApiResult<PdfPrinterDto>> UpdateAdminPdfPrinterAsync(long id, SavePdfPrinterRequest req, CancellationToken ct = default) =>
        SendAsync<PdfPrinterDto>(HttpMethod.Put, $"api/admin/pdf-printers/{id}", req, ct);

    public Task<ApiResult<PdfPrinterDto>> SetAdminPdfPrinterActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<PdfPrinterDto>(HttpMethod.Post, $"api/admin/pdf-printers/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    public Task<ApiResult<List<ZebraPrinterDto>>> GetAdminZebraPrintersAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<ZebraPrinterDto>>(HttpMethod.Get, $"api/admin/zebra-printers?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<ZebraPrinterDto>> CreateAdminZebraPrinterAsync(SaveZebraPrinterRequest req, CancellationToken ct = default) =>
        SendAsync<ZebraPrinterDto>(HttpMethod.Post, "api/admin/zebra-printers", req, ct);

    public Task<ApiResult<ZebraPrinterDto>> UpdateAdminZebraPrinterAsync(long id, SaveZebraPrinterRequest req, CancellationToken ct = default) =>
        SendAsync<ZebraPrinterDto>(HttpMethod.Put, $"api/admin/zebra-printers/{id}", req, ct);

    public Task<ApiResult<ZebraPrinterDto>> SetAdminZebraPrinterActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<ZebraPrinterDto>(HttpMethod.Post, $"api/admin/zebra-printers/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    public Task<ApiResult<ZebraProbeVm>> TestAdminZebraPrinterAsync(long id, CancellationToken ct = default) =>
        SendAsync<ZebraProbeVm>(HttpMethod.Post, $"api/admin/zebra-printers/{id}/test", ct: ct);

    public Task<ApiResult<LabelLayoutView>> GetSpecimenLabelLayoutAsync(CancellationToken ct = default) =>
        SendAsync<LabelLayoutView>(HttpMethod.Get, "api/admin/label-layouts/specimen", ct: ct);

    public Task<ApiResult<LabelLayoutView>> SaveSpecimenLabelLayoutAsync(LabelLayoutDocument document, CancellationToken ct = default) =>
        SendAsync<LabelLayoutView>(HttpMethod.Put, "api/admin/label-layouts/specimen", document, ct);

    public Task<ApiResult<LabelLayoutView>> GetPtagLabelLayoutAsync(CancellationToken ct = default) =>
        SendAsync<LabelLayoutView>(HttpMethod.Get, "api/admin/label-layouts/ptag", ct: ct);

    public Task<ApiResult<LabelLayoutView>> SavePtagLabelLayoutAsync(LabelLayoutDocument document, CancellationToken ct = default) =>
        SendAsync<LabelLayoutView>(HttpMethod.Put, "api/admin/label-layouts/ptag", document, ct);

    public Task<ApiResult<List<BloodSupplierRefDto>>> GetBloodSuppliersAsync(CancellationToken ct = default) =>
        SendAsync<List<BloodSupplierRefDto>>(HttpMethod.Get, "api/reference/blood-suppliers", ct: ct);

    public Task<ApiResult<List<BloodSupplierDto>>> GetAdminBloodSuppliersAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<BloodSupplierDto>>(HttpMethod.Get, $"api/admin/blood-suppliers?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<BloodSupplierDto>> CreateAdminBloodSupplierAsync(SaveBloodSupplierRequest req, CancellationToken ct = default) =>
        SendAsync<BloodSupplierDto>(HttpMethod.Post, "api/admin/blood-suppliers", req, ct);

    public Task<ApiResult<BloodSupplierDto>> UpdateAdminBloodSupplierAsync(long id, SaveBloodSupplierRequest req, CancellationToken ct = default) =>
        SendAsync<BloodSupplierDto>(HttpMethod.Put, $"api/admin/blood-suppliers/{id}", req, ct);

    public Task<ApiResult<BloodSupplierDto>> SetAdminBloodSupplierActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<BloodSupplierDto>(HttpMethod.Post, $"api/admin/blood-suppliers/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    public Task<ApiResult<List<AutoThawProductDto>>> GetAdminAutoThawProductsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<AutoThawProductDto>>(HttpMethod.Get, $"api/admin/auto-thaw-products?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<AutoThawProductDto>> CreateAdminAutoThawProductAsync(SaveAutoThawProductRequest req, CancellationToken ct = default) =>
        SendAsync<AutoThawProductDto>(HttpMethod.Post, "api/admin/auto-thaw-products", req, ct);

    public Task<ApiResult<AutoThawProductDto>> SetAdminAutoThawProductActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<AutoThawProductDto>(HttpMethod.Post, $"api/admin/auto-thaw-products/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    public Task<ApiResult<List<OrderingLocationDto>>> GetAdminLocationsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<OrderingLocationDto>>(HttpMethod.Get, $"api/admin/locations?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<OrderingLocationDto>> CreateAdminLocationAsync(SaveOrderingLocationRequest req, CancellationToken ct = default) =>
        SendAsync<OrderingLocationDto>(HttpMethod.Post, "api/admin/locations", req, ct);

    public Task<ApiResult<OrderingLocationDto>> UpdateAdminLocationAsync(long id, SaveOrderingLocationRequest req, CancellationToken ct = default) =>
        SendAsync<OrderingLocationDto>(HttpMethod.Put, $"api/admin/locations/{id}", req, ct);

    public Task<ApiResult<OrderingLocationDto>> SetAdminLocationActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<OrderingLocationDto>(HttpMethod.Post, $"api/admin/locations/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    // ---- Admin: Inventory storage locations ----
    public Task<ApiResult<List<InventoryLocationAdminDto>>> GetAdminInventoryLocationsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<InventoryLocationAdminDto>>(HttpMethod.Get, $"api/admin/inventory-locations?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<InventoryLocationAdminDto>> CreateAdminInventoryLocationAsync(SaveInventoryLocationRequest req, CancellationToken ct = default) =>
        SendAsync<InventoryLocationAdminDto>(HttpMethod.Post, "api/admin/inventory-locations", req, ct);

    public Task<ApiResult<InventoryLocationAdminDto>> UpdateAdminInventoryLocationAsync(long id, SaveInventoryLocationRequest req, CancellationToken ct = default) =>
        SendAsync<InventoryLocationAdminDto>(HttpMethod.Put, $"api/admin/inventory-locations/{id}", req, ct);

    public Task<ApiResult<InventoryLocationAdminDto>> SetAdminInventoryLocationActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<InventoryLocationAdminDto>(HttpMethod.Post, $"api/admin/inventory-locations/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    // ---- Admin: Facility policy ----
    public Task<ApiResult<List<FacilityPolicyDto>>> GetAdminFacilityPoliciesAsync(CancellationToken ct = default) =>
        SendAsync<List<FacilityPolicyDto>>(HttpMethod.Get, "api/admin/facility-policies", ct: ct);

    public Task<ApiResult<FacilityPolicyDto>> UpdateAdminFacilityPolicyAsync(long id, SaveFacilityPolicyRequest req, CancellationToken ct = default) =>
        SendAsync<FacilityPolicyDto>(HttpMethod.Put, $"api/admin/facility-policies/{id}", req, ct);

    public Task<ApiResult<CrossmatchSettingsDto>> GetAdminCrossmatchSettingsAsync(CancellationToken ct = default) =>
        SendAsync<CrossmatchSettingsDto>(HttpMethod.Get, "api/admin/crossmatch-settings", ct: ct);

    public Task<ApiResult<CrossmatchSettingsDto>> UpdateAdminCrossmatchSettingsAsync(SaveCrossmatchSettingsRequest req, CancellationToken ct = default) =>
        SendAsync<CrossmatchSettingsDto>(HttpMethod.Put, "api/admin/crossmatch-settings", req, ct);

    // ---- Admin: Compatibility tables ----
    public Task<ApiResult<List<CompatibilityRuleVersionDto>>> GetAdminCompatibilityVersionsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<CompatibilityRuleVersionDto>>(HttpMethod.Get, $"api/admin/compatibility-rule-versions?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<List<CompatibilityRuleDefinition>>> GetAdminCompatibilityCatalogAsync(CancellationToken ct = default) =>
        SendAsync<List<CompatibilityRuleDefinition>>(HttpMethod.Get, "api/admin/compatibility-rule-versions/catalog", ct: ct);

    public Task<ApiResult<List<CompatibilityRuleDto>>> GetAdminCompatibilityRulesAsync(long versionId, CancellationToken ct = default) =>
        SendAsync<List<CompatibilityRuleDto>>(HttpMethod.Get, $"api/admin/compatibility-rule-versions/{versionId}/rules", ct: ct);

    public Task<ApiResult<CompatibilityRuleVersionDto>> CreateAdminCompatibilityVersionAsync(SaveCompatibilityRuleVersionRequest req, CancellationToken ct = default) =>
        SendAsync<CompatibilityRuleVersionDto>(HttpMethod.Post, "api/admin/compatibility-rule-versions", req, ct);

    public Task<ApiResult<CompatibilityRuleVersionDto>> UpdateAdminCompatibilityVersionAsync(long id, SaveCompatibilityRuleVersionRequest req, CancellationToken ct = default) =>
        SendAsync<CompatibilityRuleVersionDto>(HttpMethod.Put, $"api/admin/compatibility-rule-versions/{id}", req, ct);

    public Task<ApiResult<CompatibilityRuleVersionDto>> ActivateAdminCompatibilityVersionAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<CompatibilityRuleVersionDto>(HttpMethod.Post, $"api/admin/compatibility-rule-versions/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<CompatibilityRuleVersionDto>> RetireAdminCompatibilityVersionAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<CompatibilityRuleVersionDto>(HttpMethod.Post, $"api/admin/compatibility-rule-versions/{id}/retire", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<CompatibilityRuleDto>> CreateAdminCompatibilityRuleAsync(long versionId, SaveCompatibilityRuleRequest req, CancellationToken ct = default) =>
        SendAsync<CompatibilityRuleDto>(HttpMethod.Post, $"api/admin/compatibility-rule-versions/{versionId}/rules", req, ct);

    public Task<ApiResult<CompatibilityRuleDto>> UpdateAdminCompatibilityRuleAsync(long id, SaveCompatibilityRuleRequest req, CancellationToken ct = default) =>
        SendAsync<CompatibilityRuleDto>(HttpMethod.Put, $"api/admin/compatibility-rules/{id}", req, ct);

    public Task<ApiResult<CompatibilityRuleDto>> SetAdminCompatibilityRuleActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<CompatibilityRuleDto>(HttpMethod.Post, $"api/admin/compatibility-rules/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    // ---- Admin: Test/service billing ----
    public Task<ApiResult<List<TestServiceBillingDto>>> GetAdminTestServiceBillingsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<TestServiceBillingDto>>(HttpMethod.Get, $"api/admin/test-service-billings?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<TestServiceBillingDto>> CreateAdminTestServiceBillingAsync(SaveTestServiceBillingRequest req, CancellationToken ct = default) =>
        SendAsync<TestServiceBillingDto>(HttpMethod.Post, "api/admin/test-service-billings", req, ct);

    public Task<ApiResult<TestServiceBillingDto>> UpdateAdminTestServiceBillingAsync(long id, SaveTestServiceBillingRequest req, CancellationToken ct = default) =>
        SendAsync<TestServiceBillingDto>(HttpMethod.Put, $"api/admin/test-service-billings/{id}", req, ct);

    public Task<ApiResult<TestServiceBillingDto>> SetAdminTestServiceBillingActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<TestServiceBillingDto>(HttpMethod.Post, $"api/admin/test-service-billings/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    // ---- Admin: Product billing ----
    public Task<ApiResult<List<ActionDefinitionDto>>> GetAdminActionsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<ActionDefinitionDto>>(HttpMethod.Get, $"api/admin/actions?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<ActionDefinitionDto>> CreateAdminActionAsync(SaveActionDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<ActionDefinitionDto>(HttpMethod.Post, "api/admin/actions", req, ct);

    public Task<ApiResult<ActionDefinitionDto>> UpdateAdminActionAsync(long id, SaveActionDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<ActionDefinitionDto>(HttpMethod.Put, $"api/admin/actions/{id}", req, ct);

    public Task<ApiResult<ActionDefinitionDto>> SetAdminActionActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<ActionDefinitionDto>(HttpMethod.Post, $"api/admin/actions/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    public Task<ApiResult<List<ActionBillingDto>>> GetAdminActionBillingsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<ActionBillingDto>>(HttpMethod.Get, $"api/admin/action-billings?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<ActionBillingDto>> CreateAdminActionBillingAsync(SaveActionBillingRequest req, CancellationToken ct = default) =>
        SendAsync<ActionBillingDto>(HttpMethod.Post, "api/admin/action-billings", req, ct);

    public Task<ApiResult<ActionBillingDto>> UpdateAdminActionBillingAsync(long id, SaveActionBillingRequest req, CancellationToken ct = default) =>
        SendAsync<ActionBillingDto>(HttpMethod.Put, $"api/admin/action-billings/{id}", req, ct);

    public Task<ApiResult<ActionBillingDto>> SetAdminActionBillingActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<ActionBillingDto>(HttpMethod.Post, $"api/admin/action-billings/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    public Task<ApiResult<List<ProductBillingDto>>> GetAdminProductBillingsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<ProductBillingDto>>(HttpMethod.Get, $"api/admin/product-billings?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<ProductBillingDto>> CreateAdminProductBillingAsync(SaveProductBillingRequest req, CancellationToken ct = default) =>
        SendAsync<ProductBillingDto>(HttpMethod.Post, "api/admin/product-billings", req, ct);

    public Task<ApiResult<ProductBillingDto>> UpdateAdminProductBillingAsync(long id, SaveProductBillingRequest req, CancellationToken ct = default) =>
        SendAsync<ProductBillingDto>(HttpMethod.Put, $"api/admin/product-billings/{id}", req, ct);

    public Task<ApiResult<ProductBillingDto>> SetAdminProductBillingActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<ProductBillingDto>(HttpMethod.Post, $"api/admin/product-billings/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    // ---- Admin: Charge codes ----
    public Task<ApiResult<List<ChargeCodeDto>>> GetAdminChargeCodesAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<ChargeCodeDto>>(HttpMethod.Get, $"api/admin/charge-codes?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<ChargeCodeDto>> CreateAdminChargeCodeAsync(SaveChargeCodeRequest req, CancellationToken ct = default) =>
        SendAsync<ChargeCodeDto>(HttpMethod.Post, "api/admin/charge-codes", req, ct);

    public Task<ApiResult<ChargeCodeDto>> UpdateAdminChargeCodeAsync(long id, SaveChargeCodeRequest req, CancellationToken ct = default) =>
        SendAsync<ChargeCodeDto>(HttpMethod.Put, $"api/admin/charge-codes/{id}", req, ct);

    public Task<ApiResult<ChargeCodeDto>> SetAdminChargeCodeActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<ChargeCodeDto>(HttpMethod.Post, $"api/admin/charge-codes/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    // ---- Admin: Charge rules ----
    public Task<ApiResult<List<ChargeRuleDto>>> GetAdminChargeRulesAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<ChargeRuleDto>>(HttpMethod.Get, $"api/admin/charge-rules?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<ChargeRuleDto>> CreateAdminChargeRuleAsync(SaveChargeRuleRequest req, CancellationToken ct = default) =>
        SendAsync<ChargeRuleDto>(HttpMethod.Post, "api/admin/charge-rules", req, ct);

    public Task<ApiResult<ChargeRuleDto>> UpdateAdminChargeRuleAsync(long id, SaveChargeRuleRequest req, CancellationToken ct = default) =>
        SendAsync<ChargeRuleDto>(HttpMethod.Put, $"api/admin/charge-rules/{id}", req, ct);

    public Task<ApiResult<ChargeRuleDto>> SetAdminChargeRuleActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<ChargeRuleDto>(HttpMethod.Post, $"api/admin/charge-rules/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    // ---- Admin: Products ----
    public Task<ApiResult<List<ProductAttributeDto>>> GetProductAttributesAsync(CancellationToken ct = default) =>
        SendAsync<List<ProductAttributeDto>>(HttpMethod.Get, "api/admin/products/attributes", ct: ct);

    public Task<ApiResult<List<ProductDefinitionDto>>> GetAdminProductsAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<ProductDefinitionDto>>(HttpMethod.Get, $"api/admin/products?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<ProductDefinitionDto>> GetAdminProductAsync(long id, CancellationToken ct = default) =>
        SendAsync<ProductDefinitionDto>(HttpMethod.Get, $"api/admin/products/{id}", ct: ct);

    public Task<ApiResult<ProductDefinitionDto>> CreateAdminProductAsync(SaveProductDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<ProductDefinitionDto>(HttpMethod.Post, "api/admin/products", req, ct);

    public Task<ApiResult<ProductDefinitionDto>> UpdateAdminProductAsync(long id, SaveProductDefinitionRequest req, CancellationToken ct = default) =>
        SendAsync<ProductDefinitionDto>(HttpMethod.Put, $"api/admin/products/{id}", req, ct);

    public Task<ApiResult<ProductDefinitionDto>> ActivateAdminProductAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<ProductDefinitionDto>(HttpMethod.Post, $"api/admin/products/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<ProductDefinitionDto>> DeactivateAdminProductAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<ProductDefinitionDto>(HttpMethod.Post, $"api/admin/products/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    // ---- Inventory: Modifications ----
    public Task<ApiResult<List<EligibleModificationDto>>> GetEligibleModificationsAsync(long unitId, CancellationToken ct = default) =>
        SendAsync<List<EligibleModificationDto>>(HttpMethod.Get, $"api/inventory/units/{unitId}/eligible-modifications", ct: ct);

    public Task<ApiResult<List<UnitModificationDto>>> GetUnitModificationHistoryAsync(long unitId, CancellationToken ct = default) =>
        SendAsync<List<UnitModificationDto>>(HttpMethod.Get, $"api/inventory/units/{unitId}/modifications", ct: ct);

    public Task<ApiResult<ModificationResultVm>> DivideUnitAsync(long unitId, PerformDivideRequest req, CancellationToken ct = default) =>
        SendAsync<ModificationResultVm>(HttpMethod.Post, $"api/inventory/units/{unitId}/modifications/divide", req, ct);

    public Task<ApiResult<ModificationResultVm>> PoolUnitsAsync(PerformPoolRequest req, CancellationToken ct = default) =>
        SendAsync<ModificationResultVm>(HttpMethod.Post, "api/inventory/modifications/pool", req, ct);

    public Task<ApiResult<ModificationResultVm>> ApplyModificationAsync(long unitId, PerformSingleModificationRequest req, CancellationToken ct = default) =>
        SendAsync<ModificationResultVm>(HttpMethod.Post, $"api/inventory/units/{unitId}/modifications/apply", req, ct);

    public Task<ApiResult<ModificationResultVm>> AliquotUnitAsync(long unitId, PerformAliquotRequest req, CancellationToken ct = default) =>
        SendAsync<ModificationResultVm>(HttpMethod.Post, $"api/inventory/units/{unitId}/modifications/aliquot", req, ct);

    public Task<ApiResult<ModificationResultVm>> ApplyBatchModificationAsync(PerformBatchModificationRequest req, CancellationToken ct = default) =>
        SendAsync<ModificationResultVm>(HttpMethod.Post, "api/inventory/modifications/batch", req, ct);

    public Task<ApiResult<List<SupplierOrderDto>>> GetSupplierOrdersAsync(CancellationToken ct = default) =>
        SendAsync<List<SupplierOrderDto>>(HttpMethod.Get, "api/inventory/supplier-orders", ct: ct);

    public Task<ApiResult<SupplierOrderDto>> CreateSupplierOrderAsync(CreateSupplierOrderRequest req, CancellationToken ct = default) =>
        SendAsync<SupplierOrderDto>(HttpMethod.Post, "api/inventory/supplier-orders", req, ct);

    public Task<ApiResult<SupplierOrderDto>> UpdateSupplierOrderAsync(long id, UpdateSupplierOrderRequest req, CancellationToken ct = default) =>
        SendAsync<SupplierOrderDto>(HttpMethod.Put, $"api/inventory/supplier-orders/{id}", req, ct);

    public Task<ApiResult<SupplierOrderDto>> SubmitSupplierOrderAsync(long id, SubmitSupplierOrderRequest req, CancellationToken ct = default) =>
        SendAsync<SupplierOrderDto>(HttpMethod.Post, $"api/inventory/supplier-orders/{id}/submit", req, ct);

    public Task<ApiResult<SupplierOrderDto>> ReceiveSupplierOrderAsync(long id, ReceiveSupplierOrderRequest req, CancellationToken ct = default) =>
        SendAsync<SupplierOrderDto>(HttpMethod.Post, $"api/inventory/supplier-orders/{id}/receive", req, ct);

    public Task<ApiResult<SupplierOrderDto>> CancelSupplierOrderAsync(long id, CancelSupplierOrderRequest req, CancellationToken ct = default) =>
        SendAsync<SupplierOrderDto>(HttpMethod.Post, $"api/inventory/supplier-orders/{id}/cancel", req, ct);

    public async Task<ApiResult<byte[]>> ExportSupplierOrderAsync(long id, string format, CancellationToken ct = default)
    {
        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync($"api/inventory/supplier-orders/{id}/export?format={Uri.EscapeDataString(format)}", ct);
        }
        catch (Exception ex)
        {
            return ApiResult<byte[]>.Fail($"Could not reach the API: {ex.Message}", 0);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(ct);
                return ApiResult<byte[]>.Fail(string.IsNullOrWhiteSpace(error) ? "Export failed." : error, (int)response.StatusCode);
            }

            return ApiResult<byte[]>.Ok(await response.Content.ReadAsByteArrayAsync(ct));
        }
    }

    public Task<ApiResult<List<ProductIndicationResultDto>>> CheckTransfusionCriteriaAsync(long patientId, PbmCheckRequest req, CancellationToken ct = default) =>
        SendAsync<List<ProductIndicationResultDto>>(HttpMethod.Post, $"api/patients/{patientId}/pbm-check", req, ct);

    public Task<ApiResult<List<PbmReviewRowDto>>> GetPbmReviewAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        SendAsync<List<PbmReviewRowDto>>(
            HttpMethod.Get,
            $"api/pbm/review?fromUtc={Uri.EscapeDataString(fromUtc.ToString("O"))}&toUtc={Uri.EscapeDataString(toUtc.ToString("O"))}",
            ct: ct);

    public Task<ApiResult<List<TransfusionIndicationCriterionDto>>> GetTransfusionCriteriaAsync(CancellationToken ct = default) =>
        SendAsync<List<TransfusionIndicationCriterionDto>>(HttpMethod.Get, "api/admin/transfusion-criteria", ct: ct);

    public Task<ApiResult<TransfusionIndicationCriterionDto>> SaveTransfusionCriterionAsync(long? id, SaveTransfusionIndicationCriterionRequest req, CancellationToken ct = default) =>
        id is long existing
            ? SendAsync<TransfusionIndicationCriterionDto>(HttpMethod.Put, $"api/admin/transfusion-criteria/{existing}", req, ct)
            : SendAsync<TransfusionIndicationCriterionDto>(HttpMethod.Post, "api/admin/transfusion-criteria", req, ct);

    public Task<ApiResult<TransfusionIndicationCriterionDto>> SetTransfusionCriterionActiveAsync(long id, bool active, CancellationToken ct = default) =>
        SendAsync<TransfusionIndicationCriterionDto>(HttpMethod.Post, $"api/admin/transfusion-criteria/{id}/{(active ? "activate" : "deactivate")}", ct: ct);

    public Task<ApiResult<MfaStatusDto>> GetMfaStatusAsync(CancellationToken ct = default) =>
        SendAsync<MfaStatusDto>(HttpMethod.Get, "api/account/mfa", ct: ct);

    public Task<ApiResult<MfaEnrollmentDto>> BeginMfaEnrollmentAsync(CancellationToken ct = default) =>
        SendAsync<MfaEnrollmentDto>(HttpMethod.Post, "api/account/mfa/begin", ct: ct);

    public Task<ApiResult<MfaStatusDto>> ConfirmMfaEnrollmentAsync(string code, CancellationToken ct = default) =>
        SendAsync<MfaStatusDto>(HttpMethod.Post, "api/account/mfa/confirm", new MfaCodeRequest(code), ct);

    public Task<ApiResult<MfaStatusDto>> DisableMfaAsync(string code, CancellationToken ct = default) =>
        SendAsync<MfaStatusDto>(HttpMethod.Post, "api/account/mfa/disable", new MfaCodeRequest(code), ct);

    public Task<ApiResult<bool>> ResetUserMfaAsync(long userId, CancellationToken ct = default) =>
        SendAsync<bool>(HttpMethod.Post, $"api/admin/users/{userId}/mfa/reset", ct: ct);

    public Task<ApiResult<DatabaseBackupStatusVm>> GetDatabaseBackupsAsync(CancellationToken ct = default) =>
        SendAsync<DatabaseBackupStatusVm>(HttpMethod.Get, "api/admin/backups", ct: ct);

    public Task<ApiResult<DatabaseBackupVm>> RunDatabaseBackupAsync(CancellationToken ct = default) =>
        SendAsync<DatabaseBackupVm>(HttpMethod.Post, "api/admin/backups", ct: ct);

    public Task<ApiResult<List<AlertDto>>> GetAlertsAsync(bool openOnly = false, CancellationToken ct = default) =>
        SendAsync<List<AlertDto>>(HttpMethod.Get, $"api/alerts?openOnly={openOnly.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<AlertCountVm>> GetOpenAlertCountAsync(CancellationToken ct = default) =>
        SendAsync<AlertCountVm>(HttpMethod.Get, "api/alerts/count", ct: ct);

    public Task<ApiResult<AlertDto>> AcknowledgeAlertAsync(long id, string? note, CancellationToken ct = default) =>
        SendAsync<AlertDto>(HttpMethod.Post, $"api/alerts/{id}/acknowledge", new AcknowledgeAlertRequest(note), ct);

    public Task<ApiResult<UtilizationReportDto>> GetUtilizationAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        SendAsync<UtilizationReportDto>(
            HttpMethod.Get,
            $"api/utilization?fromUtc={Uri.EscapeDataString(fromUtc.ToString("O"))}&toUtc={Uri.EscapeDataString(toUtc.ToString("O"))}",
            ct: ct);

    public Task<ApiResult<List<StorageLocationTemperatureDto>>> GetStorageTemperatureLocationsAsync(CancellationToken ct = default) =>
        SendAsync<List<StorageLocationTemperatureDto>>(HttpMethod.Get, "api/storage-temps/locations", ct: ct);

    public Task<ApiResult<List<StorageTemperatureReadingDto>>> GetStorageTemperatureReadingsAsync(long? locationId, int days, CancellationToken ct = default) =>
        SendAsync<List<StorageTemperatureReadingDto>>(
            HttpMethod.Get,
            locationId is long id ? $"api/storage-temps/readings?locationId={id}&days={days}" : $"api/storage-temps/readings?days={days}",
            ct: ct);

    public Task<ApiResult<StorageTemperatureReadingDto>> RecordStorageTemperatureAsync(RecordStorageTemperatureRequest req, CancellationToken ct = default) =>
        SendAsync<StorageTemperatureReadingDto>(HttpMethod.Post, "api/storage-temps/readings", req, ct);

    public Task<ApiResult<List<StorageDeviceDto>>> GetStorageDevicesAsync(CancellationToken ct = default) =>
        SendAsync<List<StorageDeviceDto>>(HttpMethod.Get, "api/storage-temps/devices", ct: ct);

    public Task<ApiResult<StorageTemperatureReportDto>> GetStorageTemperatureReportAsync(
        long? locationId, DateTime fromUtc, DateTime toUtc, bool excursionsOnly, CancellationToken ct = default) =>
        SendAsync<StorageTemperatureReportDto>(
            HttpMethod.Get,
            $"api/storage-temps/report?fromUtc={fromUtc:s}&toUtc={toUtc:s}&excursionsOnly={(excursionsOnly ? "true" : "false")}"
                + (locationId is long id ? $"&locationId={id}" : string.Empty),
            ct: ct);

    public Task<ApiResult<List<StorageTemperatureReadingDto>>> GetOpenTemperatureExcursionsAsync(CancellationToken ct = default) =>
        SendAsync<List<StorageTemperatureReadingDto>>(HttpMethod.Get, "api/storage-temps/excursions", ct: ct);

    public Task<ApiResult<List<ReagentDto>>> GetReagentsAsync(CancellationToken ct = default) =>
        SendAsync<List<ReagentDto>>(HttpMethod.Get, "api/reagents", ct: ct);

    public Task<ApiResult<ReagentDto>> SaveReagentAsync(SaveReagentRequest req, CancellationToken ct = default) =>
        SendAsync<ReagentDto>(HttpMethod.Post, "api/reagents", req, ct);

    public Task<ApiResult<List<ReagentLotDto>>> GetReagentLotsAsync(CancellationToken ct = default) =>
        SendAsync<List<ReagentLotDto>>(HttpMethod.Get, "api/reagents/lots", ct: ct);

    public Task<ApiResult<ReagentLotDto>> ReceiveReagentLotAsync(ReceiveReagentLotRequest req, CancellationToken ct = default) =>
        SendAsync<ReagentLotDto>(HttpMethod.Post, "api/reagents/lots", req, ct);

    public Task<ApiResult<ReagentLotDto>> OpenReagentLotAsync(long id, CancellationToken ct = default) =>
        SendAsync<ReagentLotDto>(HttpMethod.Post, $"api/reagents/lots/{id}/open", ct: ct);

    public Task<ApiResult<ReagentLotDto>> CloseReagentLotAsync(long id, CancellationToken ct = default) =>
        SendAsync<ReagentLotDto>(HttpMethod.Post, $"api/reagents/lots/{id}/close", ct: ct);

    public Task<ApiResult<ReagentDailyQcDto>> RecordReagentQcAsync(RecordReagentQcRequest req, CancellationToken ct = default) =>
        SendAsync<ReagentDailyQcDto>(HttpMethod.Post, "api/reagents/qc", req, ct);

    public Task<ApiResult<ReagentDailyQcDto>> ReviewReagentQcAsync(long id, CancellationToken ct = default) =>
        SendAsync<ReagentDailyQcDto>(HttpMethod.Post, $"api/reagents/qc/{id}/review", ct: ct);

    public Task<ApiResult<List<ReagentQcWorkItemDto>>> GetReagentQcWorklistAsync(CancellationToken ct = default) =>
        SendAsync<List<ReagentQcWorkItemDto>>(HttpMethod.Get, "api/reagents/worklist", ct: ct);

    public Task<ApiResult<List<StockParBoardRowDto>>> GetStockParAsync(CancellationToken ct = default) =>
        SendAsync<List<StockParBoardRowDto>>(HttpMethod.Get, "api/inventory/par", ct: ct);

    public Task<ApiResult<StockParBoardRowDto>> SaveStockParAsync(SaveStockParRequest req, CancellationToken ct = default) =>
        SendAsync<StockParBoardRowDto>(HttpMethod.Post, "api/inventory/par", req, ct);

    // ---- Admin: Modification rules ----
    public Task<ApiResult<List<ModificationRuleDto>>> GetAdminModificationRulesAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<ModificationRuleDto>>(HttpMethod.Get, $"api/admin/modification-rules?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<ModificationRuleDto>> GetAdminModificationRuleAsync(long id, CancellationToken ct = default) =>
        SendAsync<ModificationRuleDto>(HttpMethod.Get, $"api/admin/modification-rules/{id}", ct: ct);

    public Task<ApiResult<ModificationRuleDto>> CreateAdminModificationRuleAsync(SaveModificationRuleRequest req, CancellationToken ct = default) =>
        SendAsync<ModificationRuleDto>(HttpMethod.Post, "api/admin/modification-rules", req, ct);

    public Task<ApiResult<ModificationRuleDto>> UpdateAdminModificationRuleAsync(long id, SaveModificationRuleRequest req, CancellationToken ct = default) =>
        SendAsync<ModificationRuleDto>(HttpMethod.Put, $"api/admin/modification-rules/{id}", req, ct);

    public Task<ApiResult<ModificationRuleDto>> ActivateAdminModificationRuleAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<ModificationRuleDto>(HttpMethod.Post, $"api/admin/modification-rules/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<ModificationRuleDto>> DeactivateAdminModificationRuleAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<ModificationRuleDto>(HttpMethod.Post, $"api/admin/modification-rules/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    // ---- Admin: Expiration modification codes ----
    public Task<ApiResult<List<ExpirationModificationCodeDto>>> GetAdminExpirationCodesAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<ExpirationModificationCodeDto>>(HttpMethod.Get, $"api/admin/expiration-codes?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<ExpirationModificationCodeDto>> GetAdminExpirationCodeAsync(long id, CancellationToken ct = default) =>
        SendAsync<ExpirationModificationCodeDto>(HttpMethod.Get, $"api/admin/expiration-codes/{id}", ct: ct);

    public Task<ApiResult<ExpirationModificationCodeDto>> CreateAdminExpirationCodeAsync(SaveExpirationModificationCodeRequest req, CancellationToken ct = default) =>
        SendAsync<ExpirationModificationCodeDto>(HttpMethod.Post, "api/admin/expiration-codes", req, ct);

    public Task<ApiResult<ExpirationModificationCodeDto>> UpdateAdminExpirationCodeAsync(long id, SaveExpirationModificationCodeRequest req, CancellationToken ct = default) =>
        SendAsync<ExpirationModificationCodeDto>(HttpMethod.Put, $"api/admin/expiration-codes/{id}", req, ct);

    public Task<ApiResult<ExpirationModificationCodeDto>> ActivateAdminExpirationCodeAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<ExpirationModificationCodeDto>(HttpMethod.Post, $"api/admin/expiration-codes/{id}/activate", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<ExpirationModificationCodeDto>> DeactivateAdminExpirationCodeAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<ExpirationModificationCodeDto>(HttpMethod.Post, $"api/admin/expiration-codes/{id}/deactivate", new ReasonOnlyRequest(reason), ct);

    // ---- Admin: ISBT product description codes ----
    public Task<ApiResult<List<IsbtProductCodeDto>>> GetAdminIsbtProductCodesAsync(CancellationToken ct = default) =>
        SendAsync<List<IsbtProductCodeDto>>(HttpMethod.Get, "api/admin/isbt-product-codes", ct: ct);

    public Task<ApiResult<LicensedIsbtCatalogImportResult>> ImportLicensedIsbtCatalogAsync(
        LicensedIsbtCatalogImportRequest req, CancellationToken ct = default) =>
        SendAsync<LicensedIsbtCatalogImportResult>(HttpMethod.Post, "api/admin/isbt-product-codes/import-licensed", req, ct);

    public Task<ApiResult<List<IccbbaExtractFileDto>>> GetAdminIsbtExtractsAsync(CancellationToken ct = default) =>
        SendAsync<List<IccbbaExtractFileDto>>(HttpMethod.Get, "api/admin/isbt-product-codes/extracts", ct: ct);

    public Task<ApiResult<LicensedIsbtCatalogImportResult>> ImportIccbbaExtractFilesAsync(
        LicensedIsbtExtractImportRequest req, CancellationToken ct = default) =>
        SendAsync<LicensedIsbtCatalogImportResult>(HttpMethod.Post, "api/admin/isbt-product-codes/import-extract", req, ct);

    public async Task<ApiResult<LicensedIsbtCatalogImportResult>> ImportIccbbaExtractUploadAsync(
        string standardVersion,
        bool licenseAcknowledgment,
        string? reason,
        IReadOnlyList<(string FileName, string Content)> files,
        CancellationToken ct = default)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(standardVersion ?? string.Empty), "standardVersion");
        content.Add(new StringContent(licenseAcknowledgment ? "true" : "false"), "licenseAcknowledgment");
        if (!string.IsNullOrWhiteSpace(reason))
            content.Add(new StringContent(reason), "reason");
        foreach (var (fileName, text) in files)
        {
            var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(text));
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
            content.Add(fileContent, "files", fileName);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/admin/isbt-product-codes/import-extract-upload")
        {
            Content = content
        };

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, ct);
        }
        catch (Exception ex)
        {
            return ApiResult<LicensedIsbtCatalogImportResult>.Fail($"Could not reach the API: {ex.Message}", 0);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            return Parse<LicensedIsbtCatalogImportResult>(response.StatusCode, body);
        }
    }

    // ---- Admin: HL7 endpoints / interface setup ----
    public Task<ApiResult<List<Hl7EndpointDto>>> GetAdminHl7EndpointsAsync(CancellationToken ct = default) =>
        SendAsync<List<Hl7EndpointDto>>(HttpMethod.Get, "api/admin/hl7/endpoints", ct: ct);

    public Task<ApiResult<Hl7EndpointDto>> GetAdminHl7EndpointAsync(long id, CancellationToken ct = default) =>
        SendAsync<Hl7EndpointDto>(HttpMethod.Get, $"api/admin/hl7/endpoints/{id}", ct: ct);

    public Task<ApiResult<Hl7EndpointDto>> CreateAdminHl7EndpointAsync(SaveHl7EndpointRequest req, CancellationToken ct = default) =>
        SendAsync<Hl7EndpointDto>(HttpMethod.Post, "api/admin/hl7/endpoints", req, ct);

    public Task<ApiResult<Hl7EndpointDto>> UpdateAdminHl7EndpointAsync(long id, SaveHl7EndpointRequest req, CancellationToken ct = default) =>
        SendAsync<Hl7EndpointDto>(HttpMethod.Put, $"api/admin/hl7/endpoints/{id}", req, ct);

    public Task<ApiResult<Hl7EndpointDto>> SetHl7EndpointEnabledAsync(long id, bool enabled, string? reason, CancellationToken ct = default) =>
        SendAsync<Hl7EndpointDto>(HttpMethod.Post, $"api/admin/hl7/endpoints/{id}/{(enabled ? "enable" : "disable")}", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<List<InterfaceDataItemDto>>> GetAdminHl7DataItemsAsync(InterfaceType type, Hl7Direction direction, CancellationToken ct = default) =>
        SendAsync<List<InterfaceDataItemDto>>(HttpMethod.Get, $"api/admin/hl7/data-items?interfaceType={type}&direction={direction}", ct: ct);

    public Task<ApiResult<List<InterfaceVendorDto>>> GetAdminHl7VendorsAsync(InterfaceType? type = null, CancellationToken ct = default)
    {
        var qs = type is null ? "" : $"?interfaceType={type}";
        return SendAsync<List<InterfaceVendorDto>>(HttpMethod.Get, $"api/admin/hl7/vendors{qs}", ct: ct);
    }

    public Task<ApiResult<InterfaceVendorPresetDto>> GetAdminHl7VendorPresetAsync(
        string code, InterfaceType type, Hl7Direction direction, CancellationToken ct = default) =>
        SendAsync<InterfaceVendorPresetDto>(
            HttpMethod.Get,
            $"api/admin/hl7/vendors/{Uri.EscapeDataString(code)}/preset?interfaceType={type}&direction={direction}",
            ct: ct);

    public Task<ApiResult<List<InterfaceDataItemDto>>> GetAdminHl7AllDataItemsAsync(CancellationToken ct = default) =>
        SendAsync<List<InterfaceDataItemDto>>(HttpMethod.Get, "api/admin/hl7/data-items/all", ct: ct);

    public Task<ApiResult<InterfaceTranslationTableDto>> GetAdminHl7TranslationsAsync(string dataItemKey, CancellationToken ct = default) =>
        SendAsync<InterfaceTranslationTableDto>(
            HttpMethod.Get,
            $"api/admin/hl7/translations?dataItemKey={Uri.EscapeDataString(dataItemKey)}",
            ct: ct);

    public Task<ApiResult<InterfaceTranslationTableDto>> SaveAdminHl7TranslationsAsync(
        string dataItemKey, SaveInterfaceTranslationsRequest req, CancellationToken ct = default) =>
        SendAsync<InterfaceTranslationTableDto>(
            HttpMethod.Put,
            $"api/admin/hl7/translations/{Uri.EscapeDataString(dataItemKey)}",
            req,
            ct);

    // ---- Admin: Instrument interfaces ----
    public Task<ApiResult<List<InstrumentDataItemDto>>> GetAdminInstrumentDataItemsAsync(CancellationToken ct = default) =>
        SendAsync<List<InstrumentDataItemDto>>(HttpMethod.Get, "api/admin/instruments/data-items", ct: ct);

    public Task<ApiResult<List<InstrumentInterfaceDto>>> GetAdminInstrumentInterfacesAsync(CancellationToken ct = default) =>
        SendAsync<List<InstrumentInterfaceDto>>(HttpMethod.Get, "api/admin/instruments", ct: ct);

    public Task<ApiResult<InstrumentInterfaceDto>> GetAdminInstrumentInterfaceAsync(long id, CancellationToken ct = default) =>
        SendAsync<InstrumentInterfaceDto>(HttpMethod.Get, $"api/admin/instruments/{id}", ct: ct);

    public Task<ApiResult<InstrumentInterfaceDto>> CreateAdminInstrumentInterfaceAsync(SaveInstrumentInterfaceRequest req, CancellationToken ct = default) =>
        SendAsync<InstrumentInterfaceDto>(HttpMethod.Post, "api/admin/instruments", req, ct);

    public Task<ApiResult<InstrumentInterfaceDto>> UpdateAdminInstrumentInterfaceAsync(long id, SaveInstrumentInterfaceRequest req, CancellationToken ct = default) =>
        SendAsync<InstrumentInterfaceDto>(HttpMethod.Put, $"api/admin/instruments/{id}", req, ct);

    public Task<ApiResult<InstrumentInterfaceDto>> SetInstrumentInterfaceEnabledAsync(long id, bool enabled, string? reason, CancellationToken ct = default) =>
        SendAsync<InstrumentInterfaceDto>(HttpMethod.Post, $"api/admin/instruments/{id}/{(enabled ? "enable" : "disable")}", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<List<InstrumentStatusDto>>> GetInstrumentStatusAsync(CancellationToken ct = default) =>
        SendAsync<List<InstrumentStatusDto>>(HttpMethod.Get, "api/instruments/status", ct: ct);

    public Task<ApiResult<List<InstrumentLogDto>>> GetInstrumentLogsAsync(long? interfaceId = null, CancellationToken ct = default) =>
        SendAsync<List<InstrumentLogDto>>(HttpMethod.Get, interfaceId is long id ? $"api/instruments/logs?interfaceId={id}" : "api/instruments/logs", ct: ct);

    public Task<ApiResult<PagedResult<InstrumentMessageSummaryDto>>> GetInstrumentMessagesAsync(int skip, int take, CancellationToken ct = default) =>
        SendAsync<PagedResult<InstrumentMessageSummaryDto>>(HttpMethod.Get, $"api/instruments/messages?skip={skip}&take={take}", ct: ct);

    public Task<ApiResult<InstrumentMessageDetailDto>> GetInstrumentMessageAsync(long id, CancellationToken ct = default) =>
        SendAsync<InstrumentMessageDetailDto>(HttpMethod.Get, $"api/instruments/messages/{id}", ct: ct);

    public Task<ApiResult<object>> ReplayInstrumentMessageAsync(long id, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, $"api/instruments/messages/{id}/replay", ct: ct);

    public Task<ApiResult<List<string>>> GetInstrumentSimulatorAssaysAsync(CancellationToken ct = default) =>
        SendAsync<List<string>>(HttpMethod.Get, "api/instruments/simulator/assays", ct: ct);

    public Task<ApiResult<EchoSimulatorPreviewDto>> PreviewInstrumentSimulatorAsync(EchoSimulatorPreviewRequest req, CancellationToken ct = default) =>
        SendAsync<EchoSimulatorPreviewDto>(HttpMethod.Post, "api/instruments/simulator/preview", req, ct);

    public Task<ApiResult<EchoSimulatorSendResultDto>> SendInstrumentSimulatorAsync(EchoSimulatorSendRequest req, CancellationToken ct = default) =>
        SendAsync<EchoSimulatorSendResultDto>(HttpMethod.Post, "api/instruments/simulator/send", req, ct);

    // ---- Admin: Users & roles ----
    public Task<ApiResult<List<AdminUserDto>>> GetAdminUsersAsync(bool includeInactive = true, CancellationToken ct = default) =>
        SendAsync<List<AdminUserDto>>(HttpMethod.Get, $"api/admin/users?includeInactive={includeInactive.ToString().ToLowerInvariant()}", ct: ct);

    public Task<ApiResult<AdminUserDto>> GetAdminUserAsync(long id, CancellationToken ct = default) =>
        SendAsync<AdminUserDto>(HttpMethod.Get, $"api/admin/users/{id}", ct: ct);

    public Task<ApiResult<AdminUserDto>> CreateAdminUserAsync(SaveUserRequest req, CancellationToken ct = default) =>
        SendAsync<AdminUserDto>(HttpMethod.Post, "api/admin/users", req, ct);

    public Task<ApiResult<AdminUserDto>> UpdateAdminUserAsync(long id, SaveUserRequest req, CancellationToken ct = default) =>
        SendAsync<AdminUserDto>(HttpMethod.Put, $"api/admin/users/{id}", req, ct);

    public Task<ApiResult<AdminUserDto>> AssignUserRolesAsync(long id, AssignRolesRequest req, CancellationToken ct = default) =>
        SendAsync<AdminUserDto>(HttpMethod.Post, $"api/admin/users/{id}/roles", req, ct);

    public Task<ApiResult<AdminUserDto>> SetUserActiveAsync(long id, bool active, string? reason, CancellationToken ct = default) =>
        SendAsync<AdminUserDto>(HttpMethod.Post, $"api/admin/users/{id}/active", new SetActiveRequest(active, reason), ct);

    public Task<ApiResult<AdminUserDto>> SetUserLockedAsync(long id, bool locked, string? reason, CancellationToken ct = default) =>
        SendAsync<AdminUserDto>(HttpMethod.Post, $"api/admin/users/{id}/lock", new SetActiveRequest(locked, reason), ct);

    public Task<ApiResult<PasswordRulesDto>> GetPasswordRulesAsync(CancellationToken ct = default) =>
        SendAsync<PasswordRulesDto>(HttpMethod.Get, "api/account/password", ct: ct);

    public Task<ApiResult<bool>> ChangePasswordAsync(ChangePasswordRequest req, CancellationToken ct = default) =>
        SendAsync<bool>(HttpMethod.Post, "api/account/password", req, ct);

    /// <summary>Your own open sessions, or everyone's for an administrator.</summary>
    public Task<ApiResult<List<SessionDto>>> GetSessionsAsync(bool everyone, CancellationToken ct = default) =>
        SendAsync<List<SessionDto>>(HttpMethod.Get, everyone ? "api/admin/sessions" : "api/account/sessions", ct: ct);

    public Task<ApiResult<bool>> EndSessionAsync(long id, bool asAdmin, CancellationToken ct = default) =>
        SendAsync<bool>(HttpMethod.Post, $"{(asAdmin ? "api/admin/sessions" : "api/account/sessions")}/{id}/end", ct: ct);

    public Task<ApiResult<TemporaryPasswordDto>> SetTemporaryPasswordAsync(long id, string? reason, CancellationToken ct = default) =>
        SendAsync<TemporaryPasswordDto>(HttpMethod.Post, $"api/admin/users/{id}/reset-password", new ReasonOnlyRequest(reason), ct);

    public Task<ApiResult<List<AdminRoleDto>>> GetAdminRolesAsync(CancellationToken ct = default) =>
        SendAsync<List<AdminRoleDto>>(HttpMethod.Get, "api/admin/roles", ct: ct);

    public Task<ApiResult<AdminRoleDto>> GetAdminRoleAsync(long id, CancellationToken ct = default) =>
        SendAsync<AdminRoleDto>(HttpMethod.Get, $"api/admin/roles/{id}", ct: ct);

    public Task<ApiResult<AdminRoleDto>> CreateAdminRoleAsync(SaveRoleRequest req, CancellationToken ct = default) =>
        SendAsync<AdminRoleDto>(HttpMethod.Post, "api/admin/roles", req, ct);

    public Task<ApiResult<AdminRoleDto>> UpdateAdminRoleAsync(long id, SaveRoleRequest req, CancellationToken ct = default) =>
        SendAsync<AdminRoleDto>(HttpMethod.Put, $"api/admin/roles/{id}", req, ct);

    public Task<ApiResult<List<string>>> GetPermissionCodesAsync(CancellationToken ct = default) =>
        SendAsync<List<string>>(HttpMethod.Get, "api/admin/permissions", ct: ct);

    // ---- Admin: Change history ----
    public Task<ApiResult<List<ConfigHistoryDto>>> GetConfigHistoryAsync(string? entityType = null, long? entityId = null, int max = 100, CancellationToken ct = default)
    {
        var q = new List<string> { $"max={max}" };
        if (!string.IsNullOrWhiteSpace(entityType)) q.Add($"entityType={Uri.EscapeDataString(entityType)}");
        if (entityId is not null) q.Add($"entityId={entityId}");
        return SendAsync<List<ConfigHistoryDto>>(HttpMethod.Get, $"api/admin/history?{string.Join("&", q)}", ct: ct);
    }

    // ---- Reports ----
    public Task<ApiResult<List<ReportSummaryDto>>> GetReportsAsync(CancellationToken ct = default) =>
        SendAsync<List<ReportSummaryDto>>(HttpMethod.Get, "api/reports", ct: ct);

    public Task<ApiResult<ReportDetailDto>> GetReportAsync(long id, CancellationToken ct = default) =>
        SendAsync<ReportDetailDto>(HttpMethod.Get, $"api/reports/{id}", ct: ct);

    public Task<ApiResult<List<ReportSourceDefinition>>> GetReportSourcesAsync(CancellationToken ct = default) =>
        SendAsync<List<ReportSourceDefinition>>(HttpMethod.Get, "api/reports/sources", ct: ct);

    public Task<ApiResult<ReportDetailDto>> SaveReportAsync(long? id, SaveReportRequest request, CancellationToken ct = default) =>
        id is null
            ? SendAsync<ReportDetailDto>(HttpMethod.Post, "api/reports", request, ct)
            : SendAsync<ReportDetailDto>(HttpMethod.Put, $"api/reports/{id}", request, ct);

    public Task<ApiResult<ReportDetailDto>> CloneReportAsync(long id, CancellationToken ct = default) =>
        SendAsync<ReportDetailDto>(HttpMethod.Post, $"api/reports/{id}/clone", ct: ct);

    public Task<ApiResult<object>> DeleteReportAsync(long id, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Delete, $"api/reports/{id}", ct: ct);

    public Task<ApiResult<ReportResultDto>> RunReportAsync(long id, RunReportRequest request, CancellationToken ct = default) =>
        SendAsync<ReportResultDto>(HttpMethod.Post, $"api/reports/{id}/run", request, ct);

    public Task<ApiResult<ReportResultDto>> PreviewReportAsync(PreviewReportRequest request, CancellationToken ct = default) =>
        SendAsync<ReportResultDto>(HttpMethod.Post, "api/reports/preview", request, ct);

    public Task<ApiResult<object>> ValidateReportSqlAsync(string? sql, CancellationToken ct = default) =>
        SendAsync<object>(HttpMethod.Post, "api/reports/validate-sql", new SqlTextBody(sql), ct);

    public async Task<ApiResult<byte[]>> ExportReportAsync(long id, string format, RunReportRequest request, CancellationToken ct = default)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, $"api/reports/{id}/export?format={Uri.EscapeDataString(format)}")
        {
            Content = JsonContent.Create(request, request.GetType(), options: Json)
        };

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(message, ct);
        }
        catch (Exception ex)
        {
            return ApiResult<byte[]>.Fail($"Could not reach the API: {ex.Message}", 0);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(ct);
                return ApiResult<byte[]>.Fail(string.IsNullOrWhiteSpace(error) ? "Export failed." : error, (int)response.StatusCode);
            }

            return ApiResult<byte[]>.Ok(await response.Content.ReadAsByteArrayAsync(ct));
        }
    }

    private sealed record SqlTextBody(string? Sql);

    // ---- Core ----
    private async Task<ApiResult<T>> SendAsync<T>(
        HttpMethod method,
        string uri,
        object? body = null,
        CancellationToken ct = default,
        IReadOnlyDictionary<string, string>? extraHeaders = null)
    {
        using var request = new HttpRequestMessage(method, uri);
        if (body is not null)
        {
            request.Content = body as HttpContent ?? JsonContent.Create(body, body.GetType(), options: Json);
        }

        if (extraHeaders is not null)
        {
            foreach (var (k, v) in extraHeaders)
            {
                request.Headers.Remove(k);
                request.Headers.Add(k, v);
            }
        }

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, ct);
        }
        catch (Exception ex)
        {
            return ApiResult<T>.Fail($"Could not reach the API: {ex.Message}", 0);
        }

        using (response)
        {
            var content = await response.Content.ReadAsStringAsync(ct);
            return Parse<T>(response.StatusCode, content);
        }
    }

    private static ApiResult<T> Parse<T>(HttpStatusCode status, string content)
    {
        var code = (int)status;

        if (status == HttpStatusCode.UnprocessableEntity)
        {
            return ParseGate<T>(content);
        }

        if (!IsSuccess(status))
        {
            return new ApiResult<T> { Error = ExtractError(content, code), StatusCode = code, Held = code == 409 && IsHeld(content) };
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            return ApiResult<T>.Ok(default);
        }

        try
        {
            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            // Success wrapper: { data, warnings }.
            if (root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("data", out var data)
                && root.TryGetProperty("warnings", out var warns))
            {
                var value = data.Deserialize<T>(Json);
                return ApiResult<T>.Ok(value, ReadMessages(warns));
            }

            return ApiResult<T>.Ok(root.Deserialize<T>(Json));
        }
        catch (JsonException ex)
        {
            return ApiResult<T>.Fail($"Unexpected response from the API: {ex.Message}", code);
        }
    }

    private static ApiResult<T> ParseGate<T>(string content)
    {
        try
        {
            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            // Business-rule refusals ({ error, code }) also use 422 but are not safety-gate blocks.
            if (root.ValueKind == JsonValueKind.Object
                && !root.TryGetProperty("hardStops", out _)
                && !root.TryGetProperty("warnings", out _))
            {
                return ApiResult<T>.Fail(ExtractError(content, 422), 422);
            }

            var overridable = root.TryGetProperty("overridable", out var o) && o.ValueKind == JsonValueKind.True;
            var hardStops = root.TryGetProperty("hardStops", out var hs) ? ReadMessages(hs) : Array.Empty<RuleMessage>();
            var warnings = root.TryGetProperty("warnings", out var w) ? ReadMessages(w) : Array.Empty<RuleMessage>();
            return ApiResult<T>.Gate(overridable, hardStops, warnings);
        }
        catch (JsonException)
        {
            return ApiResult<T>.Fail("The action was blocked by a safety rule.", 422);
        }
    }

    private static IReadOnlyList<RuleMessage> ReadMessages(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<RuleMessage>();
        }

        var list = new List<RuleMessage>();
        foreach (var item in element.EnumerateArray())
        {
            var msgCode = item.TryGetProperty("code", out var c) ? c.GetString() ?? string.Empty : string.Empty;
            var message = item.TryGetProperty("message", out var m) ? m.GetString() ?? string.Empty : string.Empty;
            list.Add(new RuleMessage(msgCode, message));
        }

        return list;
    }

    private static string ExtractError(string content, int code)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return $"Request failed ({code}).";
        }

        try
        {
            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.String)
                {
                    return e.GetString()!;
                }

                // ProblemDetails (401/403): prefer detail, then title.
                if (root.TryGetProperty("detail", out var d) && d.ValueKind == JsonValueKind.String)
                {
                    return d.GetString()!;
                }

                if (root.TryGetProperty("title", out var t) && t.ValueKind == JsonValueKind.String)
                {
                    return t.GetString()!;
                }
            }
        }
        catch (JsonException)
        {
            // fall through
        }

        return $"Request failed ({code}).";
    }

    private static bool IsHeld(string content)
    {
        try
        {
            using var doc = JsonDocument.Parse(content);
            return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("heldChangeId", out var id) && id.ValueKind == JsonValueKind.Number;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool IsSuccess(HttpStatusCode status) => (int)status is >= 200 and < 300;
}
