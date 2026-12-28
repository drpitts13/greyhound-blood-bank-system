using System.Data.Common;
using System.Globalization;
using System.Security.Cryptography;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Rules;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Infrastructure.Persistence;

public sealed record RestoreTestDto(long Id, string FileName, DateTime BackupUtc, string Trigger, string RequestedBy, DateTime StartedUtc, DateTime? CompletedUtc, bool Passed, string Detail);

/// <summary>
/// Proves that a backup can be read back. The newest good backup is restored into a separate copy with a name of its
/// own, checked, compared with what was noted when it was written, and removed. The live database is only read.
/// </summary>
public sealed class RestoreTestService(BloodBankDbContext db, FacilityPolicyService policy, IClock clock, ICurrentUser user)
{
    private bool IsSqlite => db.Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true;

    public async Task<IReadOnlyList<RestoreTestDto>> ListAsync(CancellationToken ct = default) =>
        (await db.RestoreTests.AsNoTracking().Include(t => t.Backup).OrderByDescending(t => t.StartedUtc).ThenByDescending(t => t.Id).Take(20).ToListAsync(ct)).Select(ToDto).ToList();

    public async Task<bool> IsDueAsync(CancellationToken ct = default)
    {
        var days = await policy.GetIntAsync(FacilityPolicyKeys.RestoreTestDays, 30, ct);
        if (days <= 0 || await NewestAsync(ct) is null) return false;
        var last = await db.RestoreTests.MaxAsync(t => (DateTime?)t.StartedUtc, ct);
        return last is null || last <= clock.UtcNow.AddDays(-days);
    }

    /// <summary>Null when there is no good backup to test.</summary>
    public async Task<RestoreTestDto?> RunAsync(string trigger, CancellationToken ct = default)
    {
        if (await NewestAsync(ct) is not { } backup) return null;
        var test = new RestoreTest { DatabaseBackupId = backup.Id, Trigger = trigger, RequestedBy = user.UserName, StartedUtc = clock.UtcNow };
        try
        {
            test.Detail = IsSqlite ? await TestSqliteAsync(backup, ct) : await TestSqlServerAsync(backup, ct);
            test.Passed = true;
        }
        catch (Exception ex) when (ex is DbException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            test.Detail = ex.Message.Length > 2000 ? ex.Message[..2000] : ex.Message;
        }

        test.CompletedUtc = clock.UtcNow;
        db.RestoreTests.Add(test);
        await db.SaveChangesAsync(ct);
        test.Backup = backup;
        return ToDto(test);
    }

    private async Task<DatabaseBackup?> NewestAsync(CancellationToken ct) =>
        (await db.DatabaseBackups.AsNoTracking().Where(b => b.FileDeletedUtc == null).OrderByDescending(b => b.StartedUtc).Take(50).ToListAsync(ct)).FirstOrDefault(DatabaseBackupRule.IsGood);

