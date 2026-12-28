using BloodBankLIS.Application.Reporting;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Reporting;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Infrastructure.Persistence;

public static partial class DatabaseSeeder
{
    /// <summary>
    /// Inserts the eight system reports when their codes are missing, and grants
    /// <c>report.run</c> to operational roles on databases created before reporting.
    /// </summary>
    private static async Task EnsureReportDefinitionsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var existing = await context.ReportDefinitions.Select(row => row.Code).ToListAsync(ct);
        var missing = ReportSeedCatalog.Create()
            .Where(row => !existing.Contains(row.Code, StringComparer.OrdinalIgnoreCase))
            .ToList();
        if (missing.Count > 0)
        {
            context.ReportDefinitions.AddRange(missing);
            await context.SaveChangesAsync(ct);
        }

        // Pass 120: system reports cannot be edited (they are cloned to change), so their layout follows the catalog;
        // a column added to a system report (the physician statement on emergency releases) reaches existing databases.
        var catalog = ReportSeedCatalog.Create().ToDictionary(r => r.Code, StringComparer.OrdinalIgnoreCase);
        var stale = (await context.ReportDefinitions.Where(r => r.IsSystemOwned).ToListAsync(ct))
            .Where(r => catalog.TryGetValue(r.Code, out var seed) && seed.LayoutJson != r.LayoutJson)
            .ToList();
        foreach (var report in stale)
        {
            report.LayoutJson = catalog[report.Code].LayoutJson;
        }

        if (stale.Count > 0)
        {
            await context.SaveChangesAsync(ct);
        }

        await GrantReportRunAsync(context, ct);
    }

    private static async Task GrantReportRunAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var run = await context.Permissions.FirstOrDefaultAsync(p => p.Code == PermissionCodes.ReportRun, ct);
        if (run is null)
            return;

        var roleNames = new[]
        {
            "Administrator", "Dev Admin", "Supervisor", "Technologist",
            "Inventory Manager", "Auditor", "ReadOnly"
        };
        var roles = await context.Roles.Where(role => roleNames.Contains(role.Name)).ToListAsync(ct);
        var changed = false;
        foreach (var role in roles)
        {
            if (await context.RolePermissions.AnyAsync(rp => rp.RoleId == role.Id && rp.PermissionId == run.Id, ct))
                continue;

            context.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = run.Id });
            changed = true;
        }

        if (changed)
            await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureReportViewsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        // The views' months follow the facility's clock, so its zone is read first.
        var zone = await context.Set<SystemSetting>().AsNoTracking()
            .Where(s => s.Key == FacilityPolicyKeys.TimeZone).Select(s => s.Value).FirstOrDefaultAsync(ct);
        if (!string.IsNullOrWhiteSpace(zone)) FacilityTime.Use(zone);
        ReportViewSql.Apply(sql => context.Database.ExecuteSqlRaw(sql), context.Database.ProviderName ?? string.Empty);
    }
}
