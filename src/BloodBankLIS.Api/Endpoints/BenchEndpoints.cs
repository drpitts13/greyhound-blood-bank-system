using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Billing;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>Batch results, assignments, titers, send-outs, specimen storage, turnaround, critical results, order sets, and surgery.</summary>
public static class BenchEndpoints
{
    public static void MapBenchEndpoints(this WebApplication app)
    {
        var bench = app.MapGroup("/api/bench").WithTags("Bench").RequireAuthenticatedUser();

        bench.MapPost("/assignments", async (AssignTestsRequest request, BenchAssignmentService service, CancellationToken ct) =>
            EndpointResults.From(await service.AssignAsync(request, ct), o => o)).RequirePermission(PermissionCodes.ResultEnter);
        bench.MapGet("/staff", async (BenchAssignmentService service, CancellationToken ct) =>
            Results.Ok(await service.ListStaffAsync(ct))).RequirePermission(PermissionCodes.ResultVerify);

        bench.MapPost("/worksheet", async (string? testCode, BenchWorksheetService service, CancellationToken ct) =>
        {
            var pdf = await service.PrintAsync(testCode, ct);
            return pdf.Succeeded ? Results.File(pdf.Value!, "application/pdf", "worksheet.pdf") : Results.BadRequest(new { error = pdf.Error });
        }).RequirePermission(PermissionCodes.ResultEnter);

        // Every row runs through the same save and verify as the single-result screen, in its own
        // scope, so a row that is refused cannot leave changes behind for the next one.
        bench.MapPost("/results", async (IReadOnlyList<SaveTestResultRequest> rows, IServiceScopeFactory scopes, CancellationToken ct) =>
        {
            if (rows is not { Count: > 0 and <= BatchResultRule.MostRows }) return Results.BadRequest(new { error = $"Send between 1 and {BatchResultRule.MostRows} results." });
            var outcomes = new List<BatchItemResult>();
            foreach (var row in rows)
            {
                outcomes.Add(await RunAsync(scopes, row.OrderLineId, async services =>
                {
                    if (await services.GetRequiredService<BatchResultService>().NotAllowedReasonAsync(row, ct) is { } reason)
                    {
                        return new BatchItemResult(row.OrderLineId, false, reason);
                    }

                    var saved = await services.GetRequiredService<ResultService>().SaveTestResultAsync(row, ct);
                    if (saved.Succeeded && saved.Value!.Status == ResultStatus.Verified)
                    {
                        await services.GetRequiredService<BillingService>().CaptureForResultAsync(saved.Value.Id, ct);
                    }

                    return ToItem(row.OrderLineId, saved, saved.Value?.Status.ToString() ?? "Saved");
                }));
            }

            return Results.Ok(outcomes);
        }).RequirePermission(PermissionCodes.ResultEnter);

        bench.MapGet("/awaiting-verification", async (BatchResultService service, CancellationToken ct) =>
            Results.Ok(await service.ListAwaitingVerificationAsync(ct))).RequirePermission(PermissionCodes.ResultVerify);

        bench.MapPost("/verify", async (BatchVerifyRequest request, IServiceScopeFactory scopes, CancellationToken ct) =>
        {
            if (request.Items is not { Count: > 0 and <= BatchResultRule.MostRows }) return Results.BadRequest(new { error = $"Choose between 1 and {BatchResultRule.MostRows} results." });
            var outcomes = new List<BatchItemResult>();
            foreach (var item in request.Items.DistinctBy(i => i.ResultId))
            {
                outcomes.Add(await RunAsync(scopes, item.ResultId, async services =>
                {
                    var results = services.GetRequiredService<ResultService>();
                    var current = await results.GetAsync(item.ResultId, ct);
                    if (current is null || current.SupersededByResultId is not null || !string.Equals(current.Value ?? "", item.SeenValue ?? "", StringComparison.Ordinal))
                    {
                        return new BatchItemResult(item.ResultId, false, "The result changed after you opened this list. Check it again.");
                    }

                    var verified = await results.VerifyResultAsync(item.ResultId, null, ct);
                    if (verified.Succeeded) await services.GetRequiredService<BillingService>().CaptureForResultAsync(item.ResultId, ct);
                    return ToItem(item.ResultId, verified, "Verified");
                }));
            }

            return Results.Ok(outcomes);
        }).RequirePermission(PermissionCodes.ResultVerify);

        bench.MapGet("/turnaround", async (DateTime from, DateTime to, TurnaroundService service, CancellationToken ct) =>
            to <= from || to - from > TimeSpan.FromDays(366)
                ? Results.BadRequest(new { error = "Choose a start before the end, no more than a year apart." })
                : Results.Ok(await service.ReportAsync(from, to, ct))).RequireAnyPermission(PermissionCodes.ReportRun, PermissionCodes.ResultVerify);

        var titers = app.MapGroup("/api/patients/{patientId:long}/titers").WithTags("Bench").RequireAuthenticatedUser();
        titers.MapGet("/", async (long patientId, AntibodyTiterService service, CancellationToken ct) => Results.Ok(await service.ListAsync(patientId, ct)));
        titers.MapPost("/", async (long patientId, RecordTiterRequest request, AntibodyTiterService service, CancellationToken ct) =>
            EndpointResults.From(await service.RecordAsync(patientId, request, ct), t => new { t.Id })).RequirePermission(PermissionCodes.ImmunoRecord);
        titers.MapPost("/{id:long}/void", async (long patientId, long id, VoidRequest request, AntibodyTiterService service, CancellationToken ct) =>
            EndpointResults.From(await service.VoidAsync(patientId, id, request.Reason, ct), t => new { t.Id })).RequirePermission(PermissionCodes.ImmunoRecord);

        var sendOuts = app.MapGroup("/api/send-outs").WithTags("Bench").RequireAuthenticatedUser();
        sendOuts.MapGet("/", async (bool? open, long? patientId, int? skip, int? take, ReferenceSendOutService service, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(open ?? true, patientId, skip ?? 0, take ?? 50, ct)));
        sendOuts.MapPost("/", async (CreateSendOutRequest request, ReferenceSendOutService service, CancellationToken ct) =>
            EndpointResults.From(await service.CreateAsync(request, ct), s => new { s.Id })).RequirePermission(PermissionCodes.ResultEnter);
        sendOuts.MapPost("/{id:long}/arrived", async (long id, SendOutArrivedRequest request, ReferenceSendOutService service, CancellationToken ct) =>
            EndpointResults.From(await service.MarkArrivedAsync(id, request, ct), s => new { s.Id })).RequirePermission(PermissionCodes.ResultEnter);
        sendOuts.MapPost("/{id:long}/result", async (long id, SendOutResultRequest request, ReferenceSendOutService service, CancellationToken ct) =>
            EndpointResults.From(await service.RecordResultAsync(id, request, ct), s => new { s.Id })).RequirePermission(PermissionCodes.ResultEnter);
        sendOuts.MapPost("/{id:long}/cancel", async (long id, VoidRequest request, ReferenceSendOutService service, CancellationToken ct) =>
            EndpointResults.From(await service.CancelAsync(id, request.Reason, ct), s => new { s.Id })).RequirePermission(PermissionCodes.ResultEnter);

        var storage = app.MapGroup("/api/specimen-storage").WithTags("Bench").RequireAuthenticatedUser().RequirePermission(PermissionCodes.SpecimenAccession);
        storage.MapPost("/search", async (StorageSearchRequest request, SpecimenStorageService service, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(request.Query, request.DiscardDueOnly, ct)));
        storage.MapPost("/", async (StoreSpecimenRequest request, SpecimenStorageService service, CancellationToken ct) =>
            EndpointResults.From(await service.StoreAsync(request, ct), s => new { s.SpecimenId }));
        storage.MapPost("/{specimenId:long}/retrieve", async (long specimenId, SpecimenStorageService service, CancellationToken ct) =>
            EndpointResults.From(await service.RetrieveAsync(specimenId, ct), s => new { s.SpecimenId }));
        storage.MapPost("/discard", async (IReadOnlyList<long> specimenIds, SpecimenStorageService service, CancellationToken ct) =>
            EndpointResults.From(await service.DiscardAsync(specimenIds, ct), o => o));

        var critical = app.MapGroup("/api/critical-results").WithTags("Bench").RequireAuthenticatedUser();
        critical.MapGet("/", async (CriticalResultService service, CancellationToken ct) =>
            Results.Ok(await service.ListOutstandingAsync(ct))).RequirePermission(PermissionCodes.ResultEnter);
        critical.MapGet("/log", async (int? skip, int? take, CriticalResultService service, CancellationToken ct) =>
            Results.Ok(await service.LogAsync(skip ?? 0, take ?? 50, ct))).RequirePermission(PermissionCodes.ResultEnter);
        critical.MapPost("/notices", async (RecordNoticeRequest request, CriticalResultService service, CancellationToken ct) =>
            EndpointResults.From(await service.RecordAsync(request, ct), n => new { n.Id })).RequirePermission(PermissionCodes.ResultEnter);
        critical.MapGet("/definitions", async (CriticalResultService service, CancellationToken ct) => Results.Ok(await service.ListDefinitionsAsync(ct)));
        critical.MapPost("/definitions", async (SaveCriticalDefinitionRequest request, CriticalResultService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveDefinitionAsync(null, request, ct), d => d)).RequirePermission(PermissionCodes.AdminTestsManage);
        critical.MapPut("/definitions/{id:long}", async (long id, SaveCriticalDefinitionRequest request, CriticalResultService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveDefinitionAsync(id, request, ct), d => d)).RequirePermission(PermissionCodes.AdminTestsManage);

        var sets = app.MapGroup("/api/order-sets").WithTags("Bench").RequireAuthenticatedUser();
        sets.MapGet("/", async (bool? includeInactive, OrderSetService service, CancellationToken ct) => Results.Ok(await service.ListAsync(includeInactive ?? false, ct)));
        sets.MapPost("/", async (SaveOrderSetRequest request, OrderSetService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveAsync(null, request, ct), s => new { s.Id })).RequirePermission(PermissionCodes.AdminTestsManage);
        sets.MapPut("/{id:long}", async (long id, SaveOrderSetRequest request, OrderSetService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveAsync(id, request, ct), s => new { s.Id })).RequirePermission(PermissionCodes.AdminTestsManage);

        var cases = app.MapGroup("/api/surgical-cases").WithTags("Bench").RequireAuthenticatedUser();
        cases.MapGet("/", async (bool? closed, SurgicalCaseService service, CancellationToken ct) => Results.Ok(await service.ListAsync(closed ?? false, ct)));
        cases.MapPost("/", async (SaveSurgicalCaseRequest request, SurgicalCaseService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveAsync(null, request, ct), c => new { c.Id })).RequirePermission(PermissionCodes.PatientWrite);
        cases.MapPut("/{id:long}", async (long id, SaveSurgicalCaseRequest request, SurgicalCaseService service, CancellationToken ct) =>
            EndpointResults.From(await service.SaveAsync(id, request, ct), c => new { c.Id })).RequirePermission(PermissionCodes.PatientWrite);
        cases.MapPost("/{id:long}/complete", async (long id, SurgicalCaseService service, CancellationToken ct) =>
            EndpointResults.From(await service.CloseAsync(id, false, null, ct), c => new { c.Id })).RequirePermission(PermissionCodes.PatientWrite);
        cases.MapPost("/{id:long}/cancel", async (long id, VoidRequest request, SurgicalCaseService service, CancellationToken ct) =>
            EndpointResults.From(await service.CloseAsync(id, true, request.Reason, ct), c => new { c.Id })).RequirePermission(PermissionCodes.PatientWrite);
    }

    public sealed record StorageSearchRequest(string? Query, bool DiscardDueOnly);

    internal static async Task<BatchItemResult> RunAsync(IServiceScopeFactory scopes, long id, Func<IServiceProvider, Task<BatchItemResult>> work)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await work(scope.ServiceProvider);
    }

    internal static BatchItemResult ToItem<T>(long id, EvaluationResult<T> result, string success)
    {
        if (result.Succeeded)
        {
            var notes = result.Evaluation?.Warnings.Select(w => w.Message).ToList() ?? [];
            return new(id, true, notes.Count == 0 ? success : $"{success}. {string.Join(" ", notes)}");
        }

        return new(id, false, result.Error
            ?? string.Join(" ", result.Evaluation!.HardStops.Concat(result.Evaluation.Warnings).Select(r => r.Message)));
    }
}
