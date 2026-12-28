using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Infrastructure.Common;

namespace BloodBankLIS.Integration.Tests;

// TEST-BB-328: bedside documents print the facility's local time.
public class FacilityTimeZoneTests
{
    [Fact]
    public void ConfiguredZone_ConvertsAcrossDaylightSaving()
    {
        IFacilityTimeZone tz = FacilityTimeZone.FromId("America/Chicago");

        Assert.Equal(new DateTime(2026, 1, 15, 12, 0, 0), tz.ToLocal(new DateTime(2026, 1, 15, 18, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(new DateTime(2026, 7, 15, 13, 0, 0), tz.ToLocal(new DateTime(2026, 7, 15, 18, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(tz.Zone.DisplayName, tz.Label);
    }

    // TEST-BB-1051: the facility's day of a UTC time (an evening in Chicago is still that date); without a zone, the UTC day.
    [Fact]
    public void FacilityDay_IsTheLocalCalendarDate()
    {
        IFacilityTimeZone tz = FacilityTimeZone.FromId("America/Chicago");
        var eveningUtc = new DateTime(2026, 11, 13, 1, 30, 0, DateTimeKind.Utc);
        Assert.Equal(new DateOnly(2026, 11, 12), FacilityDay.Of(eveningUtc, tz));
        Assert.Equal(new DateOnly(2026, 11, 13), FacilityDay.Of(eveningUtc, null));
    }

    [Fact]
    public void UnspecifiedKind_IsTreatedAsUtc()
    {
        IFacilityTimeZone tz = FacilityTimeZone.FromId("America/Chicago");
        Assert.Equal(new DateTime(2026, 1, 15, 12, 0, 0), tz.ToLocal(new DateTime(2026, 1, 15, 18, 0, 0)));
    }

    // Without a fixed zone the service follows the Facility.TimeZone setting.
    [Fact]
    public void WithoutAFixedZone_FollowsTheFacilitySetting() =>
        Assert.Equal(Domain.Rules.FacilityTime.Zone.Id, new FacilityTimeZone().Zone.Id);
}
