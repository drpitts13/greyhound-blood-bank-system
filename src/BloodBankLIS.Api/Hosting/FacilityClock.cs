using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Api.Hosting;

/// <summary>Tells the site which clock the facility uses. It names only the zone, so it needs no sign-in.</summary>
public static class FacilityClock
{
    public static void MapFacilityClock(this WebApplication app) =>
        app.MapGet("/api/facility/clock", () => Results.Ok(new FacilityClockDto(FacilityTime.Zone.Id))).WithTags("Facility");

    /// <summary>Reads the saved zone at startup. A zone this server does not know stops the start, because the times would be wrong.</summary>
    public static async Task LoadAsync(BloodBankDbContext context, CancellationToken ct = default)
    {
        var saved = await context.Set<SystemSetting>().AsNoTracking().Where(s => s.Key == FacilityPolicyKeys.TimeZone).Select(s => s.Value).FirstOrDefaultAsync(ct);
        if (!FacilityTime.Use(string.IsNullOrWhiteSpace(saved) ? FacilityTime.DefaultZoneId : saved))
            throw new InvalidOperationException($"This server does not know the facility time zone '{saved}'. Install time zone data or correct the {FacilityPolicyKeys.TimeZone} setting.");
    }
}
