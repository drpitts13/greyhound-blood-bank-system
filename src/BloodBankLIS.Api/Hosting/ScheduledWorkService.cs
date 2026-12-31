using BloodBankLIS.Application.Audit;
using BloodBankLIS.Application.Desk;
using BloodBankLIS.Application.Reporting;
using BloodBankLIS.Application.Supply;

namespace BloodBankLIS.Api.Hosting;

/// <summary>
/// Runs work that comes due by the clock: scheduled reports, the downtime packet, and the audit trail
/// check. Looks every <c>Scheduler:CheckSeconds</c> (default 60; 0 turns it off).
/// </summary>
public sealed class ScheduledWorkService(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<ScheduledWorkService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var seconds = configuration.GetValue("Scheduler:CheckSeconds", 60);
        if (seconds <= 0) return;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(seconds));
        try
        {
            // The first look waits one interval, so startup and seeding finish first.
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunAsync("Scheduled reports", async services =>
                {
                    var ran = await services.GetRequiredService<ReportScheduleService>().RunDueAsync(stoppingToken);
                    if (ran > 0) logger.LogInformation("Scheduled reports: {Count} stored.", ran);
                }, stoppingToken);
                await RunAsync("Downtime packet", async services =>
                {
                    var packet = services.GetRequiredService<DowntimePacketService>();
                    if (!await packet.IsDueAsync(stoppingToken)) return;
                    var built = await packet.BuildAsync(stoppingToken);
                    if (built.Succeeded) logger.LogInformation("Downtime packet built.");
                    else logger.LogWarning("Downtime packet: {Problem}", built.Error);
                }, stoppingToken);
                await RunAsync("Ended holds", async services =>
                {
                    var (released, problems) = await services.GetRequiredService<HoldService>().ReleaseEndedAsync(stoppingToken);
                    if (released > 0) logger.LogInformation("Ended holds: {Count} released.", released);
                    if (problems.Count > 0) logger.LogWarning("Ended holds not released: {Problems}", string.Join("; ", problems));
                }, stoppingToken);
                await RunAsync("Unsaved entries", async services =>
                {
                    var gone = await services.GetRequiredService<BloodBankLIS.Application.Workspace.EntryDraftService>().DeleteExpiredAsync(stoppingToken);
                    if (gone > 0) logger.LogInformation("Unsaved entries: {Count} older than a day deleted.", gone);
                }, stoppingToken);
                await RunAsync("Standing orders", async services =>
                {
                    var made = await services.GetRequiredService<StandingOrderService>().DraftDueAsync(stoppingToken);
                    if (made > 0) logger.LogInformation("Standing orders: {Count} drafted.", made);
                }, stoppingToken);
                await RunAsync("Restore test", async services =>
                {
                    var restore = services.GetRequiredService<BloodBankLIS.Infrastructure.Persistence.RestoreTestService>();
                    if (!await restore.IsDueAsync(stoppingToken)) return;
                    if (await restore.RunAsync("Scheduled", stoppingToken) is not { } test) return;
                    if (test.Passed) logger.LogInformation("Restore test passed. {Detail}", test.Detail);
                    else logger.LogCritical("Restore test failed. {Detail}", test.Detail);
                }, stoppingToken);
                await RunAsync("Audit trail check", async services =>
                {
                    var chain = services.GetRequiredService<AuditChainService>();
                    if (!await chain.IsDueAsync(stoppingToken)) return;
                    var check = await chain.CheckAsync(stoppingToken);
                    if (check.Passed) logger.LogInformation("Audit trail check passed: {Rows} rows.", check.RowsChecked);
                    else logger.LogCritical("Audit trail check failed: {Message}", check.Message);
                }, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Shutting down.
        }
    }

    private async Task RunAsync(string name, Func<IServiceProvider, Task> work, CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopes.CreateScope();
            await work(scope.ServiceProvider);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(ex, "{Work} failed.", name);
        }
    }
}
