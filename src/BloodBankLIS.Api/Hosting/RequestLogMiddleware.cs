using System.Diagnostics;
using BloodBankLIS.Api.Auth;

namespace BloodBankLIS.Api.Hosting;

/// <summary>
/// One log line for each request, with a request id that is also returned to the caller.
/// The route pattern is logged instead of the address, because an address can hold a patient
/// id or a search for a name.
/// </summary>
public sealed class RequestLogMiddleware(RequestDelegate next, ILogger<RequestLogMiddleware> logger)
{
    public const string RequestIdHeader = "X-Request-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var id = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
        context.Response.Headers[RequestIdHeader] = id;
        var started = Stopwatch.GetTimestamp();
        using var scope = logger.BeginScope(new Dictionary<string, object> { ["RequestId"] = id });
        try
        {
            await next(context);
        }
        catch (Exception) when (Log(context, started, StatusCodes.Status500InternalServerError))
        {
            throw;
        }

        Log(context, started, context.Response.StatusCode);
    }

    /// <summary>Always false, so the filter above records the failure without catching it.</summary>
    private bool Log(HttpContext context, long started, int status)
    {
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        if (route?.StartsWith("/health", StringComparison.Ordinal) == true && status < 400)
        {
            return false;
        }

        var elapsed = Math.Round(Stopwatch.GetElapsedTime(started).TotalMilliseconds, 1);
        var level = status >= 500 ? LogLevel.Error : elapsed >= 2000 ? LogLevel.Warning : LogLevel.Information;
        logger.Log(level, "{Method} {Route} answered {Status} in {ElapsedMs} ms for {User}",
            context.Request.Method, route ?? "(no route)", status, elapsed, AuthHttpContext.GetIdentity(context).UserName);
        return false;
    }
}
