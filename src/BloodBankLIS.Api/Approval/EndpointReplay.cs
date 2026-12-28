using System.Text;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.AspNetCore.Routing.Template;

namespace BloodBankLIS.Api.Approval;

public sealed record ReplayResult(int Status, string Body)
{
    public bool Succeeded => Status is >= 200 and < 300;
}

/// <summary>
/// Runs one of this API's own routes from inside another request, with that request's user. Everything the route
/// normally checks, permissions included, is checked again.
/// </summary>
public sealed class EndpointReplay(IEnumerable<EndpointDataSource> sources, IHttpContextAccessor accessor)
{
    private static readonly object Marker = new();

    public static bool IsReplay(HttpContext context) => context.Items.ContainsKey(Marker);

    public async Task<ReplayResult> SendAsync(IServiceProvider services, string method, string path, string? body = null, string? query = null, CancellationToken ct = default)
    {
        if (Match(method, path) is not { } match) return new ReplayResult(StatusCodes.Status404NotFound, """{"error":"This setting can no longer be changed this way."}""");
        var outer = accessor.HttpContext;
        using var answer = new MemoryStream();
        var context = new DefaultHttpContext { RequestServices = services, RequestAborted = ct };
        if (outer is not null)
        {
            foreach (var (key, value) in outer.Items) context.Items[key] = value;
            context.Connection.RemoteIpAddress = outer.Connection.RemoteIpAddress;
        }

        context.Items[Marker] = true;
        context.SetEndpoint(match.Endpoint);
        (context.Request.Method, context.Request.Path, context.Request.RouteValues) = (method, path, match.Values);
        context.Request.Scheme = "https";
        if (query is not null) context.Request.QueryString = new QueryString(query);
        if (body is not null)
        {
            var bytes = Encoding.UTF8.GetBytes(body);
            (context.Request.Body, context.Request.ContentType, context.Request.ContentLength) = (new MemoryStream(bytes), "application/json", bytes.Length);
            context.Features.Set<IHttpRequestBodyDetectionFeature>(new HasBody());
        }

        context.Response.Body = answer;
        await match.Endpoint.RequestDelegate!(context);
        await context.Response.BodyWriter.FlushAsync(ct);
        return new ReplayResult(context.Response.StatusCode, Encoding.UTF8.GetString(answer.ToArray()));
    }

    /// <summary>The path of the list a route belongs to, without the record id and action.</summary>
    public static string GroupPath(RouteEndpoint endpoint)
    {
        var text = "/" + (endpoint.RoutePattern.RawText ?? "").Trim('/');
        var id = text.IndexOf("/{", StringComparison.Ordinal);
        return id < 0 ? text : text[..id];
    }

    private (RouteEndpoint Endpoint, RouteValueDictionary Values)? Match(string method, string path) => sources.SelectMany(s => s.Endpoints).OfType<RouteEndpoint>()
        .Where(e => e.RequestDelegate is not null && e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains(method, StringComparer.OrdinalIgnoreCase) == true)
        .Select(e => (Endpoint: e, Values: Values(e.RoutePattern, path)))
        .Where(x => x.Values is not null)
        .OrderBy(x => x.Endpoint.RoutePattern.Parameters.Count)
        .Select(x => ((RouteEndpoint, RouteValueDictionary)?)(x.Endpoint, x.Values!))
        .FirstOrDefault();

    private static RouteValueDictionary? Values(RoutePattern pattern, string path)
    {
        var values = new RouteValueDictionary();
        return new TemplateMatcher(TemplateParser.Parse((pattern.RawText ?? "").Trim('/')), new RouteValueDictionary()).TryMatch(path, values)
            && pattern.Parameters.All(p => p.ParameterPolicies.All(x => x.Content != "long") || long.TryParse(values[p.Name]?.ToString(), out _))
                ? values : null;
    }

    private sealed class HasBody : IHttpRequestBodyDetectionFeature
    {
        public bool CanHaveBody => true;
    }
}
