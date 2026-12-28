namespace BloodBankLIS.Domain.Rules;

/// <summary>What must hold before and after a database is updated to a newer version of the software.</summary>
public static class DatabaseUpdateRule
{
    /// <summary>Updates the database has that this package does not know. It was made by newer software.</summary>
    public static IReadOnlyList<string> Unknown(IEnumerable<string> applied, IEnumerable<string> known) => applied.Except(known, StringComparer.Ordinal).ToList();

    /// <summary>An update adds and reshapes. It never loses a row, so fewer rows than before means something is wrong.</summary>
    public static IReadOnlyList<string> Losses(IReadOnlyDictionary<string, long> before, IReadOnlyDictionary<string, long> after) =>
        before.Where(t => t.Value > 0 && after.GetValueOrDefault(t.Key) < t.Value)
            .Select(t => after.ContainsKey(t.Key) ? $"{t.Key} had {t.Value} rows and now has {after[t.Key]}." : $"{t.Key} had {t.Value} rows and is gone.")
            .Order(StringComparer.Ordinal).ToList();
}
