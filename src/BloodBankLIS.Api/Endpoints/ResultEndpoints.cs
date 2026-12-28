using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Billing;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.PatientWorkspace;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Api.Endpoints;

public static class ResultEndpoints
{
    public const string OverrideSignatureHeader = IssuingEndpoints.OverrideSignatureHeader;
    private const string OverrideSignatureAction = "ResultOverride";

    public static void MapResultEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/results").WithTags("Results").RequireAuthenticatedUser();

        group.MapGet("/{id:long}", async (long id, ResultService service, CancellationToken ct) =>
        {
            var result = await service.GetAsync(id, ct);
            return result is null ? Results.NotFound() : Results.Ok(TestResultDto.From(result));
        });

        group.MapPost("/", async (EnterResultRequest request, ResultService service, CancellationToken ct) =>
            EndpointResults.Created(await service.EnterResultAsync(request, ct),
                r => ($"/api/results/{r.Id}", (object)TestResultDto.From(r))))
            .RequirePermission(PermissionCodes.ResultEnter);

        group.MapPost("/abo-rh", async (EnterAboRhRequest request, ResultService service, CancellationToken ct) =>
            EndpointResults.Created(await service.EnterAboRhAsync(request, ct),
                r => ($"/api/results/{r.Id}", (object)TestResultDto.From(r))))
            .RequirePermission(PermissionCodes.ResultEnter);

        group.MapPost("/save", async (
            SaveTestResultRequest request,
            ResultService service,
            BillingService billing,
            UnitAntigenTypingService unitAntigenTyping,
            ISignatureService signatures,
            HttpContext http,
            CancellationToken ct) =>
        {
            // A signature id sent with an incomplete result is checked too, because it can be kept on the specimen type override.
            if (request.SignatureId is not null
                || (request.MarkComplete && IsDeltaOverrideAttempt(request.OverrideReason, request.AuthorizedBy, request.HistoryResolution, request.SignatureId)))
            {
                var (signatureId, refused) = await UseOverrideSignatureAsync(http, signatures, ct);
                if (refused is not null)
                {
                    return refused;
                }

                request = request with { SignatureId = signatureId };
            }

            var result = await service.SaveTestResultAsync(request, ct);
            if (result.Succeeded && result.Value!.Status == ResultStatus.Verified)
            {
                await billing.CaptureForResultAsync(result.Value.Id, ct);
                if (request.OrderActionId is long orderActionId)
                {
                    var completed = await unitAntigenTyping.CompleteAfterVerifiedResultAsync(orderActionId, result.Value, ct);
                    if (!completed.Succeeded)
                    {
                        return Results.BadRequest(new { error = completed.Error });
                    }
                }
            }

            return EndpointResults.FromEvaluation(result, r => TestResultDto.From(r));
        }).RequirePermission(PermissionCodes.ResultEnter);

        // Verifying a result is a billing trigger: on success, capture charges after the
        // clinical action has committed (a blocked/failed verify never bills).
        group.MapPost("/{id:long}/verify", async (
            long id,
            VerifyResultRequest? request,
            ResultService service,
            BillingService billing,
            ISignatureService signatures,
            HttpContext http,
            CancellationToken ct) =>
        {
            request ??= new VerifyResultRequest();
            if (IsDeltaOverrideAttempt(request.OverrideReason, request.AuthorizedBy, request.HistoryResolution, request.SignatureId))
            {
                if (string.IsNullOrWhiteSpace(request.OverrideReason))
                {
                    return Results.BadRequest(new { error = "An override reason is required." });
                }

                var (signatureId, refused) = await UseOverrideSignatureAsync(http, signatures, ct);
                if (refused is not null)
                {
                    return refused;
                }

                request = request with { SignatureId = signatureId };
            }

            var result = await service.VerifyResultAsync(id, request, ct);
            if (result.Succeeded)
            {
                await billing.CaptureForResultAsync(result.Value!.Id, ct);
            }

            return EndpointResults.FromEvaluation(result, r => TestResultDto.From(r));
        }).RequirePermission(PermissionCodes.ResultVerify);

