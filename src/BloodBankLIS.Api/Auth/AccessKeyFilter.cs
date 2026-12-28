using BloodBankLIS.Api.Endpoints;
using BloodBankLIS.Application.Workspace;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Api.Auth;

public static class AccessKeyFilter
{
    /// <summary>
    /// Lets in a connected system with a key for this one use, or a signed-in person with the permission. What a system
    /// does is recorded under the name of its key.
    /// </summary>
    public static RouteHandlerBuilder RequireKeyOrPermission(this RouteHandlerBuilder builder, string scope, string permissionCode)
    {
        builder.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            if (http.Request.Headers[TeamworkEndpoints.AccessKeyHeader].ToString() is not { Length: > 0 } key) return await next(context);
            if (await http.RequestServices.GetRequiredService<AccessKeyService>().FindAsync(key, scope, http.RequestAborted) is not { } name)
                return Results.Problem(title: "Key not accepted", detail: "The key is missing, ended, revoked, or made for something else.", statusCode: StatusCodes.Status401Unauthorized);
            var actor = "key:" + name;
            http.Items[AuthHttpContext.IdentityKey] = new RequestIdentity(false, actor.Length > 100 ? actor[..100] : actor, null);
            http.Items[Accepted] = true;
            return await next(context);
        });
        builder.AddEndpointFilter(async (context, next) =>
        {
            if (context.HttpContext.Items.ContainsKey(Accepted)) return await next(context);
            var problem = await PermissionFilterExtensions.CheckAsync(context.HttpContext, permissionCode);
            return problem ?? await next(context);
        });
        return builder;
    }

    private static readonly object Accepted = new();
}
