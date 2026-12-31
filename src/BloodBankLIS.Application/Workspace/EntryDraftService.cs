using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Workspace;

public sealed record EntryDraftDto(string Address, string Title, string Fields, DateTime TypedUtc);

public sealed record DropDraftRequest(string Address);

public sealed record SaveDraftRequest(string Address, string? Title, string Fields);

/// <summary>Storage for unsaved entries. Unlike records, a draft is really deleted.</summary>
public interface IEntryDraftStore
{
    Task<IReadOnlyList<EntryDraftDto>> ListAsync(string userName, DateTime typedAfter, CancellationToken ct = default);
    Task SaveAsync(string userName, EntryDraftDto draft, CancellationToken ct = default);
    Task DeleteAsync(string userName, string address, CancellationToken ct = default);
    Task<int> DeleteOlderAsync(DateTime typedBefore, CancellationToken ct = default);
}

/// <summary>Entries the signed-in person typed and has not saved. Nobody else can read them.</summary>
public sealed class EntryDraftService(IEntryDraftStore store, IClock clock, ICurrentUser currentUser)
{
    public Task<IReadOnlyList<EntryDraftDto>> ListAsync(CancellationToken ct = default) =>
        store.ListAsync(currentUser.UserName, clock.UtcNow - EntryDraftRule.Life, ct);

    public async Task<OperationResult<bool>> SaveAsync(SaveDraftRequest request, CancellationToken ct = default)
    {
        if (EntryDraftRule.Validate(request.Address, request.Title, request.Fields) is { } error) return OperationResult<bool>.Fail(error);
        await store.SaveAsync(currentUser.UserName, new(request.Address, request.Title?.Trim() ?? "", request.Fields, clock.UtcNow), ct);
        return OperationResult<bool>.Ok(true);
    }

    public Task DropAsync(string address, CancellationToken ct = default) => store.DeleteAsync(currentUser.UserName, address, ct);

    public Task<int> DeleteExpiredAsync(CancellationToken ct = default) => store.DeleteOlderAsync(clock.UtcNow - EntryDraftRule.Life, ct);
}
