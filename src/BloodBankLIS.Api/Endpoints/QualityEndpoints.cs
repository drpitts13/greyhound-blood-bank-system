using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Audit;
using BloodBankLIS.Application.Quality;
using BloodBankLIS.Application.Reporting;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Reporting;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.HL7.Messaging;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>Corrective action, equipment, competency, reagent trends, indicators, hemovigilance, stored files, interface health, and the audit check.</summary>
public static class QualityEndpoints
{
    public static void MapQualityEndpoints(this WebApplication app)
    {
        var capa = app.MapGroup("/api/deviations").WithTags("Quality").RequireAuthenticatedUser().RequirePermission(PermissionCodes.DeviationManage);
        capa.MapGet("/plans", async (DeviationCapaService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        capa.MapPut("/{id:long}/plan", async (long id, SaveDeviationPlanRequest request, DeviationCapaService service, CancellationToken ct) =>
            EndpointResults.From(await service.SavePlanAsync(id, request, ct), d => new { d.Id }));
        capa.MapPost("/{id:long}/tasks", async (long id, AddDeviationTaskRequest request, DeviationCapaService service, CancellationToken ct) =>
            EndpointResults.From(await service.AddTaskAsync(id, request, ct), t => new { t.Id }));
        capa.MapPost("/tasks/{id:long}/done", async (long id, ReasonBody request, DeviationCapaService service, CancellationToken ct) =>
            EndpointResults.From(await service.EndTaskAsync(id, cancel: false, request.Reason, ct), t => new { t.Id }));
        capa.MapPost("/tasks/{id:long}/cancel", async (long id, ReasonBody request, DeviationCapaService service, CancellationToken ct) =>
            EndpointResults.From(await service.EndTaskAsync(id, cancel: true, request.Reason, ct), t => new { t.Id }));
        capa.MapPost("/{id:long}/effectiveness", async (long id, RecordEffectivenessRequest request, DeviationCapaService service, CancellationToken ct) =>
            EndpointResults.From(await service.RecordEffectivenessAsync(id, request, ct), d => new { d.Id }));

        var equipment = app.MapGroup("/api/equipment").WithTags("Quality").RequireAuthenticatedUser();
        equipment.MapGet("/", async (EquipmentService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        equipment.MapGet("/{id:long}/work", async (long id, EquipmentService service, CancellationToken ct) => Results.Ok(await service.HistoryAsync(id, ct)));
        equipment.MapPost("/{id:long}/work", async (long id, RecordEquipmentWorkRequest request, EquipmentService service, CancellationToken ct) =>
            EndpointResults.From(await service.RecordAsync(id, request, ct), w => new { w.Id })).RequireAnyPermission(PermissionCodes.ResultEnter, PermissionCodes.DeviationManage, PermissionCodes.AdminConfigEdit);
        equipment.MapPost("/", async (SaveEquipmentRequest request, EquipmentService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveAsync(null, request, ct), i => new { i.Id })).RequireAnyPermission(PermissionCodes.DeviationManage, PermissionCodes.AdminConfigEdit);
        equipment.MapPut("/{id:long}", async (long id, SaveEquipmentRequest request, EquipmentService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveAsync(id, request, ct), i => new { i.Id })).RequireAnyPermission(PermissionCodes.DeviationManage, PermissionCodes.AdminConfigEdit);
        equipment.MapPost("/{id:long}/tasks", async (long id, SaveEquipmentTaskRequest request, EquipmentService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveTaskAsync(id, null, request, ct), t => new { t.Id })).RequireAnyPermission(PermissionCodes.DeviationManage, PermissionCodes.AdminConfigEdit);
        equipment.MapPut("/{id:long}/tasks/{taskId:long}", async (long id, long taskId, SaveEquipmentTaskRequest request, EquipmentService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveTaskAsync(id, taskId, request, ct), t => new { t.Id })).RequireAnyPermission(PermissionCodes.DeviationManage, PermissionCodes.AdminConfigEdit);
        equipment.MapPost("/{id:long}/status", async (long id, SetEquipmentStatusRequest request, EquipmentService service, CancellationToken ct) =>
            EndpointResults.From(await service.SetStatusAsync(id, request, ct), i => new { i.Id })).RequireAnyPermission(PermissionCodes.DeviationManage, PermissionCodes.AdminConfigEdit);

        // Everyone sees their own assessments. Seeing or changing other people's needs one of these.
        string[] staff = [PermissionCodes.DeviationManage, PermissionCodes.AdminUsersManage];
        var competency = app.MapGroup("/api/competency").WithTags("Quality").RequireAuthenticatedUser();
        competency.MapGet("/mine", async (CompetencyService service, ICurrentUser me, CancellationToken ct) => Results.Ok(await service.StatusAsync(me.UserName, ct)));
        competency.MapGet("/mine/history", async (CompetencyService service, ICurrentUser me, CancellationToken ct) => Results.Ok(await service.HistoryAsync(me.UserName, ct)));
        competency.MapGet("/", async (CompetencyService service, CancellationToken ct) => Results.Ok(await service.StatusAsync(null, ct))).RequireAnyPermission(staff);
        competency.MapGet("/history", async (string userName, CompetencyService service, CancellationToken ct) => Results.Ok(await service.HistoryAsync(userName, ct))).RequireAnyPermission(staff);
        competency.MapGet("/definitions", async (CompetencyService service, CancellationToken ct) => Results.Ok(await service.ListDefinitionsAsync(ct))).RequireAnyPermission(staff);
        competency.MapPost("/definitions", async (SaveCompetencyRequest request, CompetencyService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveDefinitionAsync(null, request, ct), d => new { d.Id })).RequireAnyPermission(staff);
        competency.MapPut("/definitions/{id:long}", async (long id, SaveCompetencyRequest request, CompetencyService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveDefinitionAsync(id, request, ct), d => new { d.Id })).RequireAnyPermission(staff);
        competency.MapPost("/definitions/{id:long}/assign", async (long id, AssignCompetencyRequest request, CompetencyService service, CancellationToken ct) =>
            EndpointResults.From(await service.AssignAsync(id, request, ct), d => new { d.Id })).RequireAnyPermission(staff);
        competency.MapPost("/records", async (RecordCompetencyRequest request, CompetencyService service, CancellationToken ct) =>
            EndpointResults.From(await service.RecordAsync(request, ct), r => new { r.Id })).RequireAnyPermission(staff);
        competency.MapPost("/records/{id:long}/void", async (long id, ReasonBody request, CompetencyService service, CancellationToken ct) =>
            EndpointResults.From(await service.VoidAsync(id, request.Reason, ct), r => new { r.Id })).RequireAnyPermission(staff);

        var trends = app.MapGroup("/api/reagents").WithTags("Quality").RequireAuthenticatedUser();
        trends.MapGet("/{id:long}/trend", async (long id, int? days, ReagentTrendService service, CancellationToken ct) => Results.Ok(await service.GetAsync(id, days ?? 90, ct)));
        trends.MapPost("/lot-comparisons", async (RecordLotComparisonRequest request, ReagentTrendService service, CancellationToken ct) =>
            EndpointResults.From(await service.CompareAsync(request, ct), c => new { c.Id })).RequirePermission(PermissionCodes.ResultEnter);

        var indicators = app.MapGroup("/api/quality-indicators").WithTags("Quality").RequireAuthenticatedUser();
        indicators.MapGet("/", async (int? months, QualityIndicatorService service, CancellationToken ct) => Results.Ok(await service.GetAsync(months ?? 12, ct)))
            .RequireAnyPermission(PermissionCodes.ReportRun, PermissionCodes.DeviationManage);
        indicators.MapPut("/{indicator}/target", async (QualityIndicator indicator, SaveQualityTargetRequest request, QualityIndicatorService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveTargetAsync(indicator, request.Target, ct), i => new { indicator = i })).RequireAnyPermission(PermissionCodes.DeviationManage, PermissionCodes.AdminConfigEdit);

        var hemovigilance = app.MapGroup("/api/hemovigilance").WithTags("Quality").RequireAuthenticatedUser().RequirePermission(PermissionCodes.ReactionInvestigate);
        hemovigilance.MapGet("/", async (DateOnly from, DateOnly to, HemovigilanceService service, CancellationToken ct) => Results.Ok(await service.SummaryAsync(from, to, ct)));
        hemovigilance.MapGet("/export", async (DateOnly from, DateOnly to, bool? cases, HemovigilanceService service, CancellationToken ct) =>
            Results.File(await service.ExportAsync(from, to, cases ?? false, ct), CsvFormat.ContentType, $"hemovigilance-{(cases == true ? "cases" : "summary")}-{from:yyyyMMdd}-{to:yyyyMMdd}.csv"));
        hemovigilance.MapGet("/terms", async (HemovigilanceService service, CancellationToken ct) => Results.Ok(await service.ListTermsAsync(ct)));
        hemovigilance.MapPost("/terms", async (SaveHemovigilanceTermRequest request, HemovigilanceService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveTermAsync(null, request, ct), t => new { t.Id })).RequirePermission(PermissionCodes.AdminConfigEdit);
        hemovigilance.MapPut("/terms/{id:long}", async (long id, SaveHemovigilanceTermRequest request, HemovigilanceService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveTermAsync(id, request, ct), t => new { t.Id })).RequirePermission(PermissionCodes.AdminConfigEdit);
        hemovigilance.MapPut("/cases/{id:long}", async (long id, ClassifyReactionRequest request, HemovigilanceService service, CancellationToken ct) =>
            EndpointResults.From(await service.ClassifyAsync(id, request, ct), r => new { r.Id }));

        var schedules = app.MapGroup("/api/report-schedules").WithTags("Reports").RequireAuthenticatedUser();
        schedules.MapGet("/", async (ReportScheduleService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct))).RequireAnyPermission(PermissionCodes.ReportRun, PermissionCodes.ReportDesign);
        schedules.MapGet("/files", async (ReportScheduleService service, CancellationToken ct) => Results.Ok(await service.ListFilesAsync(ct))).RequireAnyPermission(PermissionCodes.ReportRun, PermissionCodes.ReportDesign);
        schedules.MapGet("/files/{id:long}", async (long id, ReportScheduleService service, CancellationToken ct) => File(await service.OpenAsync(id, StoredReportKind.Report, ct)))
            .RequireAnyPermission(PermissionCodes.ReportRun, PermissionCodes.ReportDesign);
        schedules.MapPost("/", async (SaveReportScheduleRequest request, ReportScheduleService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveAsync(null, request, ct), s => new { s.Id })).RequirePermission(PermissionCodes.ReportDesign);
        schedules.MapPut("/{id:long}", async (long id, SaveReportScheduleRequest request, ReportScheduleService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveAsync(id, request, ct), s => new { s.Id })).RequirePermission(PermissionCodes.ReportDesign);
        schedules.MapPost("/{id:long}/run", async (long id, ReportScheduleService service, CancellationToken ct) =>
            EndpointResults.From(await service.RunAsync(id, ct), s => new { s.Id })).RequirePermission(PermissionCodes.ReportDesign);

        var packet = app.MapGroup("/api/downtime-packet").WithTags("Reports").RequireAuthenticatedUser().RequireAnyPermission(PermissionCodes.ResultEnter, PermissionCodes.IssueCreate, PermissionCodes.AuditRead);
        packet.MapGet("/", async (DowntimePacketService service, CancellationToken ct) => Results.Ok(await service.StatusAsync(ct)));
        packet.MapPost("/", async (DowntimePacketService service, CancellationToken ct) => EndpointResults.From(await service.BuildAsync(ct), f => f));
        packet.MapGet("/{id:long}", async (long id, ReportScheduleService service, CancellationToken ct) => File(await service.OpenAsync(id, StoredReportKind.DowntimePacket, ct)));

        var health = app.MapGroup("/api/hl7/health").WithTags("HL7 Interface").RequireAuthenticatedUser().RequirePermission(PermissionCodes.Hl7Manage);
        health.MapGet("/", async (InterfaceHealthService service, CancellationToken ct) => Results.Ok(await service.GetAsync(ct)));
        health.MapPost("/send-again", async (long? endpointId, InterfaceHealthService service, CancellationToken ct) => EndpointResults.From(await service.SendAgainAsync(endpointId, ct), n => new { queued = n }));

        var chain = app.MapGroup("/api/audit-chain").WithTags("Audit").RequireAuthenticatedUser().RequirePermission(PermissionCodes.AuditRead);
        chain.MapGet("/", async (AuditChainService service, CancellationToken ct) => Results.Ok(await service.StatusAsync(ct)));
        chain.MapPost("/", async (AuditChainService service, CancellationToken ct) => Results.Ok(await service.CheckAsync(ct)));
    }

    private static IResult File(Domain.Entities.StoredReport? file) => file is null ? Results.NotFound(new { error = "File not found." }) : Results.File(file.Content, file.ContentType, file.FileName);
}
