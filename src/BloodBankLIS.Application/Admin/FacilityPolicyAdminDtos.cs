using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Admin;

public sealed record FacilityPolicyDto(
    long Id,
    string Key,
    string Value,
    string Category,
    string DisplayName,
    string Description,
    string Citation,
    string Kind,
    string DefaultValue,
    int? MinInclusive,
    int? MaxInclusive,
    bool LegalHold,
    // Decided to be used, still at its "not set" default: the value is waiting to be entered (Cycle 677).
    bool AwaitsEntry = false)
{
    public static FacilityPolicyDto From(SystemSetting setting, FacilityPolicyDefinition definition) => new(
        setting.Id,
        setting.Key,
        setting.Value,
        definition.Category,
        definition.DisplayName,
        // The catalog text, not the copy stored when the setting was added, which goes stale when the wording changes.
        definition.Description,
        definition.Citation,
        definition.Kind.ToString(),
        definition.DefaultValue,
        definition.MinInclusive,
        definition.MaxInclusive,
        setting.LegalHold,
        FacilityPolicyCatalog.AwaitsEntry(definition, setting.Value));
}

public sealed record SaveFacilityPolicyRequest(string Value, string Reason);
