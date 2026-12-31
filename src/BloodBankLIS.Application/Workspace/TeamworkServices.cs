using BloodBankLIS.Application.Issuing;
using System.Security.Cryptography;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Workspace;

public sealed record AddNoteRequest(RecordKind Kind, long RecordId, string Text, DateOnly? LastDay);

public sealed record RecordNoteDto(long Id, string Text, DateOnly? LastDay, DateTime WrittenUtc, string WrittenBy);

public sealed class RecordNoteService(IRepository<RecordNote> notes, RecordLinks links, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    public async Task<OperationResult<IReadOnlyList<RecordNoteDto>>> ListAsync(RecordKind kind, long recordId, CancellationToken ct = default)
    {
        if (!await links.MayReadAsync(kind, ct)) return OperationResult<IReadOnlyList<RecordNoteDto>>.Fail("You cannot read notes on this record.");
        var today = FacilityTime.Day(clock.UtcNow);
        return OperationResult<IReadOnlyList<RecordNoteDto>>.Ok((await notes.ListAsync(n => n.Kind == kind && n.RecordId == recordId && n.EndedUtc == null, ct))
            .Where(n => RecordNoteRule.Shows(n, today)).OrderByDescending(n => n.WrittenUtc).Select(n => new RecordNoteDto(n.Id, n.Text, n.LastDay, n.WrittenUtc, n.WrittenBy)).ToList());
    }

    /// <summary>Notes for up to 300 records of one kind, read together so a list does not ask once per row.</summary>
    public async Task<OperationResult<IReadOnlyDictionary<long, IReadOnlyList<RecordNoteDto>>>> ListManyAsync(RecordKind kind, IReadOnlyList<long> recordIds, CancellationToken ct = default)
    {
        if (!await links.MayReadAsync(kind, ct)) return OperationResult<IReadOnlyDictionary<long, IReadOnlyList<RecordNoteDto>>>.Fail("You cannot read notes on these records.");
        var ids = recordIds.Distinct().Take(300).ToList();
        var today = FacilityTime.Day(clock.UtcNow);
        return OperationResult<IReadOnlyDictionary<long, IReadOnlyList<RecordNoteDto>>>.Ok((await notes.ListAsync(n => n.Kind == kind && ids.Contains(n.RecordId) && n.EndedUtc == null, ct))
            .Where(n => RecordNoteRule.Shows(n, today)).GroupBy(n => n.RecordId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<RecordNoteDto>)g.OrderByDescending(n => n.WrittenUtc).Select(n => new RecordNoteDto(n.Id, n.Text, n.LastDay, n.WrittenUtc, n.WrittenBy)).ToList()));
    }

    public async Task<OperationResult<RecordNote>> AddAsync(AddNoteRequest request, CancellationToken ct = default)
    {
        if (!await links.MayWriteAsync(request.Kind, ct)) return OperationResult<RecordNote>.Fail("You cannot add notes to this record.");
        if (Optional.Text(request.Text) is not { } text || text.Length > RecordNoteRule.MaxLength) return OperationResult<RecordNote>.Fail($"Enter a note of up to {RecordNoteRule.MaxLength} characters.");
        if (request.LastDay < FacilityTime.Day(clock.UtcNow)) return OperationResult<RecordNote>.Fail("The last day is already past.");
        if (!await links.ExistsAsync(request.Kind, request.RecordId, ct)) return OperationResult<RecordNote>.Fail("Record not found.");
        var row = new RecordNote { Kind = request.Kind, RecordId = request.RecordId, Text = text, LastDay = request.LastDay, WrittenUtc = clock.UtcNow, WrittenBy = currentUser.UserName };
        await notes.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<RecordNote>.Ok(row);
    }

    public async Task<OperationResult<RecordNote>> EndAsync(long id, CancellationToken ct = default)
    {
        var row = await notes.GetByIdAsync(id, ct);
        if (row is null || row.EndedUtc is not null) return OperationResult<RecordNote>.Fail("Note not found.");
        if (!await links.MayWriteAsync(row.Kind, ct)) return OperationResult<RecordNote>.Fail("You cannot change notes on this record.");
        (row.EndedUtc, row.EndedBy) = (clock.UtcNow, currentUser.UserName);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<RecordNote>.Ok(row);
    }
}