    private async Task<string> TestSqliteAsync(DatabaseBackup backup, CancellationToken ct)
    {
        if (!File.Exists(backup.FilePath)) throw new IOException("The backup file is no longer where it was written.");
        var folder = Directory.CreateTempSubdirectory("bblis-restore-");
        try
        {
            var copy = Path.Combine(folder.FullName, "restored.db");
            File.Copy(backup.FilePath, copy);
            await using (var stream = File.OpenRead(copy))
            {
                if (backup.Sha256 is not null && Convert.ToHexString(await SHA256.HashDataAsync(stream, ct)) != backup.Sha256) throw new InvalidOperationException("The backup file is not the one that was written. It changed or was damaged.");
            }

            await using var restored = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = copy, Pooling = false }.ToString());
            await restored.OpenAsync(ct);
            if (await ReadAsync(restored, "PRAGMA integrity_check", ct) is not "ok") throw new InvalidOperationException("The restored copy did not pass the integrity check.");
            return await CompareAsync(restored, backup, ct);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private async Task<string> TestSqlServerAsync(DatabaseBackup backup, CancellationToken ct)
    {
        var live = db.Database.GetDbConnection();
        var name = $"{live.Database}_RestoreTest_{Guid.NewGuid():N}";
        await using var server = (DbConnection)Activator.CreateInstance(live.GetType(), db.Database.GetConnectionString()!)!;
        await server.OpenAsync(ct);
        await server.ChangeDatabaseAsync("master", ct);
        var folder = await ReadAsync(server, "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(260))", ct) ?? throw new InvalidOperationException("The database server does not say where its files go.");
        var files = new List<(string Logical, string Kind)>();
        await using (var list = Command(server, "RESTORE FILELISTONLY FROM DISK = @file", backup.FilePath))
        await using (var reader = await list.ExecuteReaderAsync(ct))
        {
            while (await reader.ReadAsync(ct)) files.Add((reader.GetString(0), reader.GetString(2)));
        }

        var moves = string.Join(", ", files.Select((f, i) => $"MOVE {Quote(f.Logical)} TO {Quote(Path.Combine(folder, $"{name}_{i}{(f.Kind == "L" ? ".ldf" : ".mdf")}"))}"));
        try
        {
            // The name is new, so nothing that exists can be overwritten. REPLACE is never used.
            await using (var restore = Command(server, $"RESTORE DATABASE [{name}] FROM DISK = @file WITH CHECKSUM, RECOVERY, {moves}", backup.FilePath)) await restore.ExecuteNonQueryAsync(ct);
            await using (var check = Command(server, $"DBCC CHECKDB ([{name}]) WITH NO_INFOMSGS")) await check.ExecuteNonQueryAsync(ct);
            await server.ChangeDatabaseAsync(name, ct);
            return await CompareAsync(server, backup, ct);
        }
        finally
        {
            await server.ChangeDatabaseAsync("master", CancellationToken.None);
            await using var drop = Command(server, $"IF DB_ID({Quote(name)}) IS NOT NULL BEGIN IF DATABASEPROPERTYEX({Quote(name)}, 'Status') = 'ONLINE' ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END");
            await drop.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    /// <summary>The audit trail grows with every change, so its length and last seal show that the copy is whole.</summary>
    private static async Task<string> CompareAsync(DbConnection restored, DatabaseBackup backup, CancellationToken ct)
    {
        async Task<long> CountAsync(string table) => Convert.ToInt64(await ReadAsync(restored, $"SELECT COUNT(*) FROM \"{table}\"", ct), CultureInfo.InvariantCulture);
        var audit = await CountAsync("AuditEvents");
        if (backup.AuditEventCount is long expected && audit < expected) throw new InvalidOperationException($"The restored copy has {audit} audit rows. {expected} were there when it was written.");
        if (backup.LastAuditHash is { } hash)
        {
            await using var find = Command(restored, "SELECT COUNT(*) FROM \"AuditEvents\" WHERE \"RecordHash\" = @file", hash);
            if (Convert.ToInt64(await find.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) == 0) throw new InvalidOperationException("The last audit row noted at backup is missing from the restored copy.");
        }

        return $"Restored and checked: {await CountAsync("Patients")} patients, {await CountAsync("BloodProducts")} units, {audit} audit rows.";
    }

    private static DbCommand Command(DbConnection connection, string sql, string? file = null)
    {
        var command = connection.CreateCommand();
        (command.CommandText, command.CommandTimeout) = (sql, 3600);
        if (file is null) return command;
        var parameter = command.CreateParameter();
        (parameter.ParameterName, parameter.Value) = ("@file", file);
        command.Parameters.Add(parameter);
        return command;
    }

    private static async Task<string?> ReadAsync(DbConnection connection, string sql, CancellationToken ct)
    {
        await using var command = Command(connection, sql);
        return Convert.ToString(await command.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
    }

    private static string Quote(string text) => $"N'{text.Replace("'", "''", StringComparison.Ordinal)}'";

    private static RestoreTestDto ToDto(RestoreTest t) => new(t.Id, Path.GetFileName(t.Backup!.FilePath), t.Backup.StartedUtc, t.Trigger, t.RequestedBy, t.StartedUtc, t.CompletedUtc, t.Passed, t.Detail);
}
