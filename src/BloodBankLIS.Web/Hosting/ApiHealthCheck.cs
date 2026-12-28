using BloodBankLIS.Web.Services;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BloodBankLIS.Web.Hosting;

/// <summary>The screens are of no use without the API, so this site is ready only when the API is.</summary>
public sealed class ApiHealthCheck(IHttpClientFactory clients, IConfiguration configuration) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));
        try
        {
            var api = new Uri(configuration["Api:BaseUrl"] ?? BloodBankApiClient.DefaultBaseUrl);
            using var response = await clients.CreateClient(nameof(BloodBankApiClient)).GetAsync(new Uri(api, "health/ready"), timeout.Token);
            return response.IsSuccessStatusCode ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested && ex is HttpRequestException or OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy();
        }
    }
}
