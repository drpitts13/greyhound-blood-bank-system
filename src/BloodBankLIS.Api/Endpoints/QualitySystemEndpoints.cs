using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Quality;
using BloodBankLIS.Application.Reporting;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>Controlled procedures, proficiency testing, inspections, and the transfusion use and workload reports.</summary>
public static class QualitySystemEndpoints
{
    public static void MapQualitySystemEndpoints(this WebApplication app)
    {
        var procedures = app.MapGroup("/api/procedures").WithTags("Quality").RequireAuthenticatedUser();
        procedures.MapGet("/", async (ProcedureService service, CancellationToken ct) => Results.Ok(await service.ListAsync(false, ct)));
        procedures.MapPost("/versions/{id:long}/sign", async (long id, SignProcedureRequest request, ProcedureService service, CancellationToken ct) => EndpointResults.From(await service.SignAsync(id, request, ct), x => new { x.Id }));
        var manage = app.MapGroup("/api/procedures").WithTags("Quality").RequireAuthenticatedUser().RequirePermission(PermissionCodes.DeviationManage);
        manage.MapGet("/all", async (ProcedureService service, CancellationToken ct) => Results.Ok(await service.ListAsync(true, ct)));
        manage.MapPost("/", async (SaveProcedureRequest request, ProcedureService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(null, request, ct), x => new { x.Id }));
        manage.MapPut("/{id:long}", async (long id, SaveProcedureRequest request, ProcedureService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(id, request, ct), x => new { x.Id }));
        manage.MapPost("/{id:long}/versions", async (long id, string label, string change, string fileName, HttpRequest http, ProcedureService service, CancellationToken ct) =>
        {
            if (http.ContentLength > RecordFileRule.MaxBytes) return Results.BadRequest(new { error = "The file is larger than 10 MB." });
            using var body = new MemoryStream();
            await http.Body.CopyToAsync(body, ct);
            return EndpointResults.From(await service.AddVersionAsync(id, label, change, fileName, body.ToArray(), ct), x => new { x.Id });
        }).WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(RecordFileRule.MaxBytes + 1024));
        manage.MapPost("/versions/{id:long}/approve", async (long id, ApproveProcedureRequest request, ProcedureService service, CancellationToken ct) => EndpointResults.From(await service.ApproveAsync(id, request, ct), x => new { x.Id }));
        manage.MapPost("/versions/{id:long}/withdraw", async (long id, ReasonBody request, ProcedureService service, CancellationToken ct) => EndpointResults.From(await service.WithdrawAsync(id, request.Reason, ct), x => new { x.Id }));
        manage.MapPost("/versions/{id:long}/review", async (long id, ProcedureService service, CancellationToken ct) => EndpointResults.From(await service.ReviewAsync(id, ct), x => new { x.Id }));

        var surveys = app.MapGroup("/api/proficiency").WithTags("Quality").RequireAuthenticatedUser().RequireAnyPermission(PermissionCodes.DeviationManage, PermissionCodes.ResultEnter, PermissionCodes.ResultVerify);
        surveys.MapGet("/", async (ProficiencyService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        surveys.MapPost("/", async (SaveSurveyRequest request, ProficiencyService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(null, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.DeviationManage);
        surveys.MapPut("/{id:long}", async (long id, SaveSurveyRequest request, ProficiencyService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(id, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.DeviationManage);
        surveys.MapPost("/{id:long}/results", async (long id, SaveProficiencyResultRequest request, ProficiencyService service, CancellationToken ct) => EndpointResults.From(await service.SaveResultAsync(id, null, request, ct), x => new { x.Id })).RequireAnyPermission(PermissionCodes.DeviationManage, PermissionCodes.ResultEnter);
        surveys.MapPut("/{id:long}/results/{resultId:long}", async (long id, long resultId, SaveProficiencyResultRequest request, ProficiencyService service, CancellationToken ct) => EndpointResults.From(await service.SaveResultAsync(id, resultId, request, ct), x => new { x.Id })).RequireAnyPermission(PermissionCodes.DeviationManage, PermissionCodes.ResultEnter);
        surveys.MapPost("/{id:long}/submit", async (long id, ProficiencyService service, CancellationToken ct) => EndpointResults.From(await service.SubmitAsync(id, ct), x => new { x.Id })).RequirePermission(PermissionCodes.DeviationManage);
        surveys.MapPost("/{id:long}/evaluate", async (long id, EvaluateSurveyRequest request, ProficiencyService service, CancellationToken ct) => EndpointResults.From(await service.EvaluateAsync(id, request, ct), x => new { x.Id, x.DeviationId })).RequirePermission(PermissionCodes.DeviationManage);

        var inspections = app.MapGroup("/api/inspections").WithTags("Quality").RequireAuthenticatedUser().RequirePermission(PermissionCodes.DeviationManage);
        inspections.MapGet("/", async (InspectionService service, CancellationToken ct) => Results.Ok(await service.GetAsync(ct)));
        inspections.MapPost("/forms", async (SaveInspectionFormRequest request, InspectionService service, CancellationToken ct) => EndpointResults.From(await service.SaveFormAsync(null, request, ct), x => new { x.Id }));
        inspections.MapPut("/forms/{id:long}", async (long id, SaveInspectionFormRequest request, InspectionService service, CancellationToken ct) => EndpointResults.From(await service.SaveFormAsync(id, request, ct), x => new { x.Id }));
        inspections.MapPost("/forms/{id:long}/start", async (long id, StartInspectionRequest request, InspectionService service, CancellationToken ct) => EndpointResults.From(await service.StartAsync(id, request, ct), x => new { x.Id }));
        inspections.MapPut("/answers/{id:long}", async (long id, SaveInspectionAnswerRequest request, InspectionService service, CancellationToken ct) => EndpointResults.From(await service.AnswerAsync(id, request, ct), x => new { x.Id }));
        inspections.MapPost("/{id:long}/finish", async (long id, InspectionService service, CancellationToken ct) => EndpointResults.From(await service.FinishAsync(id, ct), x => new { x.Id }));
        inspections.MapPost("/{id:long}/cancel", async (long id, ReasonBody request, InspectionService service, CancellationToken ct) => EndpointResults.From(await service.CancelAsync(id, request.Reason, ct), x => new { x.Id }));

        var reports = app.MapGroup("/api").WithTags("Reports").RequireAuthenticatedUser().RequirePermission(PermissionCodes.ReportRun);
        reports.MapGet("/transfusion-use", async (DateOnly from, DateOnly to, TransfusionGrouping by, TransfusionUseService service, CancellationToken ct) => BadPeriod(from, to) ?? Results.Ok(await service.GetAsync(from, to, by, ct)));
        reports.MapGet("/transfusion-use/pdf", async (DateOnly from, DateOnly to, TransfusionGrouping by, string name, TransfusionUseService service, CancellationToken ct) =>
            BadPeriod(from, to) ?? (await service.PrintAsync(from, to, by, name, ct) is { } pdf ? Results.File(pdf, "application/pdf", "transfusions.pdf") : Results.NotFound()));
        reports.MapGet("/workload", async (DateOnly from, DateOnly to, WorkloadService service, CancellationToken ct) => BadPeriod(from, to) ?? Results.Ok(await service.GetAsync(from, to, ct)));
    }

    private static IResult? BadPeriod(DateOnly from, DateOnly to) =>
        to < from || to.DayNumber - from.DayNumber > 366 ? Results.BadRequest(new { error = "Choose a start before the end, no more than a year apart." }) : null;
}
