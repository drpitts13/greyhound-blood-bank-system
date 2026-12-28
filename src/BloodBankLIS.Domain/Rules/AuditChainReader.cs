using BloodBankLIS.Domain.Audit;

namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// Checks the audit hash chain while rows are read one at a time. Only the two hashes of each
/// row are kept, so a long trail does not have to fit in memory. Rows may arrive in any order.
/// </summary>
public sealed class AuditChainReader
{
    private readonly record struct Link(string Hash, bool PayloadMatches);

    private readonly Dictionary<string, List<Link>> _byPrevious = new(StringComparer.Ordinal);
    private readonly HashSet<string> _hashes = new(StringComparer.Ordinal);

    public int Hashed { get; private set; }

    /// <summary>Rows written before hashing began. They are counted, not checked.</summary>
    public int Unhashed { get; private set; }

    public void Add(AuditEvent row)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (string.IsNullOrWhiteSpace(row.RecordHash))
        {
            Unhashed++;
            return;
        }

        Hashed++;
        _hashes.Add(row.RecordHash);
        var previous = row.PreviousHash ?? string.Empty;
        if (!_byPrevious.TryGetValue(previous, out var links))
        {
            _byPrevious[previous] = links = new(1);
        }

        links.Add(new(row.RecordHash, string.Equals(row.RecordHash, AuditHashChainRule.ComputeRecordHash(row), StringComparison.Ordinal)));
    }

    public bool Contains(string? hash) => hash is not null && _hashes.Contains(hash);

    /// <summary>The newest row: the one nothing follows.</summary>
    public string? Tip() => _hashes.FirstOrDefault(h => !_byPrevious.ContainsKey(h));

    public RuleResult Result()
    {
        if (Hashed == 0)
        {
            return RuleResult.Pass(AuditHashChainRule.OkCode, "No hashed audit rows to verify.");
        }

        if (!_byPrevious.TryGetValue(AuditHashChainRule.GenesisPreviousHash, out var roots) || roots.Count != 1)
        {
            return RuleResult.HardStop(AuditHashChainRule.LinkCode, "Audit hash chain must have exactly one GENESIS root.");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        Link? current = roots[0];
        while (current is { } link)
        {
            if (!seen.Add(link.Hash))
            {
                return RuleResult.HardStop(AuditHashChainRule.LinkCode, "Audit hash chain contains a cycle.");
            }

            if (!link.PayloadMatches)
            {
                return RuleResult.HardStop(AuditHashChainRule.PayloadCode, "Audit record hash does not match the stored payload.");
            }

            var next = _byPrevious.GetValueOrDefault(link.Hash);
            if (next is { Count: > 1 })
            {
                return RuleResult.HardStop(AuditHashChainRule.LinkCode, "Audit hash chain has a fork.");
            }

            current = next?[0];
        }

        return seen.Count == Hashed
            ? RuleResult.Pass(AuditHashChainRule.OkCode, "Hashed audit rows form a contiguous chain.")
            : RuleResult.HardStop(AuditHashChainRule.LinkCode, "Audit hash chain has hashed rows that are not reachable from GENESIS.");
    }
}
