namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// Cleans text typed or scanned into a search box. Only finds records: it never
/// identifies a unit or patient for issue, where the verified scan rules apply.
/// </summary>
public static class ScanTextRule
{
    /// <summary>Length of a donation identification number without its flag characters.</summary>
    public const int DinLength = 13;

    public static string Clean(string? text) =>
        string.Concat((text ?? string.Empty).Where(c => !char.IsControl(c))).Trim();

    /// <summary>
    /// The donation number inside an ISBT 128 DIN scan (<c>=</c>, 13 characters, 2 flag characters),
    /// or null when the text is not one.
    /// </summary>
    public static string? DonationNumber(string? text)
    {
        var cleaned = Clean(text).Replace(" ", string.Empty, StringComparison.Ordinal);
        if (cleaned.Length < DinLength + 1 || cleaned[0] != '=' || !char.IsLetterOrDigit(cleaned[1]))
        {
            return null;
        }

        var din = cleaned.Substring(1, DinLength);
        return din.All(char.IsLetterOrDigit) ? din.ToUpperInvariant() : null;
    }

    /// <summary>Search words. "Smith, Ann" and "smith ann" give the same words.</summary>
    public static IReadOnlyList<string> Words(string? text) =>
        Clean(text).ToLowerInvariant()
            .Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Take(5)
            .ToList();
}
