namespace BloodBankLIS.Web.Services;

/// <summary>Facility settings in everyday words. The stored values and descriptions do not change.</summary>
public static class PolicyText
{
    public static string Value(string value, string kind) =>
        kind == "Boolean" ? (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) ? "Yes" : "No")
        : string.IsNullOrWhiteSpace(value) ? "Empty" : value;

    /// <summary>The first sentence, the rest, and the note that an expert must confirm the setting, when it has one.</summary>
    public static (string First, string? More, string? Check) Split(string description)
    {
        var text = description.Trim();
        string? check = null;
        foreach (var mark in new[] { "REQUIRES REGULATORY / SME VERIFICATION", "REQUIRES SME VERIFICATION" })
        {
            var at = text.IndexOf(mark, StringComparison.Ordinal);
            if (at < 0) continue;
            check = mark;
            text = (text[..at].TrimEnd(' ', ';', '(') + text[(at + mark.Length)..].TrimStart('.', ')', ' ').Insert(0, " ")).Trim();
            break;
        }

        text = text.Replace("When true, ", "If yes, ").Replace("When false, ", "If no, ");
        var end = text.IndexOf(". ", StringComparison.Ordinal);
        return end < 0 ? (text, null, check) : (text[..(end + 1)], text[(end + 2)..], check);
    }
}
