using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Api.Hosting;

/// <summary>
/// Outside development nothing updates the database by itself. This software and the database must be the same version,
/// so it does not start on one that is older or newer than itself.
/// </summary>
public static class DatabaseVersionGuard
{
    public static string? Problem(IReadOnlyCollection<string> applied, IReadOnlyCollection<string> known) =>
        DatabaseUpdateRule.Unknown(applied, known) is { Count: > 0 } newer ? $"The database was used with a newer version of this software. It has {newer[^1]}. Start the newer version."
        : known.Except(applied, StringComparer.Ordinal).Count() is > 0 and var missing ? $"The database needs {missing} {(missing == 1 ? "update" : "updates")} before this version can start. Run Update-BloodBank.ps1 from the installation package."
        : null;

    public static async Task CheckAsync(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<BloodBankDbContext>();
        if (!context.Database.IsSqlServer()) return;
        string? problem;
        try
        {
            problem = Problem([.. await context.Database.GetAppliedMigrationsAsync()], [.. context.Database.GetMigrations()]);
        }
        catch (SqlException ex)
        {
            // The server may still be starting. The health check reports it, and requests fail until it answers.
            app.Logger.LogError(ex, "The database did not answer, so its version was not checked.");
            return;
        }

        if (problem is not null) throw new InvalidOperationException(problem);
    }
}
