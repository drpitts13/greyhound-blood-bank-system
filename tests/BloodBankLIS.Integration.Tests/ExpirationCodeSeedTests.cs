using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.ValueObjects;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Integration.Tests;

// TEST-BB-1504 (end-user testing loop 3 tick 157): the common expiration offsets are ready to pick on Expiration codes,
// including the long collection-relative dating a freeze takes; seeding twice adds each once.
public class ExpirationCodeSeedTests : IDisposable
{
    private readonly SqliteContextFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task CommonOffsets_AreSeededOnce()
    {
        await using (var db = _factory.Create())
        {
            await DatabaseSeeder.SeedAsync(db);
        }

        await using (var again = _factory.Create())
        {
            await DatabaseSeeder.SeedAsync(again);
        }

        await using var v = _factory.Create();
        var codes = await v.ExpirationModificationCodes.AsNoTracking().ToListAsync();
        Assert.Equal(codes.Count, codes.Select(c => c.Code).Distinct().Count());
        var byCode = codes.ToDictionary(c => c.Code);
        foreach (var (code, amount, unit, relative) in new[]
        {
            ("4H", 4, ExpirationOffsetUnit.Hours, ExpirationRelativeTo.ModificationDateTime),
            ("6H", 6, ExpirationOffsetUnit.Hours, ExpirationRelativeTo.ModificationDateTime),
            ("24H", 24, ExpirationOffsetUnit.Hours, ExpirationRelativeTo.ModificationDateTime),
            ("5D", 5, ExpirationOffsetUnit.Days, ExpirationRelativeTo.ModificationDateTime),
            ("14D", 14, ExpirationOffsetUnit.Days, ExpirationRelativeTo.ModificationDateTime),
            ("28D", 28, ExpirationOffsetUnit.Days, ExpirationRelativeTo.ModificationDateTime),
            ("42D", 42, ExpirationOffsetUnit.Days, ExpirationRelativeTo.CollectionDateTime),
            ("365D", 365, ExpirationOffsetUnit.Days, ExpirationRelativeTo.CollectionDateTime),
            ("3650D", 3650, ExpirationOffsetUnit.Days, ExpirationRelativeTo.CollectionDateTime)
        })
        {
            Assert.True(byCode.TryGetValue(code, out var c), code);
            Assert.Equal((amount, unit, relative, true), (c!.OffsetAmount, c.OffsetUnit, c.RelativeTo, c.IsActive));
        }
    }
}
