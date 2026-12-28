using System.Globalization;
using BloodBankLIS.Application.Governance;

namespace BloodBankLIS.Api.Auth;

/// <summary>
/// Notes who opened a patient's chart: every successful read under <c>/api/patients/{id}</c>. A screen that only
/// refreshes itself is not a new use.
/// </summary>
public sealed class ChartAccessMiddleware(RequestDelegate next, ILogger<ChartAccessMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, IServiceScopeFactory scopes)
    {
        await next(context);
        if (!HttpMethods.IsGet(context.Request.Method) || context.Response.StatusCode != StatusCodes.Status200OK
            || context.Request.Headers.ContainsKey(AuthSessionMiddleware.BackgroundHeader)
            || !context.Request.Path.StartsWithSegments("/api/patients", out var rest)
            || !long.TryParse(rest.Value?.Trim('/').Split('/')[0], NumberStyles.None, CultureInfo.InvariantCulture, out var patientId)) return;
        try
        {
            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ChartAccessService>().RecordAsync(patientId, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Chart access could not be recorded for patient {PatientId}.", patientId);
        }
    }
}
