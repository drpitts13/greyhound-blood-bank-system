using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;

namespace BloodBankLIS.DbMigrator;

/// <summary>What the installation package runs. Returns 0 when done, 1 when stopped with the live database as it was, 2 when it may be part way.</summary>
internal static class UpdateCommands
{
    public static readonly string[] Names = ["status", "install", "check", "update", "grant"];

    public static async Task<int> RunAsync(string[] args)
    {
        var connection = Value(args, "--connection") ?? Environment.GetEnvironmentVariable("BLOODBANK_DB");
        if (string.IsNullOrWhiteSpace(connection)) return Fail("Give the database with --connection, or set BLOODBANK_DB.");
        try
        {
            var update = new DatabaseUpdate(connection, Console.WriteLine);
            switch (args[0])
            {
                case "status":
                    var plan = await update.PlanAsync();
                    Console.WriteLine(!plan.Exists ? "New: the database does not exist yet."
                        : plan.Unknown.Count > 0 ? "Newer: the database was used with a newer version than this package."
                        : plan.Pending.Count > 0 ? $"Older: {plan.Pending.Count} updates to apply." : "Current: nothing to apply.");
                    return 0;
                case "install":
                    if (Value(args, "--admin") is not { Length: > 0 } admin) return Fail("Name the first administrator with --admin.");
                    var password = await update.InstallAsync(admin, Value(args, "--admin-name") ?? admin, args.Contains("--practice"));
                    Console.WriteLine($"Installed. Sign in as {admin} with this password. It works once, to choose a new one:");
                    Console.WriteLine(password);
                    return 0;
                case "grant":
                    if (Value(args, "--login") is not { Length: > 0 } login) return Fail("Name the Windows account with --login.");
                    await update.GrantAsync(login);
                    return 0;
                default:
                    if (Value(args, "--backup-folder") is not { Length: > 0 } folder) return Fail("Name a folder the database server can write to with --backup-folder.");
                    var file = args[0] == "check" ? await update.CheckAsync(folder) : await update.UpdateAsync(folder);
                    Console.WriteLine(args[0] == "check" ? "The check passed. The live database was not changed." : $"Updated. Keep the backup until the new version is accepted: {file}");
                    return 0;
            }
        }
        catch (Exception ex) when (ex is DatabaseUpdateException or SqlException)
        {
            return Fail(ex.Message, ex is DatabaseUpdateException { LiveMayHaveChanged: true } ? 2 : 1);
        }
    }

    private static int Fail(string message, int code = 1)
    {
        Console.Error.WriteLine("STOPPED. " + message);
        return code;
    }

    private static string? Value(string[] args, string name) => Array.IndexOf(args, name) is >= 0 and var i && i + 1 < args.Length ? args[i + 1] : null;
}