public sealed record PostAnnouncementRequest(string Title, string Text, bool MustAcknowledge, DateOnly? LastDay);

/// <param name="ReadByMe">When the signed-in user marked it read.</param>
/// <param name="NotRead">Active people who have not marked it read. Null for readers who may not post.</param>
public sealed record AnnouncementDto(long Id, string Title, string Text, bool MustAcknowledge, DateOnly? LastDay, DateTime PostedUtc, string PostedBy, bool IsShowing, DateTime? ReadByMe, int ReadCount, IReadOnlyList<string>? NotRead);

public sealed class AnnouncementService(IRepository<Announcement> rows, IRepository<AnnouncementReceipt> receipts, IRepository<User> users, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<AnnouncementDto>> ListAsync(bool showingOnly, bool withReaders, CancellationToken ct = default)
    {
        var today = FacilityTime.Day(clock.UtcNow);
        var list = (await rows.ListAsync(ct)).Where(a => !showingOnly || AnnouncementRule.Shows(a, today)).ToList();
        var ids = list.Select(a => a.Id).ToList();
        var read = (await receipts.ListAsync(r => ids.Contains(r.AnnouncementId), ct)).ToLookup(r => r.AnnouncementId);
        var people = withReaders ? (await users.ListAsync(u => u.IsActive && !u.IsServiceAccount, ct)).OrderBy(u => u.DisplayName).ToList() : [];
        return list.OrderByDescending(a => a.PostedUtc).Select(a => new AnnouncementDto(a.Id, a.Title, a.Text, a.MustAcknowledge, a.LastDay, a.PostedUtc, a.PostedBy, AnnouncementRule.Shows(a, today),
            read[a.Id].FirstOrDefault(r => Same(r.UserName, currentUser.UserName))?.ReadUtc, read[a.Id].Count(),
            withReaders && a.MustAcknowledge ? people.Where(u => !read[a.Id].Any(r => Same(r.UserName, u.UserName))).Select(u => u.DisplayName).ToList() : null)).ToList();
    }

    public async Task<OperationResult<Announcement>> PostAsync(PostAnnouncementRequest request, CancellationToken ct = default)
    {
        if (Optional.Text(request.Title) is not { } title || Optional.Text(request.Text) is not { } text || title.Length > 200 || text.Length > 4000) return OperationResult<Announcement>.Fail("Enter a title and a message.");
        if (request.LastDay < FacilityTime.Day(clock.UtcNow)) return OperationResult<Announcement>.Fail("The last day is already past.");
        var row = new Announcement { Title = title, Text = text, MustAcknowledge = request.MustAcknowledge, LastDay = request.LastDay, PostedUtc = clock.UtcNow, PostedBy = currentUser.UserName };
        await rows.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Announcement>.Ok(row);
    }

    public async Task<OperationResult<Announcement>> WithdrawAsync(long id, CancellationToken ct = default)
    {
        var row = await rows.GetByIdAsync(id, ct);
        if (row is null || row.WithdrawnUtc is not null) return OperationResult<Announcement>.Fail("Announcement not found.");
        (row.WithdrawnUtc, row.WithdrawnBy) = (clock.UtcNow, currentUser.UserName);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Announcement>.Ok(row);
    }

    public async Task<OperationResult<Announcement>> MarkReadAsync(long id, CancellationToken ct = default)
    {
        var row = await rows.GetByIdAsync(id, ct);
        if (row is null) return OperationResult<Announcement>.Fail("Announcement not found.");
        var me = currentUser.UserName;
        if (!await receipts.AnyAsync(r => r.AnnouncementId == id && r.UserName == me, ct))
        {
            await receipts.AddAsync(new AnnouncementReceipt { AnnouncementId = id, UserName = me, ReadUtc = clock.UtcNow }, ct);
            await unitOfWork.SaveChangesAsync(ct);
        }

        return OperationResult<Announcement>.Ok(row);
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}

public sealed record SaveStaffTaskRequest(string Title, string? Detail, string AssignedTo, DateOnly DueOn, string? Link);

public sealed record EndStaffTaskRequest(bool Cancel, string? Outcome);

public sealed record StaffTaskDto(long Id, string Title, string? Detail, string AssignedTo, string AssignedToName, string AssignedBy, DateOnly DueOn, bool IsLate, string? Link, DateTime? DoneUtc, string? DoneBy, bool Cancelled, string? Outcome);

public sealed record StaffPersonDto(string UserName, string DisplayName);

public sealed class StaffTaskService(IRepository<StaffTask> tasks, IRepository<User> users, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<StaffPersonDto>> PeopleAsync(CancellationToken ct = default) =>
        (await users.ListAsync(u => u.IsActive && !u.IsServiceAccount, ct)).OrderBy(u => u.DisplayName).Select(u => new StaffPersonDto(u.UserName, u.DisplayName)).ToList();

    /// <param name="mine">Tasks given to, or by, the signed-in user. Otherwise everyone's.</param>
    public async Task<IReadOnlyList<StaffTaskDto>> ListAsync(bool mine, bool closed, CancellationToken ct = default)
    {
        var me = currentUser.UserName;
        var since = clock.UtcNow.AddDays(-30);
        var today = FacilityTime.Day(clock.UtcNow);
        var names = (await users.ListAsync(ct)).ToDictionary(u => u.UserName, u => u.DisplayName, StringComparer.OrdinalIgnoreCase);
        return (await tasks.ListAsync(t => (closed ? t.DoneUtc != null && t.DoneUtc >= since : t.DoneUtc == null) && (!mine || t.AssignedTo == me || t.AssignedBy == me), ct))
            .OrderBy(t => closed ? DateOnly.MinValue : t.DueOn).ThenByDescending(t => t.DoneUtc).ThenBy(t => t.Id)
            .Select(t => new StaffTaskDto(t.Id, t.Title, t.Detail, t.AssignedTo, names.GetValueOrDefault(t.AssignedTo, t.AssignedTo), t.AssignedBy, t.DueOn, t.DoneUtc is null && t.DueOn < today, t.Link, t.DoneUtc, t.DoneBy, t.Cancelled, t.Outcome)).ToList();
    }

    public async Task<OperationResult<StaffTask>> SaveAsync(long? id, SaveStaffTaskRequest request, CancellationToken ct = default)
    {
        if (Optional.Text(request.Title) is not { } title || title.Length > 200) return OperationResult<StaffTask>.Fail("Say what needs to be done.");
        if (!StaffTaskRule.IsOwnPage(request.Link)) return OperationResult<StaffTask>.Fail("The link must be a page in this system.");
        var to = await users.FirstOrDefaultAsync(u => u.UserName == request.AssignedTo && u.IsActive && !u.IsServiceAccount, ct);
        if (to is null) return OperationResult<StaffTask>.Fail("Choose an active person.");
        var row = id is null ? new StaffTask { AssignedBy = currentUser.UserName } : await tasks.GetByIdAsync(id.Value, ct);
        if (row is null || row.DoneUtc is not null) return OperationResult<StaffTask>.Fail("Open task not found.");
        (row.Title, row.Detail, row.AssignedTo, row.DueOn, row.Link) = (title, Optional.Text(request.Detail), to.UserName, request.DueOn, Optional.Text(request.Link));
        if (id is null) await tasks.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<StaffTask>.Ok(row);
    }

    public async Task<OperationResult<StaffTask>> EndAsync(long id, EndStaffTaskRequest request, CancellationToken ct = default)
    {
        var row = await tasks.GetByIdAsync(id, ct);
        if (row is null || row.DoneUtc is not null) return OperationResult<StaffTask>.Fail("Open task not found.");
        if (request.Cancel && Optional.Text(request.Outcome) is null) return OperationResult<StaffTask>.Fail("Say why it is cancelled.");
        (row.DoneUtc, row.DoneBy, row.Cancelled, row.Outcome) = (clock.UtcNow, currentUser.UserName, request.Cancel, Optional.Text(request.Outcome));
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<StaffTask>.Ok(row);
    }

    /// <summary>Undo for the person who just ended a task by mistake. Both changes stay in the audit trail.</summary>
    public async Task<OperationResult<StaffTask>> ReopenAsync(long id, CancellationToken ct = default)
    {
        var row = await tasks.GetByIdAsync(id, ct);
        if (row?.DoneUtc is not { } done || row.DoneBy != currentUser.UserName || clock.UtcNow - done > TimeSpan.FromMinutes(10))
            return OperationResult<StaffTask>.Fail("Only the person who ended a task can reopen it, within 10 minutes.");
        (row.DoneUtc, row.DoneBy, row.Cancelled, row.Outcome) = (null, null, false, null);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<StaffTask>.Ok(row);
    }
}

public sealed record RecordFileDto(long Id, string FileName, int SizeBytes, string? Description, DateTime AddedUtc, string AddedBy);

public sealed class RecordFileService(
    IRepository<RecordFile> files, IRepository<RecordFileContent> contents, RecordLinks links, IAuditWriter audit, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    public async Task<OperationResult<IReadOnlyList<RecordFileDto>>> ListAsync(RecordKind kind, long recordId, CancellationToken ct = default) =>
        !await links.MayReadAsync(kind, ct)
            ? OperationResult<IReadOnlyList<RecordFileDto>>.Fail("You cannot read files on this record.")
            : OperationResult<IReadOnlyList<RecordFileDto>>.Ok((await files.ListAsync(f => f.Kind == kind && f.RecordId == recordId && f.RemovedUtc == null, ct))
                .OrderByDescending(f => f.AddedUtc).Select(f => new RecordFileDto(f.Id, f.FileName, f.SizeBytes, f.Description, f.AddedUtc, f.AddedBy)).ToList());

    public async Task<OperationResult<RecordFile>> AddAsync(RecordKind kind, long recordId, string? fileName, string? description, byte[] content, CancellationToken ct = default)
    {
        if (!await links.MayWriteAsync(kind, ct)) return OperationResult<RecordFile>.Fail("You cannot add files to this record.");
        if (RecordFileRule.Problem(fileName, content) is { } problem) return OperationResult<RecordFile>.Fail(problem);
        if (!await links.ExistsAsync(kind, recordId, ct)) return OperationResult<RecordFile>.Fail("Record not found.");
        var hash = Convert.ToHexString(SHA256.HashData(content));
        if (await files.AnyAsync(f => f.Kind == kind && f.RecordId == recordId && f.Sha256 == hash && f.RemovedUtc == null, ct)) return OperationResult<RecordFile>.Fail("This file is already on the record.");
        var note = Optional.Text(description);
        var row = new RecordFile
        {
            Kind = kind, RecordId = recordId, FileName = fileName!.Trim(), ContentType = RecordFileRule.ContentType(fileName.Trim()), SizeBytes = content.Length, Sha256 = hash,
            Description = note?[..Math.Min(note.Length, 300)], AddedUtc = clock.UtcNow, AddedBy = currentUser.UserName
        };
        // Added together, so a file is never listed without its bytes.
        await contents.AddAsync(new RecordFileContent { File = row, Content = content }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<RecordFile>.Ok(row);
    }

    /// <summary>Opens a file and records who opened it. A file whose bytes no longer match what was added is refused.</summary>
    public async Task<OperationResult<(RecordFile File, byte[] Content)>> OpenAsync(long id, CancellationToken ct = default)
    {
        var row = await files.GetByIdAsync(id, ct);
        if (row is null || row.RemovedUtc is not null || !await links.MayReadAsync(row.Kind, ct)) return OperationResult<(RecordFile, byte[])>.Fail("File not found.");
        var bytes = (await contents.FirstOrDefaultAsync(c => c.RecordFileId == id, ct))?.Content;
        if (bytes is null || Convert.ToHexString(SHA256.HashData(bytes)) != row.Sha256) return OperationResult<(RecordFile, byte[])>.Fail("The stored file does not match what was added. Tell your administrator.");
        audit.Record(AuditEventType.Export, nameof(RecordFile), id, newValue: new { row.FileName, Kind = row.Kind.ToString(), row.RecordId });
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<(RecordFile, byte[])>.Ok((row, bytes));
    }

    public async Task<OperationResult<RecordFile>> RemoveAsync(long id, string? reason, CancellationToken ct = default)
    {
        var row = await files.GetByIdAsync(id, ct);
        if (row is null || row.RemovedUtc is not null) return OperationResult<RecordFile>.Fail("File not found.");
        if (!await links.MayWriteAsync(row.Kind, ct)) return OperationResult<RecordFile>.Fail("You cannot remove files from this record.");
        if (Optional.Text(reason) is not { } why) return OperationResult<RecordFile>.Fail("Enter a reason.");
        (row.RemovedUtc, row.RemovedBy, row.RemoveReason) = (clock.UtcNow, currentUser.UserName, why);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<RecordFile>.Ok(row);
    }
}

public sealed record CreateAccessKeyRequest(string Name, string Scope, DateOnly? LastDay);

public sealed record AccessKeyDto(long Id, string Name, string Scope, string Prefix, DateOnly? LastDay, DateTime? LastUsedUtc, bool IsUsable, DateTime CreatedUtc, string CreatedBy, string? RevokeReason, bool IsReplaced = false);

/// <param name="KeepDays">Days the old key keeps working, so the other system can be changed over.</param>
public sealed record ReplaceAccessKeyRequest(DateOnly? LastDay, int KeepDays);

/// <param name="Key">Shown once. Only its hash is kept.</param>
public sealed record NewAccessKeyDto(long Id, string Name, string Scope, string Key);

public sealed class AccessKeyService(IRepository<AccessKey> keys, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    private DateOnly Today => FacilityTime.Day(clock.UtcNow);

    public async Task<IReadOnlyList<AccessKeyDto>> ListAsync(CancellationToken ct = default) =>
        (await keys.ListAsync(ct)).OrderByDescending(k => AccessKeyRule.IsUsable(k, Today)).ThenBy(k => k.Name)
            .Select(k => new AccessKeyDto(k.Id, k.Name, k.Scope, k.Prefix, k.LastDay, k.LastUsedUtc, AccessKeyRule.IsUsable(k, Today), k.CreatedUtc, k.CreatedBy, k.RevokeReason, k.ReplacedById is not null)).ToList();

    public async Task<OperationResult<NewAccessKeyDto>> CreateAsync(CreateAccessKeyRequest request, CancellationToken ct = default)
    {
        if (Optional.Text(request.Name) is not { } name || name.Length > 100) return OperationResult<NewAccessKeyDto>.Fail("Name the screen or system that will use the key.");
        if (!AccessKeyRule.Scopes.ContainsKey(request.Scope ?? string.Empty)) return OperationResult<NewAccessKeyDto>.Fail("Choose what the key is for.");
        if (DayProblem(request.Scope!, request.LastDay) is { } problem) return OperationResult<NewAccessKeyDto>.Fail(problem);
        var (row, key) = await AddAsync(name, request.Scope!, request.LastDay, ct);
        return OperationResult<NewAccessKeyDto>.Ok(new NewAccessKeyDto(row.Id, row.Name, row.Scope, key));
    }

    /// <summary>Makes a new key for the same use. The old one keeps working for the days chosen.</summary>
    public async Task<OperationResult<NewAccessKeyDto>> ReplaceAsync(long id, ReplaceAccessKeyRequest request, CancellationToken ct = default)
    {
        var old = await keys.GetByIdAsync(id, ct);
        if (old is null || old.RevokedUtc is not null) return OperationResult<NewAccessKeyDto>.Fail("Key not found.");
        if (old.ReplacedById is not null) return OperationResult<NewAccessKeyDto>.Fail("This key was already replaced.");
        if (request.KeepDays is < 0 or > AccessKeyRule.LongestOverlapDays) return OperationResult<NewAccessKeyDto>.Fail($"The old key can keep working for 0 to {AccessKeyRule.LongestOverlapDays} days.");
        if (DayProblem(old.Scope, request.LastDay) is { } problem) return OperationResult<NewAccessKeyDto>.Fail(problem);
        var (row, key) = await AddAsync(old.Name, old.Scope, request.LastDay, ct);
        old.ReplacedById = row.Id;
        if (request.KeepDays == 0) (old.RevokedUtc, old.RevokedBy, old.RevokeReason) = (clock.UtcNow, currentUser.UserName, "Replaced");
        else if (old.LastDay is null || old.LastDay > Today.AddDays(request.KeepDays)) old.LastDay = Today.AddDays(request.KeepDays);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<NewAccessKeyDto>.Ok(new NewAccessKeyDto(row.Id, row.Name, row.Scope, key));
    }

    private string? DayProblem(string scope, DateOnly? lastDay) =>
        lastDay < Today ? "The last day is already past."
        : lastDay is null && AccessKeyRule.MustEnd(scope) ? "Choose a last day. A key for another system must end."
        : lastDay > Today.AddDays(AccessKeyRule.LongestDays) && AccessKeyRule.MustEnd(scope) ? "A key for another system can last one year at most."
        : null;

    private async Task<(AccessKey Row, string Key)> AddAsync(string name, string scope, DateOnly? lastDay, CancellationToken ct)
    {
        var key = "bbk_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var row = new AccessKey { Name = name, Scope = scope, Prefix = key[..10], KeyHash = SecretHasher.HashOpaqueToken(key), LastDay = lastDay };
        await keys.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return (row, key);
    }

    public async Task<OperationResult<AccessKey>> RevokeAsync(long id, string? reason, CancellationToken ct = default)
    {
        var row = await keys.GetByIdAsync(id, ct);
        if (row is null || row.RevokedUtc is not null) return OperationResult<AccessKey>.Fail("Key not found.");
        if (Optional.Text(reason) is not { } why) return OperationResult<AccessKey>.Fail("Enter a reason.");
        (row.RevokedUtc, row.RevokedBy, row.RevokeReason) = (clock.UtcNow, currentUser.UserName, why);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<AccessKey>.Ok(row);
    }

    /// <summary>True when the key is good for this use. Its last use is noted at most once an hour.</summary>
    public async Task<bool> AllowsAsync(string? key, string scope, CancellationToken ct = default) => await FindAsync(key, scope, ct) is not null;

    /// <summary>The name of a key that is good for this use, or null.</summary>
    public async Task<string?> FindAsync(string? key, string scope, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > 200) return null;
        var hash = SecretHasher.HashOpaqueToken(key.Trim());
        var row = await keys.FirstOrDefaultAsync(k => k.KeyHash == hash, ct);
        if (row is null || row.Scope != scope || !AccessKeyRule.IsUsable(row, Today)) return null;
        if (row.LastUsedUtc is null || row.LastUsedUtc < clock.UtcNow.AddHours(-1))
        {
            row.LastUsedUtc = clock.UtcNow;
            await unitOfWork.SaveChangesAsync(ct);
        }

        return row.Name;
    }
}

public sealed record WallTestDto(string Test, OrderPriority Priority, string SpecimenEnding, DateTime? DueUtc, bool IsLate);

public sealed record WallPickupDto(string Destination, int Quantity, OrderPriority Priority, bool IsReady, DateTime? NeededByUtc, bool IsLate);

public sealed record WallCoolerDto(string Code, string Destination, DateTime? DueUtc, bool IsLate);

public sealed record WallDto(DateTime AsOfUtc, string ZoneId, int WaitingTests, IReadOnlyList<WallTestDto> Tests, IReadOnlyList<WallPickupDto> Pickups, IReadOnlyList<WallCoolerDto> Coolers, IReadOnlyList<string> MassiveTransfusions, int OpenAlerts);

/// <summary>What the lab wall screen shows. It names no patient and gives only the last four characters of a specimen number.</summary>
public sealed class WallService(TestWorklistService worklist, PickupRequestService pickups, CoolerCheckService coolers, MtpActivationService massive, AlertService alerts, IClock clock)
{
    public async Task<WallDto> GetAsync(CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var waiting = await worklist.ListPendingGlobalAsync(ct);
        var urgent = waiting.Where(w => w.Priority != OrderPriority.Routine || w.DueUtc <= now)
            .OrderBy(w => w.DueUtc ?? DateTime.MaxValue).Take(14)
            .Select(w => new WallTestDto(w.TestName, w.Priority, w.AccessionNumber is { Length: > 0 } a ? a[^Math.Min(4, a.Length)..] : "—", w.DueUtc, w.DueUtc <= now)).ToList();
        return new WallDto(now, FacilityTime.Zone.Id, waiting.Count, urgent,
            (await pickups.ListAsync(closed: false, ct)).Select(p => new WallPickupDto(p.Destination, p.Quantity, p.Priority, p.Status == PickupStatus.Ready, p.NeededByUtc, p.IsLate)).ToList(),
            (await coolers.SummarizeOpenAsync(ct)).Select(c => new WallCoolerDto(c.CoolerId, c.Destinations.Count == 0 ? "—" : string.Join(", ", c.Destinations), c.ReceiptDueUtc, c.Overdue)).ToList(),
            (await massive.ListActiveAsync(ct)).Select(m => m.Location ?? "Location not given").ToList(), await alerts.CountOpenAsync(ct));
    }
}
