using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Integration.Tests;

/// <summary>
/// Builds a <see cref="BloodBankDbContext"/> backed by an in-memory SQLite database.
/// The schema is created from the model via EnsureCreated. (CI validates the
/// SQL Server migration separately; SQLite lets these tests run anywhere.)
/// The schema is built once per test run and copied into each factory's own private
/// database, so tests stay isolated without each one rebuilding every table.
/// </summary>
public sealed class SqliteContextFactory : IDisposable
{
    private static readonly Lazy<SqliteConnection> Template = new(BuildTemplate);

    /// <summary>The same schema after one real <see cref="DatabaseSeeder.SeedAsync"/> run.</summary>
    private static readonly Lazy<SqliteConnection> SeededTemplate = new(BuildSeededTemplate);

    private static readonly Lock TemplateLock = new();

    private static readonly Lock SeededTemplateLock = new();

    private readonly SqliteConnection _connection;

    public FixedClock Clock { get; } = new(new DateTime(2026, 5, 30, 12, 0, 0, DateTimeKind.Utc));

    public TestCurrentUser CurrentUser { get; } = new("tech-test", "WORKSTATION-1");

    public SqliteContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        // One SqliteConnection is not safe for concurrent use, and test classes run in parallel.
        lock (TemplateLock)
        {
            Template.Value.BackupDatabase(_connection);
        }
    }

    public BloodBankDbContext Create() => Create(_connection, Clock, CurrentUser);

    /// <summary>
    /// Seeds this database for a test that only needs the seeded catalogs and users.
    /// A database nothing has written to receives a copy of the seeded template; any
    /// other database runs the real seeder. Row timestamps in the copy are the default
    /// clock's. Tests of the seeder itself must call <see cref="DatabaseSeeder"/>.
    /// </summary>
    public async Task SeedAsync()
    {
        await using var context = Create();
        if (await context.AuditEvents.CountAsync() != PristineAuditCount.Value)
        {
            await DatabaseSeeder.SeedAsync(context);
            return;
        }

        lock (SeededTemplateLock)
        {
            SeededTemplate.Value.BackupDatabase(_connection);
        }
    }

    private static readonly Lazy<int> PristineAuditCount = new(() =>
    {
        lock (TemplateLock)
        {
            using var command = Template.Value.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM AuditEvents";
            return Convert.ToInt32(command.ExecuteScalar());
        }
    });

    private static SqliteConnection BuildSeededTemplate()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        lock (TemplateLock)
        {
            Template.Value.BackupDatabase(connection);
        }

        var clock = new FixedClock(new DateTime(2026, 5, 30, 12, 0, 0, DateTimeKind.Utc));
        using var context = Create(connection, clock, new TestCurrentUser("tech-test", "WORKSTATION-1"));
        DatabaseSeeder.SeedAsync(context).GetAwaiter().GetResult();
        return connection;
    }

    private static BloodBankDbContext Create(SqliteConnection connection, FixedClock clock, TestCurrentUser user)
    {
        var options = new DbContextOptionsBuilder<BloodBankDbContext>()
            .UseSqlite(connection)
            .Options;

        return new BloodBankDbContext(options, clock, user);
    }

    private static SqliteConnection BuildTemplate()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var clock = new FixedClock(new DateTime(2026, 5, 30, 12, 0, 0, DateTimeKind.Utc));
        using var context = Create(connection, clock, new TestCurrentUser("tech-test", "WORKSTATION-1"));
        context.Database.EnsureCreated();
        TestCatalogSeeder.EnsureSpecimenTypesAsync(context, clock.UtcNow).GetAwaiter().GetResult();

        // The shipped default requires a second verifier at issue and bedside (TEST-BB-397). These tests run as a
        // facility that has turned it off (OCD-008); tests about the second verifier turn it back on themselves.
        context.SystemSettings.Add(new Domain.Entities.SystemSetting
        {
            Key = Domain.Rules.FacilityPolicyKeys.RequireSecondVerifier,
            Value = "false",
            Category = "Transfusion"
        });
        context.SaveChanges();
        return connection;
    }

    public void Dispose() => _connection.Dispose();
}

public sealed class FixedClock : IClock
{
    public FixedClock(DateTime utcNow) => UtcNow = utcNow;

    public DateTime UtcNow { get; set; }
}

public sealed class TestCurrentUser : ICurrentUser
{
    public TestCurrentUser(string userName, string? workstation)
    {
        UserName = userName;
        Workstation = workstation;
    }

    public string UserName { get; }

    public string? Workstation { get; }
}
