using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Memory;

namespace BloodBankLIS.Web.Security;

/// <summary>The API session one browser is signed in with, and whose it is, so a locked screen can say so.</summary>
public sealed record KeptSignIn(string SessionToken, string Workstation, string UserName = "", string DisplayName = "");

/// <summary>
/// Keeps a person signed in when the page is reloaded or a second tab is opened. The browser holds an encrypted
/// cookie that page scripts cannot read and that ends with the browser. The API still decides whether the session
/// is good: its idle limit, sign-out, and screen lock all apply.
/// </summary>
public sealed class SignInKeeper
{
    public const string CookieName = "hemocore-session";
    public const string TicketHeader = "X-Session-Ticket";

    private static readonly TimeSpan TicketLife = TimeSpan.FromMinutes(2);

    private readonly IDataProtector _protector;
    private readonly IMemoryCache _tickets;

    public SignInKeeper(IDataProtectionProvider protection, IMemoryCache cache)
    {
        _protector = protection.CreateProtector("HemoCore.SignIn.v1");
        _tickets = cache;
    }

    /// <summary>A one-time number standing for the session, so the session itself is never sent to a page script.</summary>
    public string Issue(KeptSignIn signIn)
    {
        var ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _tickets.Set(Key(ticket), signIn, TicketLife);
        return ticket;
    }

    public KeptSignIn? Take(string? ticket)
    {
        if (string.IsNullOrEmpty(ticket) || !_tickets.TryGetValue(Key(ticket), out KeptSignIn? signIn)) return null;
        _tickets.Remove(Key(ticket));
        return signIn;
    }

    public string Protect(KeptSignIn signIn) => _protector.Protect(JsonSerializer.Serialize(signIn));

    /// <summary>Null when the cookie is missing, changed, or written by another installation.</summary>
    public KeptSignIn? Read(string? cookie)
    {
        if (string.IsNullOrEmpty(cookie)) return null;
        try
        {
            return JsonSerializer.Deserialize<KeptSignIn>(_protector.Unprotect(cookie));
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            return null;
        }
    }

    private static string Key(string ticket) => "sign-in-ticket:" + ticket;
}

public static class SignInKeeperEndpoints
{
    public static void MapSignInKeeper(this WebApplication app)
    {
        // The custom header and the SameSite cookie keep other sites from calling these.
        app.MapPost("/session/keep", (HttpContext http, SignInKeeper keeper) =>
        {
            if (keeper.Take(http.Request.Headers[SignInKeeper.TicketHeader]) is not { } signIn) return Results.BadRequest();
            http.Response.Cookies.Append(SignInKeeper.CookieName, keeper.Protect(signIn), Options(http));
            return Results.NoContent();
        });

        app.MapPost("/session/forget", (HttpContext http) =>
        {
            if (!http.Request.Headers.ContainsKey(SignInKeeper.TicketHeader)) return Results.BadRequest();
            http.Response.Cookies.Delete(SignInKeeper.CookieName, Options(http));
            return Results.NoContent();
        });
    }

    // No expiry: the browser drops it when it closes.
    private static CookieOptions Options(HttpContext http) => new()
    {
        HttpOnly = true, Secure = http.Request.IsHttps, SameSite = SameSiteMode.Strict, Path = "/", IsEssential = true
    };
}
