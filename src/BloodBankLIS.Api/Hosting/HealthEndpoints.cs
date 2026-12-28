using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BloodBankLIS.Api.Hosting;

/// <summary>
/// For a monitor or load balancer. "live" means the process answers; "ready" means it can also
/// use its database. Both need no sign-in, so they say only Healthy or Unhealthy.
/// </summary>
public static class HealthEndpoints
{
    public static void AddBloodBankHealth(this IServiceCollection services) =>
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

    public static void MapBloodBankHealth(this WebApplication app)
    {
        app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
        app.MapHealthChecks("/health/ready");
    }
}

public sealed class DatabaseHealthCheck(BloodBankDbContext context, ILogger<DatabaseHealthCheck> logger) : IHealthCheck
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext healthContext, CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Limit);
        try
        {
            // Reads a table, not just the connection, so a database without its schema is not "ready".
            await context.SystemSettings.AsNoTracking().AnyAsync(timeout.Token);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "The database did not answer the health check.");
            return HealthCheckResult.Unhealthy();
        }
    }
}
