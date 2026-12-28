namespace BloodBankLIS.Domain.Rules;

/// <summary>Checks a new product attribute before it joins the catalog (end-user testing loop 3 tick 185).</summary>
public static class ProductAttributeRule
{
    public const string CodeRequired = "PROD-ATTR-CODE";
    public const string NameRequired = "PROD-ATTR-NAME";
    public const string Duplicate = "PROD-ATTR-DUP";
    public const int MaxCodeLength = 50;
    public const int MaxNameLength = 150;

    /// <summary>Null when the attribute may be added; otherwise the HardStop that says what to fix.</summary>
    public static RuleResult? Validate(string? code, string? name, IEnumerable<string> existingCodes)
    {
        var c = (code ?? string.Empty).Trim();
        if (c.Length == 0 || c.Length > MaxCodeLength || c.Any(char.IsWhiteSpace))
        {
            return RuleResult.HardStop(CodeRequired, $"Enter a code of up to {MaxCodeLength} characters with no spaces, such as HBSNEG.");
        }

        var n = (name ?? string.Empty).Trim();
        if (n.Length == 0 || n.Length > MaxNameLength)
        {
            return RuleResult.HardStop(NameRequired, $"Enter a name of up to {MaxNameLength} characters, such as HbS Negative.");
        }

        return existingCodes.Any(e => string.Equals(e?.Trim(), c, StringComparison.OrdinalIgnoreCase))
            ? RuleResult.HardStop(Duplicate, $"{c.ToUpperInvariant()} is already in the attribute list.")
            : null;
    }
}
