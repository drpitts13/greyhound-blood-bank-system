using System.Data.Common;
using System.Globalization;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Infrastructure.Persistence;

/// <param name="Pending">Updates in this package that the database does not have.</param>
/// <param name="Unknown">Updates the database has that this package does not know.</param>
public sealed record DatabaseUpdatePlan(bool Exists, IReadOnlyList<string> Pending, IReadOnlyList<string> Unknown);

/// <summary>A step that must pass did not. The message says which and what to do.</summary>
public sealed class DatabaseUpdateException(string message, Exception? inner = null) : Exception(message, inner)
{
    /// <summary>The live database may be part way between versions.</summary>
    public bool LiveMayHaveChanged { get; init; }
}

/// <summary>
/// Installs or updates the SQL Server database of a live system. An update is first tried on a restored copy of a new
/// backup. The live database is changed only when the copy came through with every row.
/// </summary>
public sealed class DatabaseUpdate(string connectionString, Action<string> say)
{
    // Pooled connections would look like someone else using the database.
    private readonly SqlConnectionStringBuilder _live = new(connectionString) { Pooling = false };

    public async Task<DatabaseUpdatePlan> PlanAsync(CancellationToken ct = default)
    {
        await using var server = await OpenAsync("master", ct);
        await using var find = SqlServerCopy.Command(server, "SELECT COUNT(*) FROM sys.databases WHERE name = @value", _live.InitialCatalog);
        await using var context = Context(_live.InitialCatalog);
        var known = context.Database.GetMigrations().ToList();
        if (Convert.ToInt32(await find.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) == 0) return new(false, known, []);
        var applied = (await context.Database.GetAppliedMigrationsAsync(ct)).ToList();
        return new(true, known.Except(applied, StringComparer.Ordinal).ToList(), DatabaseUpdateRule.Unknown(applied, known));
    }

    /// <summary>A new database with starting settings and one administrator. Returns the password to use once.</summary>
    /// <param name="practice">Adds demonstration accounts, patients, and units, for a training copy.</param>
    public async Task<string> InstallAsync(string userName, string displayName, bool practice = false, CancellationToken ct = default)
    {
        var plan = await PlanAsync(ct);
        if (plan.Exists && plan.Pending.Count == 0) throw new DatabaseUpdateException($"The database {_live.InitialCatalog} is already installed.");
        if (plan.Exists && (await CountsAsync(_live.InitialCatalog, ct)).Count > 0) throw new DatabaseUpdateException($"The database {_live.InitialCatalog} already has tables. Use update instead.");
        say($"Creating {_live.InitialCatalog} on {_live.DataSource}.");
        await using var context = Context(_live.InitialCatalog);
        await context.Database.MigrateAsync(ct);
        say("Adding roles, policies, and example settings.");
        await (practice ? DatabaseSeeder.SeedAsync(context, cancellationToken: ct) : DatabaseSeeder.SeedNewSystemAsync(context, ct));
        var password = SecretHasher.NewTemporaryPassword();
        var role = await context.Roles.FirstAsync(r => r.Name == "Administrator", ct);
        var admin = new User { UserName = userName, DisplayName = displayName, PasswordHash = SecretHasher.Hash(password), MustChangePassword = true };
        admin.UserRoles.Add(new UserRole { RoleId = role.Id });
        context.Users.Add(admin);
        await context.SaveChangesAsync(ct);
        return password;
    }

