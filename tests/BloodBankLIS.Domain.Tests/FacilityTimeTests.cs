using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Domain.Tests;

/// <summary>Passes the zone in, so these tests never change the clock other tests share.</summary>
public class FacilityTimeTests
{
    private static readonly TimeZoneInfo Eastern = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    private static DateTime Utc(int month, int day, int hour, int minute = 0) => new(2026, month, day, hour, minute, 0, DateTimeKind.Utc);

    [Fact]
    public void ToLocal_And_ToUtc_AreOpposites_InWinterAndSummer()
    {
        Assert.Equal(new DateTime(2026, 1, 5, 7, 30, 0), FacilityTime.ToLocal(Utc(1, 5, 12, 30), Eastern));
        Assert.Equal(new DateTime(2026, 7, 5, 8, 30, 0), FacilityTime.ToLocal(Utc(7, 5, 12, 30), Eastern));
        for (var t = Utc(1, 1, 0); t < Utc(12, 31, 0); t = t.AddHours(5))
        {
            var back = FacilityTime.ToUtc(FacilityTime.ToLocal(t, Eastern), Eastern);
            Assert.Equal(DateTimeKind.Utc, back.Kind);
            // The repeated autumn hour can only be read back as its first pass.
            Assert.True(back == t || (back == t.AddHours(-1) && Eastern.IsAmbiguousTime(FacilityTime.ToLocal(t, Eastern))), t.ToString("o"));
        }
    }

    [Fact]
    public void ToUtc_RepeatedHourUsesTheEarlierMoment_AndSkippedHourMovesForward()
    {
        // 1:30 happens twice on 1 November 2026. The earlier one never gives a specimen or unit an extra hour.
        Assert.Equal(Utc(11, 1, 5, 30), FacilityTime.ToUtc(new DateTime(2026, 11, 1, 1, 30, 0), Eastern));
        // 2:30 does not exist on 8 March 2026.
        Assert.Equal(Utc(3, 8, 7, 30), FacilityTime.ToUtc(new DateTime(2026, 3, 8, 2, 30, 0), Eastern));
    }

    [Fact]
    public void Day_FollowsTheFacilityCalendar_NotTheUtcOne()
    {
        Assert.Equal(new DateOnly(2026, 1, 4), FacilityTime.Day(Utc(1, 5, 2), Eastern));
        Assert.Equal(Utc(1, 5, 5), FacilityTime.StartOfDayUtc(new DateOnly(2026, 1, 5), Eastern));
    }

    [Fact]
    public void Label_NamesTheZone_SoATimeIsNeverAmbiguous()
    {
        Assert.Equal("EST", FacilityTime.Label(Utc(1, 5, 12), Eastern));
        Assert.Equal("EDT", FacilityTime.Label(Utc(7, 5, 12), Eastern));
        Assert.Equal("UTC", FacilityTime.Label(Utc(7, 5, 12), TimeZoneInfo.Utc));
        Assert.Equal("UTC+05:30", FacilityTime.Label(Utc(7, 5, 12), TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata")));
    }

    [Fact]
    public void UnknownZone_IsRefused_AndChangesNothing()
    {
        Assert.False(FacilityTime.Use("Mars/Olympus"));
        Assert.Equal("UTC", FacilityTime.Zone.Id);
        var setting = new SystemSetting { Key = FacilityPolicyKeys.TimeZone, Value = "UTC" };
        Assert.True(FacilityPolicyValidator.Validate(setting, "Mars/Olympus", "Moving to the new site", false).IsHardStopped);
        Assert.False(FacilityPolicyValidator.Validate(setting, "America/Chicago", "Moving to the new site", false).IsHardStopped);
        Assert.All(FacilityTime.CommonZoneIds, id => Assert.True(FacilityTime.IsKnown(id), id));
    }
}
