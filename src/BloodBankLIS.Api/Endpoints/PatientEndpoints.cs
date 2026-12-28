using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Patients;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Api.Endpoints;

public sealed record PatientSearchRequest(string? Query, int? Skip = null, int? Take = null);

public static class PatientEndpoints
{
    public static void MapPatientEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/patients").WithTags("Patients").RequireAuthenticatedUser();

        group.MapGet("/", async (PatientService patients, CancellationToken ct) =>
            Results.Ok(await patients.ListDtosAsync(ct)));

        // Posted so a name or MRN is not written to URL logs.
        group.MapPost("/search", async (PatientSearchRequest request, PatientService patients, CancellationToken ct) =>
            Results.Ok(await patients.SearchAsync(request.Query, request.Skip, request.Take, ct)));

        group.MapGet("/{id:long}", async (long id, PatientService patients, CancellationToken ct) =>
        {
            var patient = await patients.GetDtoAsync(id, ct);
            if (patient is null)
            {
                return Results.NotFound();
            }

            await patients.RecordAccessAsync(id, ct);
            return Results.Ok(patient);
        });

        group.MapPost("/", async (CreatePatientRequest request, PatientService patients, CancellationToken ct) =>
            EndpointResults.Created(await patients.CreateAsync(request, ct),
                p => ($"/api/patients/{p.Id}", (object)PatientDto.From(p))))
            .RequirePermission(PermissionCodes.PatientWrite);

        group.MapPut("/{id:long}", async (
            long id,
            UpdatePatientRequest request,
            PatientService patients,
            CancellationToken ct) =>
        {
            var result = await patients.UpdateAsync(id, request, ct);
            return EndpointResults.From(result, p => PatientDto.From(p));
        }).RequirePermission(PermissionCodes.PatientWrite);

        group.MapGet("/{id:long}/timeline", async (long id, PatientTimelineService service, CancellationToken ct) =>
            Results.Ok(await service.GetAsync(id, ct)));

        group.MapGet("/{id:long}/transplants", async (long id, PatientTransplantService service, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(id, ct)));

        group.MapPut("/{id:long}/transplants", async (
            long id, SaveTransplantRequest request, PatientTransplantService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveAsync(id, request, ct), t => t))
            .RequirePermission(PermissionCodes.ImmunoOverride);

        group.MapPost("/{id:long}/transplants/{transplantId:long}/end", async (
            long id, long transplantId, EndTransplantRequest request, PatientTransplantService service, CancellationToken ct) =>
            EndpointResults.From(await service.EndAsync(id, transplantId, request.Reason, ct), t => t))
            .RequirePermission(PermissionCodes.ImmunoOverride);

        group.MapPost("/{id:long}/antibody-card", async (long id, AntibodyCardService service, CancellationToken ct) =>
        {
            var result = await service.PrintAsync(id, ct);
            return result.Succeeded
                ? Results.File(result.Value!, "application/pdf", $"antibody-card-{id}.pdf")
                : Results.BadRequest(new { error = result.Error });
        }).RequirePermission(PermissionCodes.PrintLabel);

        group.MapGet("/duplicates", async (DuplicatePatientService service, CancellationToken ct) =>
            Results.Ok(await service.FindAsync(ct))).RequirePermission(PermissionCodes.PatientMerge);

        group.MapPost("/duplicates/not-duplicate", async (
            NotDuplicateRequest request, DuplicatePatientService service, CancellationToken ct) =>
            EndpointResults.From(await service.MarkNotDuplicateAsync(request, ct), ok => new { ok }))
            .RequirePermission(PermissionCodes.PatientMerge);

        var history = app.MapGroup("/api/history-import").WithTags("Patients").RequireAuthenticatedUser();
        history.MapGet("/", async (
            Domain.Enums.HistoricalImportStatus? status, int? skip, int? take, HistoricalImportService service, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(status ?? Domain.Enums.HistoricalImportStatus.Pending, skip, take, ct)))
            .RequirePermission(PermissionCodes.ImmunoOverride);
        history.MapPost("/", async (UploadHistoryRequest request, HistoricalImportService service, CancellationToken ct) =>
            EndpointResults.From(await service.UploadAsync(request, ct), rows => new { rows }))
            .RequirePermission(PermissionCodes.ImmunoOverride);
        history.MapPost("/review", async (ReviewHistoryRequest request, HistoricalImportService service, CancellationToken ct) =>
            EndpointResults.From(await service.ReviewAsync(request, ct), r => r))
            .RequirePermission(PermissionCodes.ImmunoOverride);

        group.MapPost("/{id:long}/merge/preview", async (
            long id, MergePatientsRequest request, PatientMergeService merges, CancellationToken ct) =>
        {
            var duplicate = await merges.FindByMrnAsync(request.DuplicateMrn, followMerge: false, ct);
            return duplicate is null
                ? Results.NotFound(new { error = "No patient has that MRN." })
                : EndpointResults.From(await merges.PreviewAsync(id, duplicate.Id, ct), p => p);
        }).RequirePermission(PermissionCodes.PatientMerge);

        group.MapPost("/{id:long}/merge", async (
            long id,
            MergePatientsRequest request,
            PatientMergeService merges,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.DuplicateMrn))
            {
                return Results.BadRequest(new { error = "Duplicate patient MRN is required." });
            }

            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                return Results.BadRequest(new { error = "A reason is required to merge patient records." });
            }

            var duplicate = await merges.FindByMrnAsync(request.DuplicateMrn, followMerge: false, ct);
            if (duplicate is null)
            {
                return Results.NotFound(new { error = $"Duplicate patient '{request.DuplicateMrn.Trim()}' was not found." });
            }

            var result = await merges.MergeAsync(id, duplicate.Id, request.Reason, ct);
            return EndpointResults.From(result, p => PatientDto.From(p));
        }).RequirePermission(PermissionCodes.PatientMerge);

        group.MapPost("/{id:long}/unmerge", async (
            long id,
            UnmergePatientRequest request,
            PatientMergeService merges,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                return Results.BadRequest(new { error = "A reason is required to undo a patient merge." });
            }

            var result = await merges.UnmergeAsync(id, request.Reason, ct);
            return EndpointResults.From(result, p => PatientDto.From(p));
        }).RequirePermission(PermissionCodes.PatientMerge);
    }
}
