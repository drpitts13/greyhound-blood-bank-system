using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Infrastructure.Common;

/// <summary>
/// The facility's zone from the one shared clock (<see cref="FacilityTime"/>, set by the <c>Facility.TimeZone</c>
/// policy), read each time so a policy change applies at once. A fixed zone can be given for a document or a test.
/// </summary>
public sealed class FacilityTimeZone : IFacilityTimeZone
{
    private readonly TimeZoneInfo? _fixed;

    public FacilityTimeZone(TimeZoneInfo? zone = null) => _fixed = zone;

    public static FacilityTimeZone FromId(string id) => new(TimeZoneInfo.FindSystemTimeZoneById(id));

    public TimeZoneInfo Zone => _fixed ?? FacilityTime.Zone;

    public string Label => Zone.DisplayName;
}
