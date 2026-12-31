using System.Net;
using System.Net.Http.Json;
using BloodBankLIS.Domain.ValueObjects;
using BloodBankLIS.Web.Services;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BloodBankLIS.Help.Tests;

/// <summary>
/// For rendered page tests: the page's real <see cref="BloodBankApiClient"/>, answered by fixed responses keyed by API
/// path and serialized as the API does. Any other request is answered 404, which the pages treat as nothing to show.
/// A dev-mode <see cref="UserSession"/> grants every permission.
/// </summary>
public static class CannedApi
{
    /// <summary>One page of a list the API answers in pages.</summary>
    public static BloodBankLIS.Application.Common.PagedResult<T> Page<T>(params T[] rows) => new(rows, rows.Length, 0, 50);

    public static void Register(BunitContext context, IReadOnlyDictionary<string, object> responses)
    {
        var http = new HttpClient(new Handler(responses)) { BaseAddress = new Uri("http://api.test/") };
        context.Services.AddSingleton(new BloodBankApiClient(http));
        context.Services.AddSingleton(new UserSession(new DevModeState { Enabled = true }));
        context.Services.AddMemoryCache();
        context.Services.TryAddSingleton<ReportDownloadCache>();
        context.Services.TryAddSingleton<UserPreferences>();
        context.Services.TryAddSingleton<ListMemory>();
        context.Services.TryAddSingleton<UndoService>();
        context.Services.TryAddSingleton<SystemMode>();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
    }

    /// <summary>For a page that asks whether it is interactive, such as sign-in. Call it after every service is added.</summary>
    public static void Interactive(BunitContext context) =>
        context.Renderer.SetRendererInfo(new Microsoft.AspNetCore.Components.RendererInfo("Server", isInteractive: true));

    private sealed class Handler(IReadOnlyDictionary<string, object> responses) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responses.TryGetValue(request.RequestUri!.AbsolutePath, out var body)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body, body.GetType(), options: ClinicalJson.WebOptions) }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
