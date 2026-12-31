using BloodBankLIS.Application.Workspace;
using BloodBankLIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Infrastructure.Persistence;

public sealed class EntryDraftStore(BloodBankDbContext db) : IEntryDraftStore
{
    public async Task<IReadOnlyList<EntryDraftDto>> ListAsync(string userName, DateTime typedAfter, CancellationToken ct = default) =>
        await db.EntryDrafts.AsNoTracking().Where(d => d.UserName == userName && d.TypedUtc > typedAfter).OrderByDescending(d => d.TypedUtc)
            .Select(d => new EntryDraftDto(d.Address, d.Title, d.Fields, d.TypedUtc)).ToListAsync(ct);

    public async Task SaveAsync(string userName, EntryDraftDto draft, CancellationToken ct = default)
    {
        var changed = await db.EntryDrafts.Where(d => d.UserName == userName && d.Address == draft.Address)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Title, draft.Title).SetProperty(d => d.Fields, draft.Fields).SetProperty(d => d.TypedUtc, draft.TypedUtc), ct);
        if (changed > 0) return;
        var row = new EntryDraft { UserName = userName, Address = draft.Address, Title = draft.Title, Fields = draft.Fields, TypedUtc = draft.TypedUtc };
        db.EntryDrafts.Add(row);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Two tabs on the same page kept their first entries at the same moment. The other one stands; the next keystroke updates it.
            db.Entry(row).State = EntityState.Detached;
        }
    }

    public Task DeleteAsync(string userName, string address, CancellationToken ct = default) =>
        db.EntryDrafts.Where(d => d.UserName == userName && d.Address == address).ExecuteDeleteAsync(ct);

    public Task<int> DeleteOlderAsync(DateTime typedBefore, CancellationToken ct = default) =>
        db.EntryDrafts.Where(d => d.TypedUtc <= typedBefore).ExecuteDeleteAsync(ct);
}
