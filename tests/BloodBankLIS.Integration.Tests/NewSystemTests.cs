using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Integration.Tests;

public class NewSystemTests
{
    [Fact]
    public async Task NewLiveSystem_HasSettingsToReview_AndNothingFromTheDemonstration()
    {
        using var factory = new SqliteContextFactory();
        await using var c = factory.Create();
        await DatabaseSeeder.SeedNewSystemAsync(c);

        Assert.Equal(PermissionCodes.All.Count(), await c.Permissions.CountAsync());
        Assert.True(await c.Roles.AnyAsync(r => r.Name == "Administrator"));
        Assert.True(await c.TestDefinitions.AnyAsync() && await c.ProductTypes.AnyAsync() && await c.SystemSettings.AnyAsync());
        Assert.False(await c.Users.AnyAsync());
        Assert.False(await c.Patients.AnyAsync());
        Assert.False(await c.BloodUnits.AnyAsync());
        Assert.False(await c.OrderingProviders.AnyAsync());
        Assert.False(await c.BloodSuppliers.AnyAsync());
        Assert.False(await c.InventoryLocations.AnyAsync());
    }

    [Fact]
    public async Task Update_AddsWhatTheProgramNeeds_AndNoTestsOrRules()
    {
        using var factory = new SqliteContextFactory();
        await using var c = factory.Create();
        await DatabaseSeeder.SeedNewSystemAsync(c);
        await c.RolePermissions.Where(p => p.Permission!.Code == PermissionCodes.AdminAuditReview).ExecuteDeleteAsync();
        await c.Permissions.Where(p => p.Code == PermissionCodes.AdminAuditReview).ExecuteDeleteAsync();
        await c.ReflexRules.ExecuteDeleteAsync();
        c.ChangeTracker.Clear();

        await DatabaseSeeder.EnsureProgramRowsAsync(c);

        Assert.True(await c.RolePermissions.AnyAsync(p => p.Role!.Name == "Administrator" && p.Permission!.Code == PermissionCodes.AdminAuditReview));
        Assert.False(await c.ReflexRules.AnyAsync());
    }
}