    /// <summary>Backs up, restores the backup beside the live database, updates the copy, compares it, and removes it.</summary>
    /// <returns>The backup file.</returns>
    public async Task<string> CheckAsync(string backupFolder, CancellationToken ct = default)
    {
        await PlanToUpdateAsync(ct);
        await using var server = await OpenAsync("master", ct);
        var file = Path.Combine(backupFolder, $"{_live.InitialCatalog}-before-update-{DateTime.UtcNow:yyyyMMdd-HHmmss}.bak");
        say($"Backing up to {file}.");
        await StepAsync("The backup could not be written. The folder must be one the database server can write to.", async () =>
        {
            await RunAsync(server, $"BACKUP DATABASE [{_live.InitialCatalog}] TO DISK = @value WITH COPY_ONLY, CHECKSUM, INIT", file, ct);
            await RunAsync(server, "RESTORE VERIFYONLY FROM DISK = @value WITH CHECKSUM", file, ct);
        });

        var copy = $"{_live.InitialCatalog}_UpdateTest_{Guid.NewGuid():N}";
        try
        {
            say("Restoring the backup to a test copy.");
            await StepAsync("The backup could not be restored to a test copy.", async () =>
            {
                await SqlServerCopy.RestoreAsync(server, file, copy, ct);
                await SqlServerCopy.CheckAsync(server, copy, ct);
            });
            say("Trying the update on the test copy.");
            await StepAsync("The update did not work on the test copy.", () => ApplyAsync(copy, ct));
            say("The test copy came through with every row.");
        }
        finally
        {
            await SqlServerCopy.DropAsync(server, copy);
        }

        return file;
    }

    /// <summary>Runs the check, and changes the live database only when it passes.</summary>
    public async Task<string> UpdateAsync(string backupFolder, CancellationToken ct = default)
    {
        await EnsureNobodyIsConnectedAsync(ct);
        var file = await CheckAsync(backupFolder, ct);
        await EnsureNobodyIsConnectedAsync(ct);
        say("Updating the live database.");
        try
        {
            await ApplyAsync(_live.InitialCatalog, ct);
        }
        catch (Exception ex)
        {
            throw new DatabaseUpdateException($"The update stopped part way. Do not start the application. Restore {file}, then start the version that was in use before. {(ex.InnerException ?? ex).Message}", ex) { LiveMayHaveChanged = true };
        }

        say("The live database is up to date.");
        return file;
    }

    /// <summary>Lets the account that runs the application use the database, write backups, and restore test copies. It owns nothing.</summary>
    public async Task GrantAsync(string login, CancellationToken ct = default)
    {
        await using var server = await OpenAsync(_live.InitialCatalog, ct);
        // FROM WINDOWS and ADD MEMBER take no parameters, so the name is quoted by the server itself.
        await RunAsync(server, """
            DECLARE @name nvarchar(300) = QUOTENAME(@value), @sql nvarchar(max);
            IF @name IS NULL THROW 50001, 'The account name is too long.', 1;
            IF SUSER_ID(@value) IS NULL BEGIN SET @sql = N'CREATE LOGIN ' + @name + N' FROM WINDOWS'; EXEC(@sql); END
            IF DATABASE_PRINCIPAL_ID(@value) IS NULL BEGIN SET @sql = N'CREATE USER ' + @name + N' FOR LOGIN ' + @name; EXEC(@sql); END
            SET @sql = N'ALTER ROLE db_datareader ADD MEMBER ' + @name + N'; ALTER ROLE db_datawriter ADD MEMBER ' + @name + N'; ALTER ROLE db_backupoperator ADD MEMBER ' + @name + N'; ALTER SERVER ROLE dbcreator ADD MEMBER ' + @name;
            EXEC(@sql);
            """, login, ct);
        say($"{login} can use {_live.InitialCatalog}, back it up, and restore test copies.");
    }

    private async Task PlanToUpdateAsync(CancellationToken ct)
    {
        var plan = await PlanAsync(ct);
        if (!plan.Exists) throw new DatabaseUpdateException($"The database {_live.InitialCatalog} was not found. Use install for a new system.");
        if (plan.Unknown.Count > 0) throw new DatabaseUpdateException($"The database was already used with a newer version than this package. It has {plan.Unknown[^1]}. Use the newer package.");
        if (plan.Pending.Count == 0) throw new DatabaseUpdateException("The database is already up to date. There is nothing to do.");
        say($"{plan.Pending.Count} database {(plan.Pending.Count == 1 ? "update" : "updates")} to apply:");
        foreach (var name in plan.Pending) say("  " + name);
    }

