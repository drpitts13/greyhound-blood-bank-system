using System.Text.Json;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

/// <summary>One field a change would alter. A null side means the field had no value.</summary>
public sealed record FieldDifference(string Field, string? Before, string? After);

/// <summary>
/// Second-person approval of clinical settings. The rules here do not know any setting: they read the
/// record before and after the change.
/// </summary>
public static class HeldChangeRule
{
    public const string ApproveAction = "config.approve";

    /// <summary>Fields that move on every save and say nothing about what a setting does.</summary>
    private static readonly HashSet<string> Bookkeeping = new(StringComparer.OrdinalIgnoreCase)
    {
        "id", "version", "changeReason", "effectiveUtc", "retiredUtc", "approvedBy", "approvedUtc", "createdUtc", "createdBy", "modifiedUtc", "modifiedBy", "updatedUtc", "updatedBy", "lastModifiedUtc", "lastModifiedBy", "legalHold"
    };

    /// <summary>
    /// A draft or an inactive record changes nothing on the bench, so it can be prepared freely. A record that
    /// does not say whether it is active is always in use.
    /// </summary>
    public static bool TakesEffect(JsonElement? before, JsonElement? after) => InUse(before) || InUse(after) || (before is null && after is null);

    private static bool InUse(JsonElement? record) =>
        record is { ValueKind: JsonValueKind.Object } r && (!r.TryGetProperty("isActive", out var active) || active.ValueKind == JsonValueKind.True);

    public static string? DecideProblem(HeldChange change, string userName) =>
        change.State != HeldChangeState.Waiting ? "This change is already decided."
        : string.Equals(change.RequestedBy, userName, StringComparison.OrdinalIgnoreCase) ? "You asked for this change. Someone else must approve it."
        : null;

    /// <summary>What differs, in the order the record lists its fields.</summary>
    public static IReadOnlyList<FieldDifference> Compare(string? beforeJson, string? afterJson)
    {
        using var before = Parse(beforeJson);
        using var after = Parse(afterJson);
        var old = Fields(before);
        var now = Fields(after);
        return now.Keys.Concat(old.Keys).Distinct(StringComparer.Ordinal)
            .Where(name => !Bookkeeping.Contains(name))
            .Select(name => new FieldDifference(name, old.GetValueOrDefault(name), now.GetValueOrDefault(name)))
            .Where(d => !string.Equals(d.Before, d.After, StringComparison.Ordinal))
            .ToList();
    }

    /// <summary>True when the record is no longer as it was when the change was asked for.</summary>
    public static bool HasMoved(string? askedJson, string? nowJson) => Compare(askedJson, nowJson).Count > 0;

    /// <summary>"displayName" becomes "Display name".</summary>
    public static string Label(string field)
    {
        if (field.Length == 0) return field;
        var text = new System.Text.StringBuilder().Append(char.ToUpperInvariant(field[0]));
        for (var i = 1; i < field.Length; i++)
        {
            if (char.IsUpper(field[i]) && !char.IsUpper(field[i - 1])) text.Append(' ').Append(char.ToLowerInvariant(field[i]));
            else text.Append(field[i]);
        }

        return text.ToString();
    }

    private static JsonDocument? Parse(string? json) => string.IsNullOrWhiteSpace(json) ? null : JsonDocument.Parse(json);

    private static Dictionary<string, string?> Fields(JsonDocument? doc) =>
        doc is { RootElement.ValueKind: JsonValueKind.Object }
            ? doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => Text(p.Value), StringComparer.Ordinal)
            : [];

    private static string? Text(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        JsonValueKind.True => "Yes",
        JsonValueKind.False => "No",
        JsonValueKind.String => value.GetString() is { Length: > 0 } s ? s : null,
        JsonValueKind.Array => value.GetArrayLength() == 0 ? null : string.Join("\n", value.EnumerateArray().Select(Text).Order(StringComparer.Ordinal)),
        JsonValueKind.Object => string.Join(", ", value.EnumerateObject().Where(p => !Bookkeeping.Contains(p.Name) && Text(p.Value) is not null).Select(p => $"{Label(p.Name)}: {Text(p.Value)}")),
        _ => value.GetRawText()
    };
}