        group.MapPost("/{id:long}/correct", async (long id, CorrectResultRequest request, ResultService service, CancellationToken ct) =>
            EndpointResults.From(await service.CorrectResultAsync(id, request.NewValue, request.Reason, ct), r => TestResultDto.From(r)))
            .RequirePermission(PermissionCodes.ResultCorrect);

        group.MapPost("/{id:long}/submit-for-verification", async (long id, ResultService service, CancellationToken ct) =>
            EndpointResults.From(await service.SubmitForVerificationAsync(id, ct), r => TestResultDto.From(r)))
            .RequirePermission(PermissionCodes.ResultEnter);

        group.MapPost("/{id:long}/invalidate", async (
            long id,
            InvalidateResultRequest request,
            ResultService service,
            BillingService billing,
            CancellationToken ct) =>
        {
            var result = await service.InvalidateResultAsync(id, request.Reason, ct);
            if (!result.Succeeded || result.Value is null)
            {
                return EndpointResults.From(result, r => TestResultDto.From(r));
            }

            var charges = await billing.CancelOpenTestChargesForInvalidationAsync(id, request.Reason, ct);
            if (charges.Succeeded && !charges.HasWarnings)
            {
                return EndpointResults.From(result, r => TestResultDto.From(r));
            }

            var messages = charges.Succeeded
                ? charges.Warnings
                : [RuleResult.Warning(
                    "BILL-INVALIDATE-OPEN",
                    charges.Error ?? "Test charges could not be cancelled.")];
            var merged = result.Warnings.Concat(messages).ToList();
            return EndpointResults.From(
                OperationResult<TestResult>.Ok(result.Value, merged),
                r => TestResultDto.From(r));
        }).RequirePermission(PermissionCodes.ResultInvalidate);

        app.MapGet("/api/specimens/{specimenId:long}/results", async (long specimenId, ResultService service, ReagentQcService reagents, CancellationToken ct) =>
        {
            var results = await service.GetBySpecimenAsync(specimenId, ct);
            var lots = await reagents.LotLabelsForResultsAsync(results.Select(r => r.Id), ct);
            return Results.Ok(results.Select(r => TestResultDto.From(r) with { ReagentLots = lots.GetValueOrDefault(r.Id) }));
        }).WithTags("Results");
    }

    private static bool IsDeltaOverrideAttempt(
        string? overrideReason,
        string? authorizedBy,
        Domain.Enums.AboRhHistoryResolution? historyResolution,
        long? signatureId) =>
        !string.IsNullOrWhiteSpace(overrideReason)
        || !string.IsNullOrWhiteSpace(authorizedBy)
        || historyResolution is not null
        || signatureId is not null;

    /// <summary>
    /// Checks the signature in the header and marks it used, before the result changes, so one signature
    /// authorizes one override. The caller records the returned id, not the one in the request body.
    /// </summary>
    private static async Task<(long SignatureId, IResult? Refused)> UseOverrideSignatureAsync(
        HttpContext http, ISignatureService signatures, CancellationToken ct)
    {
        if (!long.TryParse(http.Request.Headers[OverrideSignatureHeader].ToString(), out var signatureId)
            || !await signatures.IsValidForCurrentUserAsync(signatureId, OverrideSignatureAction, ct))
        {
            return (0, Results.Problem(
                title: "Electronic signature required",
                detail: $"Supply a valid, unused '{OverrideSignatureAction}' signature id via the '{OverrideSignatureHeader}' header.",
                statusCode: StatusCodes.Status403Forbidden));
        }

        return await signatures.ConsumeAsync(signatureId, ct)
            ? (signatureId, null)
            : (0, Results.Problem(
                title: "Electronic signature already used",
                detail: "This electronic signature has already authorized an action. Sign again to override.",
                statusCode: StatusCodes.Status403Forbidden));
    }
}