    private async Task EnsureNobodyIsConnectedAsync(CancellationToken ct)
    {
        await using var server = await OpenAsync("master", ct);
        await using var count = SqlServerCopy.Command(server, "SELECT COUNT(*) FROM sys.dm_exec_sessions WHERE database_id = DB_ID(@value)", _live.InitialCatalog);
        if (Convert.ToInt32(await count.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) is > 0 and var others)
            throw new DatabaseUpdateException($"{others} other {(others == 1 ? "connection is" : "connections are")} using the database. Stop the application first.");
    }

    private async Task ApplyAsync(string database, CancellationToken ct)
    {
        var before = await CountsAsync(database, ct);
        var tip = await TipAsync(database, ct);
        await using (var context = Context(database))
        {
            await context.Database.MigrateAsync(ct);
            await DatabaseSeeder.EnsureProgramRowsAsync(context, ct);
        }

        var losses = DatabaseUpdateRule.Losses(before, await CountsAsync(database, ct));
        if (losses.Count > 0) throw new DatabaseUpdateException("Rows were lost. " + string.Join(" ", losses));
        if (tip is null) return;
        await using var connection = await OpenAsync(database, ct);
        await using var find = SqlServerCopy.Command(connection, "SELECT COUNT(*) FROM AuditEvents WHERE RecordHash = @value", tip);
        if (Convert.ToInt32(await find.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) != 1) throw new DatabaseUpdateException("The audit trail changed.");
    }

    private async Task<Dictionary<string, long>> CountsAsync(string database, CancellationToken ct)
    {
        await using var connection = await OpenAsync(database, ct);
        await using var command = SqlServerCopy.Command(connection, "SELECT t.name, SUM(p.rows) FROM sys.tables t JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1) GROUP BY t.name");
        await using var reader = await command.ExecuteReaderAsync(ct);
        var counts = new Dictionary<string, long>(StringComparer.Ordinal);
        while (await reader.ReadAsync(ct)) counts[reader.GetString(0)] = reader.GetInt64(1);
        return counts;
    }

    private async Task<string?> TipAsync(string database, CancellationToken ct)
    {
        await using var connection = await OpenAsync(database, ct);
        return await SqlServerCopy.ReadAsync(connection, "SELECT TOP 1 RecordHash FROM AuditEvents WHERE RecordHash IS NOT NULL AND RecordHash <> '' ORDER BY Id DESC", ct);
    }

    private static async Task StepAsync(string failure, Func<Task> step)
    {
        try
        {
            await step();
        }
        catch (Exception ex) when (ex is DbException or DatabaseUpdateException or DbUpdateException or InvalidOperationException)
        {
            throw new DatabaseUpdateException($"{failure} {(ex is DbUpdateException { InnerException: { } inner } ? inner : ex).Message}", ex);
        }
    }

    private static async Task RunAsync(DbConnection connection, string sql, string value, CancellationToken ct)
    {
        await using var command = SqlServerCopy.Command(connection, sql, value);
        await command.ExecuteNonQueryAsync(ct);
    }

    private async Task<SqlConnection> OpenAsync(string database, CancellationToken ct)
    {
        var connection = new SqlConnection(new SqlConnectionStringBuilder(_live.ConnectionString) { InitialCatalog = database }.ConnectionString);
        await connection.OpenAsync(ct);
        return connection;
    }

    private BloodBankDbContext Context(string database) => new(
        new DbContextOptionsBuilder<BloodBankDbContext>().UseSqlServer(new SqlConnectionStringBuilder(_live.ConnectionString) { InitialCatalog = database }.ConnectionString, sql => sql.CommandTimeout(3600)).Options,
        new SystemClock(), new StaticCurrentUser("update"));
}
