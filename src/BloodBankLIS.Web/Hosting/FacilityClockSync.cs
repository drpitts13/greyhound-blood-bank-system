using System.Net.Http.Json;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Web.Services;

namespace BloodBankLIS.Web.Hosting;

/// <summary>
/// Keeps this site on the same clock as the API. The top bar always names the zone in use, so a time on screen is
/// labeled correctly even in the moment before the first answer.
/// </summary>
public sealed class FacilityClockSync(IHttpClientFactory clients, IConfiguration configuration, SystemMode mode, ILogger<FacilityClockSync> logger) : BackgroundService
{
    private static readonly TimeSpan Settled = TimeSpan.FromSeconds(30), Starting = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var address = new Uri(new Uri(configuration["Api:BaseUrl"] ?? BloodBankApiClient.DefaultBaseUrl), "api/facility/clock");
        var known = false;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var clock = await clients.CreateClient(nameof(BloodBankApiClient)).GetFromJsonAsync<FacilityClockDto>(address, stoppingToken);
                mode.Current = await clients.CreateClient(nameof(BloodBankApiClient)).GetFromJsonAsync<EnvironmentVm>(new Uri(address, "../environment"), stoppingToken) ?? mode.Current;
                known = clock is not null && FacilityTime.Use(clock.ZoneId);
                if (!known) logger.LogError("This server does not know the facility time zone {Zone}. Times are shown in {Current}.", clock?.ZoneId, FacilityTime.Zone.Id);
            }
            catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException || (ex is OperationCanceledException && !stoppingToken.IsCancellationRequested))
            {
                logger.LogDebug(ex, "The API has not answered with the facility clock yet.");
            }

            try { await Task.Delay(known ? Settled : Starting, stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }
}
