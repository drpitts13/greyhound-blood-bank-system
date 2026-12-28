using System.Data.Common;
using System.Globalization;

namespace BloodBankLIS.Infrastructure.Persistence;

/// <summary>Restores a backup under a new name beside the live database, and removes it again.</summary>
internal static class SqlServerCopy
{
    /// <summary>The name is always new, so nothing that exists can be overwritten. REPLACE is never used.</summary>
    public static async Task RestoreAsync(DbConnection server, string backupFile, string name, CancellationToken ct)
    {
        var folder = await ReadAsync(server, "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(260))", ct) ?? throw new InvalidOperationException("The database server does not say where its files go.");
        var files = new List<(string Logical, string Kind)>();
        await using (var list = Command(server, "RESTORE FILELISTONLY FROM DISK = @value", backupFile))
        await using (var reader = await list.ExecuteReaderAsync(ct))
        {
            while (await reader.ReadAsync(ct)) files.Add((reader.GetString(0), reader.GetString(2)));
        }

        var moves = string.Join(", ", files.Select((f, i) => $"MOVE {Quote(f.Logical)} TO {Quote(Path.Combine(folder, $"{name}_{i}{(f.Kind == "L" ? ".ldf" : ".mdf")}"))}"));
        await using var restore = Command(server, $"RESTORE DATABASE [{name}] FROM DISK = @value WITH CHECKSUM, RECOVERY, {moves}", backupFile);
        await restore.ExecuteNonQueryAsync(ct);
    }

    public static async Task CheckAsync(DbConnection server, string name, CancellationToken ct)
    {
        await using var check = Command(server, $"DBCC CHECKDB ([{name}]) WITH NO_INFOMSGS");
        await check.ExecuteNonQueryAsync(ct);
    }

    public static async Task DropAsync(DbConnection server, string name)
    {
        await server.ChangeDatabaseAsync("master", CancellationToken.None);
        await using var drop = Command(server, $"IF DB_ID({Quote(name)}) IS NOT NULL BEGIN IF DATABASEPROPERTYEX({Quote(name)}, 'Status') = 'ONLINE' ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END");
        await drop.ExecuteNonQueryAsync(CancellationToken.None);
    }

    public static DbCommand Command(DbConnection connection, string sql, string? value = null)
    {
        var command = connection.CreateCommand();
        (command.CommandText, command.CommandTimeout) = (sql, 3600);
        if (value is null) return command;
        var parameter = command.CreateParameter();
        (parameter.ParameterName, parameter.Value) = ("@value", value);
        command.Parameters.Add(parameter);
        return command;
    }

    public static async Task<string?> ReadAsync(DbConnection connection, string sql, CancellationToken ct)
    {
        await using var command = Command(connection, sql);
        return await command.ExecuteScalarAsync(ct) is { } value and not DBNull ? Convert.ToString(value, CultureInfo.InvariantCulture) : null;
    }

    private static string Quote(string text) => $"N'{text.Replace("'", "''", StringComparison.Ordinal)}'";
}
