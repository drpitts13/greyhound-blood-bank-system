using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Identity;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>
/// Interactive sign-in issues a server-side session. Subsequent requests must
/// present the token as Authorization Bearer. Identity introspection is for UI
/// gating only; the API re-checks permissions on every protected route.
/// </summary>
public sealed record UnlockRequest(string? Password);

/// <summary>Set by <c>Training:Enabled</c> for a copy that people practice on.</summary>
public sealed record TrainingMode(bool IsOn);

public static class MeEndpoints
{
    public static void MapMeEndpoints(this WebApplication app)
    {
        app.MapPost("/api/auth/login", async (
            LoginRequest request,
            IAuthSessionService sessions,
            CancellationToken ct) =>
        {
            var result = await sessions.LoginAsync(request.UserName, request.Password, request.Workstation, request.OneTimeCode, request.NewPassword, ct);
            if (!result.Succeeded || result.Value is null)
            {
                return Results.Unauthorized();
            }

            return Results.Ok(ToLoginResponse(result.Value));
        }).WithTags("Identity");

        app.MapPost("/api/auth/logout", async (
            HttpContext http,
            IAuthSessionService sessions,
            CancellationToken ct) =>
        {
            var token = http.Items.TryGetValue(AuthHttpContext.BearerTokenKey, out var stored) && stored is string s
                ? s
                : RequestIdentityResolver.ReadBearerToken(http.Request.Headers.Authorization);
            await sessions.LogoutAsync(token, ct);
            return Results.Ok();
        })
        .RequireAuthenticatedUser()
        .WithTags("Identity");

        app.MapPost("/api/auth/lock", async (HttpContext http, IAuthSessionService sessions, CancellationToken ct) =>
        {
            if (http.Items[AuthHttpContext.SessionIdKey] is not long id) return Results.BadRequest(new { error = "There is no session to lock." });
            await sessions.LockAsync(id, ct);
            return Results.Ok(new { locked = true });
        }).RequireAuthenticatedUser().WithTags("Identity");
        app.MapPost("/api/auth/unlock", async (UnlockRequest request, HttpContext http, IAuthSessionService sessions, CancellationToken ct) =>
            http.Items[AuthHttpContext.SessionIdKey] is long id ? EndpointResults.From(await sessions.UnlockAsync(id, request.Password, ct), x => new { unlocked = x }) : Results.BadRequest(new { error = "This session has ended. Sign in again." }))
            .RequireAuthenticatedUser().WithTags("Identity");

        // Asked before anyone signs in, so it says nothing but how the screens should behave.
        app.MapGet("/api/environment", async (TrainingMode training, AuthSessionOptions options, FacilityPolicyService policy, CancellationToken ct) =>
            Results.Ok(new { training = training.IsOn, demoAccounts = options.AllowDemoPassword, lockMinutes = await policy.GetIntAsync(FacilityPolicyKeys.LockMinutes, 0, ct) })).WithTags("Identity");

        app.MapGet("/api/me", async (
            ICurrentUser currentUser,
            IPermissionEvaluator permissions,
            IRepository<User> users,
            CancellationToken ct) =>
        {
            var user = await users.FirstOrDefaultAsync(u => u.UserName == currentUser.UserName && u.IsActive && !u.IsLocked, ct);
            if (user is null)
            {
                return Results.NotFound(new { error = "The current identity does not map to an active account." });
            }

            var codes = await permissions.GetPermissionsAsync(currentUser.UserName, ct);
            var securityLevel = await permissions.GetMaxSecurityLevelAsync(currentUser.UserName, ct);
            return Results.Ok(new
            {
                userName = user.UserName,
                displayName = user.DisplayName,
                securityLevel,
                permissions = codes.OrderBy(c => c).ToArray()
            });
        })
        .RequireAuthenticatedUser()
        .WithTags("Identity");

        var account = app.MapGroup("/api/account").WithTags("Identity").RequireAuthenticatedUser();

        account.MapGet("/password", async (ICurrentUser me, IAuthSessionService service, CancellationToken ct) =>
            EndpointResults.From(await service.GetPasswordRulesAsync(me.UserName, ct), d => d));

        account.MapPost("/password", async (ChangePasswordRequest request, HttpContext http, ICurrentUser me, IAuthSessionService service, CancellationToken ct) =>
            EndpointResults.From(await service.ChangePasswordAsync(me.UserName, AuthHttpContext.GetSessionId(http), request, ct), d => d));

        account.MapGet("/sessions", async (HttpContext http, ICurrentUser me, IAuthSessionService service, CancellationToken ct) =>
            Results.Ok(await service.ListOpenSessionsAsync(me.UserName, AuthHttpContext.GetSessionId(http), ct)));

        account.MapPost("/sessions/{id:long}/end", async (long id, ICurrentUser me, IAuthSessionService service, CancellationToken ct) =>
            EndpointResults.From(await service.RevokeSessionAsync(id, me.UserName, "Ended by the user", me.UserName, ct), d => d));

        var admin = app.MapGroup("/api/admin/sessions").WithTags("Admin: Users").RequireAuthenticatedUser().RequirePermission(PermissionCodes.AdminUsersManage);

        admin.MapGet("", async (HttpContext http, IAuthSessionService service, CancellationToken ct) =>
            Results.Ok(await service.ListOpenSessionsAsync(null, AuthHttpContext.GetSessionId(http), ct)));

        admin.MapPost("/{id:long}/end", async (long id, ICurrentUser me, IAuthSessionService service, CancellationToken ct) =>
            EndpointResults.From(await service.RevokeSessionAsync(id, null, "Ended by an administrator", me.UserName, ct), d => d));
    }

    private static object ToLoginResponse(AuthLoginResult login) => new
    {
        sessionToken = login.SignedIn ? login.SessionToken : null,
        userName = login.UserName,
        displayName = login.DisplayName,
        securityLevel = login.SecurityLevel,
        permissions = login.Permissions,
        // Set when the password was right but a code (or authenticator setup) is still needed; no session was issued.
        challenge = login.Challenge is null
            ? null
            : new
            {
                kind = login.Challenge.Kind.ToString(),
                secretBase32 = login.Challenge.SecretBase32,
                provisioningUri = login.Challenge.ProvisioningUri,
                message = login.Challenge.Message
            }
    };
}

public sealed record LoginRequest(string UserName, string? Password = null, string? Workstation = null, string? OneTimeCode = null, string? NewPassword = null);
