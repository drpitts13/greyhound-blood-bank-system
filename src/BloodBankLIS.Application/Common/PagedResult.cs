namespace BloodBankLIS.Application.Common;

/// <summary>One page of a list, with the number of rows the whole filter matches.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Skip, int Take)
{
    public const int MaxTake = 200;

    public static (int Skip, int Take) Clamp(int? skip, int? take, int defaultTake = 50) =>
        (Math.Max(0, skip ?? 0), Math.Clamp(take ?? defaultTake, 1, MaxTake));
}
