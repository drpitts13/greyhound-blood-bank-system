using System.Text.RegularExpressions;

namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// Reads an ISBT 128 product description's own storage statement to tell a product that is stored thawed or liquid
/// (for example "THAWED PLASMA|CPD/XX/1-6C") from one stored frozen. Only such a product is offered for auto thaw.
/// A description that states no storage is treated as possibly frozen, so nothing the catalog leaves open is hidden.
/// </summary>
public static partial class IsbtFrozenStorageRule
{
    /// <summary>True unless the description says the product is thawed or liquid, or states an above-zero storage range.</summary>
    public static bool MayBeFrozen(string? description)
    {
        if (string.IsNullOrWhiteSpace(description)) return true;
        if (NotFrozenWord().IsMatch(description)) return false;
        return !AboveZeroRange().IsMatch(description);
    }

    [GeneratedRegex(@"\b(THAWED|LIQUID)\b", RegexOptions.IgnoreCase)]
    private static partial Regex NotFrozenWord();

    // A storage range such as 1-6C or 20-24C (no minus sign before the first number).
    [GeneratedRegex(@"(?<![-\d<=])\d{1,2}-\d{1,2}C\b", RegexOptions.IgnoreCase)]
    private static partial Regex AboveZeroRange();
}
