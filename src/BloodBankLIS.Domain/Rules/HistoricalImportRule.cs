using System.Globalization;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Domain.Rules;

/// <summary>Reads the text of a historical record. Anything it cannot read exactly is reported, never guessed.</summary>
public static class HistoricalImportRule
{
    public static readonly string[] Columns =
        ["MRN", "LastName", "FirstName", "DateOfBirth", "Sex", "ABORh", "Antibodies", "Requirements", "Comment"];

    public static bool TryDate(string? text, out DateOnly date) =>
        DateOnly.TryParseExact((text ?? string.Empty).Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>Blank means not given (Unknown).</summary>
    public static bool TrySex(string? text, out Sex sex)
    {
        sex = Sex.Unknown;
        switch ((text ?? string.Empty).Trim().ToUpperInvariant())
        {
            case "" or "U" or "UNKNOWN": return true;
            case "F" or "FEMALE": sex = Sex.Female; return true;
            case "M" or "MALE": sex = Sex.Male; return true;
            default: return false;
        }
    }

    /// <summary>Reads "A Pos", "O-", "AB NEG", and the like. Both the group and Rh are needed.</summary>
    public static bool TryAboRh(string? text, out AboRh type)
    {
        type = new AboRh(AboGroup.Unknown, RhType.Unknown);
        var clean = string.Concat((text ?? string.Empty).Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
        var rh = RhType.Unknown;
        foreach (var (suffix, value) in new[]
                 {
                     ("POSITIVE", RhType.Positive), ("NEGATIVE", RhType.Negative), ("POS", RhType.Positive),
                     ("NEG", RhType.Negative), ("+", RhType.Positive), ("-", RhType.Negative)
                 })
        {
            if (clean.EndsWith(suffix, StringComparison.Ordinal))
            {
                rh = value;
                clean = clean[..^suffix.Length];
                break;
            }
        }

        var abo = clean switch { "O" => AboGroup.O, "A" => AboGroup.A, "B" => AboGroup.B, "AB" => AboGroup.AB, _ => AboGroup.Unknown };
        type = new AboRh(abo, rh);
        return type.IsKnown;
    }

    public static IReadOnlyList<string> SplitList(string? text) =>
        (text ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
}
