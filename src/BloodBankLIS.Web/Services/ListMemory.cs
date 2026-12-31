namespace BloodBankLIS.Web.Services;

/// <summary>What each list was showing when the person left it, so going back shows the same rows. Kept in server memory for this window only.</summary>
public sealed class ListMemory
{
    private const int Most = 40;
    private readonly Dictionary<string, IReadOnlyDictionary<string, string?>> _lists = new(StringComparer.Ordinal);
    private readonly Queue<string> _order = new();

    public void Keep(string address, IReadOnlyDictionary<string, string?> filter)
    {
        if (!_lists.ContainsKey(address))
        {
            _order.Enqueue(address);
            if (_order.Count > Most) _lists.Remove(_order.Dequeue());
        }

        _lists[address] = filter;
    }

    public IReadOnlyDictionary<string, string?>? Find(string address) => _lists.GetValueOrDefault(address);
}
