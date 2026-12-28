using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Infrastructure.Common;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace BloodBankLIS.Integration.Tests;

public class DevelopmentSqliteBootstrapTests
{
    [Fact]
    public async Task InitializeAsync_RecreatesWhenRequiredColumnMissing()
    {
        var path = Path.Combine(Path.GetTempPath(), $"gbb-bootstrap-{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<BloodBankDbContext>()
                .UseSqlite($"Data Source={path}")
                .Options;
            await using var context = new BloodBankDbContext(
                options,
                new SystemClock(),
                new StaticCurrentUser("test"));

            await context.Database.EnsureCreatedAsync();
            Assert.True(await ColumnExistsAsync(context, "TestServiceBillings", "ChargeCodeId"));

            await context.Database.ExecuteSqlRawAsync(
                """
                PRAGMA foreign_keys = OFF;
                DROP TABLE "TestServiceBillings";
                CREATE TABLE "TestServiceBillings" (
                    "Id" INTEGER PRIMARY KEY,
                    "BillingCode" TEXT NOT NULL,
                    "Description" TEXT NULL,
                    "Price" TEXT NULL,
                    "Trigger" INTEGER NOT NULL,
                    "TestCode" TEXT NOT NULL,
                    "IsActive" INTEGER NOT NULL,
                    "CreatedUtc" TEXT NOT NULL,
                    "CreatedBy" TEXT NOT NULL,
                    "ModifiedUtc" TEXT NULL,
                    "ModifiedBy" TEXT NULL,
                    "RowVersion" BLOB NULL
                );
                PRAGMA foreign_keys = ON;
                """);
            Assert.False(await ColumnExistsAsync(context, "TestServiceBillings", "ChargeCodeId"));

            await DevelopmentSqliteBootstrap.InitializeAsync(context, NullLogger.Instance);

            Assert.True(await ColumnExistsAsync(context, "TestServiceBillings", "ChargeCodeId"));
            Assert.True(await ColumnExistsAsync(context, "ProductBillings", "ChargeCodeId"));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task InitializeAsync_AddsAuditChainHeadAtTheExistingTip()
    {
        var path = Path.Combine(Path.GetTempPath(), $"gbb-bootstrap-{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<BloodBankDbContext>()
                .UseSqlite($"Data Source={path}")
                .Options;
            await using var context = new BloodBankDbContext(
                options,
                new SystemClock(),
                new StaticCurrentUser("test"));

            await context.Database.EnsureCreatedAsync();
            context.Patients.Add(new Patient
            {
                MedicalRecordNumber = "MRN-BOOT-HEAD",
                LastName = "Head",
                FirstName = "Chain",
                DateOfBirth = new DateOnly(1980, 1, 1),
                Sex = Sex.Female
            });
            await context.SaveChangesAsync();
            var tip = await context.AuditEvents.OrderByDescending(a => a.Id).Select(a => a.RecordHash).FirstAsync();
            await context.Database.ExecuteSqlRawAsync("""DROP TABLE "AuditChainHead";""");

            await DevelopmentSqliteBootstrap.InitializeAsync(context, NullLogger.Instance);

            Assert.True(await context.Patients.AnyAsync(p => p.MedicalRecordNumber == "MRN-BOOT-HEAD"));
            var head = await context.AuditChainHeads.AsNoTracking().SingleAsync();
            Assert.Equal(tip, head.TipHash);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task InitializeAsync_AddsMissingTablesAndNullableColumns_KeepingData()
    {
        var path = Path.Combine(Path.GetTempPath(), $"gbb-bootstrap-{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<BloodBankDbContext>().UseSqlite($"Data Source={path}").Options;
            await using var context = new BloodBankDbContext(options, new SystemClock(), new StaticCurrentUser("test"));
            await context.Database.EnsureCreatedAsync();
            context.UserPreferences.Add(new() { UserName = "test", Key = "ui.theme", Value = "dark" });
            await context.SaveChangesAsync();
            await context.Database.ExecuteSqlRawAsync("DROP TABLE \"RecentItems\"; ALTER TABLE \"UserPreferences\" DROP COLUMN \"ModifiedBy\";");

            await DevelopmentSqliteBootstrap.InitializeAsync(context, NullLogger.Instance);

            Assert.True(await ColumnExistsAsync(context, "RecentItems", "OpenedUtc"));
            Assert.True(await ColumnExistsAsync(context, "UserPreferences", "ModifiedBy"));
            Assert.Equal("dark", (await context.UserPreferences.AsNoTracking().SingleAsync()).Value);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    // A required column on the additive list is added in place: the database and its data are kept, not recreated.
    [Fact]
    public async Task InitializeAsync_AddsAMissingAdditiveColumn_WithoutRecreating()
    {
        var path = Path.Combine(Path.GetTempPath(), $"gbb-bootstrap-{Guid.NewGuid():N}.db");
        try
        {
            var options = new DbContextOptionsBuilder<BloodBankDbContext>()
                .UseSqlite($"Data Source={path}")
                .Options;
            await using var context = new BloodBankDbContext(
                options,
                new SystemClock(),
                new StaticCurrentUser("test"));

            await context.Database.EnsureCreatedAsync();
            context.SystemSettings.Add(new Domain.Entities.SystemSetting { Key = "Test.KeepMe", Value = "1", Description = "marker" });
            await context.SaveChangesAsync();
            await context.Database.ExecuteSqlRawAsync("""ALTER TABLE "ShiftHandoffs" DROP COLUMN "CriticalDeviations";""");
            Assert.False(await ColumnExistsAsync(context, "ShiftHandoffs", "CriticalDeviations"));

            await DevelopmentSqliteBootstrap.InitializeAsync(context, NullLogger.Instance);

            Assert.True(await ColumnExistsAsync(context, "ShiftHandoffs", "CriticalDeviations"));
            Assert.True(await context.SystemSettings.AnyAsync(s => s.Key == "Test.KeepMe"));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static async Task<bool> ColumnExistsAsync(BloodBankDbContext context, string table, string column)
    {
        await context.Database.OpenConnectionAsync();
        try
        {
            await using var command = context.Database.GetDbConnection().CreateCommand();
            command.CommandText = $"PRAGMA table_info(\"{table}\")";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }
    }
}
