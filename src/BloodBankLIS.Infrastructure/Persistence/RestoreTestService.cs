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
            if (await SqlServerCopy.ReadAsync(restored, "PRAGMA integrity_check", ct) is not "ok") throw new InvalidOperationException("The restored copy did not pass the integrity check.");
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
        try
        {
            await SqlServerCopy.RestoreAsync(server, backup.FilePath, name, ct);
            await SqlServerCopy.CheckAsync(server, name, ct);
            await server.ChangeDatabaseAsync(name, ct);
            return await CompareAsync(server, backup, ct);
        }
        finally
        {
            await SqlServerCopy.DropAsync(server, name);
        }
    }

    /// <summary>The audit trail grows with every change, so its length and last seal show that the copy is whole.</summary>
    private static async Task<string> CompareAsync(DbConnection restored, DatabaseBackup backup, CancellationToken ct)
    {
        async Task<long> CountAsync(string table) => Convert.ToInt64(await SqlServerCopy.ReadAsync(restored, $"SELECT COUNT(*) FROM \"{table}\"", ct), CultureInfo.InvariantCulture);
        var audit = await CountAsync("AuditEvents");
        if (backup.AuditEventCount is long expected && audit < expected) throw new InvalidOperationException($"The restored copy has {audit} audit rows. {expected} were there when it was written.");
        if (backup.LastAuditHash is { } hash)
        {
            await using var find = SqlServerCopy.Command(restored, "SELECT COUNT(*) FROM \"AuditEvents\" WHERE \"RecordHash\" = @value", hash);
            if (Convert.ToInt64(await find.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture) == 0) throw new InvalidOperationException("The last audit row noted at backup is missing from the restored copy.");
        }

        return $"Restored and checked: {await CountAsync("Patients")} patients, {await CountAsync("BloodProducts")} units, {audit} audit rows.";
    }

    private static RestoreTestDto ToDto(RestoreTest t) => new(t.Id, Path.GetFileName(t.Backup!.FilePath), t.Backup.StartedUtc, t.Trigger, t.RequestedBy, t.StartedUtc, t.CompletedUtc, t.Passed, t.Detail);
}
