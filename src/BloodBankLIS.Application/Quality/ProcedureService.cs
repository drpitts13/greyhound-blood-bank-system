using System.Security.Cryptography;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Quality;

/// <param name="Readers">User names. Not used when everyone reads it.</param>
public sealed record SaveProcedureRequest(string Number, string Title, string? Category, int ReviewMonths, bool EveryoneReads, bool IsActive, IReadOnlyList<string>? Readers);

public sealed record ApproveProcedureRequest(DateOnly EffectiveOn, string? Password);

public sealed record SignProcedureRequest(string? Password);

public sealed record ProcedureVersionDto(
    long Id, string Label, ProcedureVersionState State, long FileId, string FileName, string ChangeSummary, string AddedBy, DateTime AddedUtc,
    string? ApprovedBy, DateOnly? EffectiveOn, DateOnly? ReviewedOn, string? ReviewedBy, string? WithdrawReason);

public sealed record ProcedureReceiptDto(string UserName, string DisplayName, DateTime? SignedUtc);

/// <param name="ToRead">The version to sign now.</param>
/// <param name="IMustSign">The signed-in person is a reader and has not signed <paramref name="ToRead"/>.</param>
/// <param name="Versions">Every version, or null for people who do not manage procedures.</param>
/// <param name="Receipts">Who must sign <paramref name="ToRead"/> and who has, or null for people who do not manage procedures.</param>
public sealed record ProcedureDto(
    long Id, string Number, string Title, string? Category, int ReviewMonths, bool EveryoneReads, bool IsActive, ProcedureVersionDto? InForce, ProcedureVersionDto? ToRead,
    bool IMustSign, DateTime? ISignedUtc, DateOnly? ReviewDueOn, DueState ReviewState, IReadOnlyList<ProcedureVersionDto>? Versions, IReadOnlyList<ProcedureReceiptDto>? Receipts, IReadOnlyList<string>? Readers);

/// <summary>Controlled procedures: versions, approval by a second person, review dates, and read-and-sign.</summary>
public sealed class ProcedureService(
    IRepository<Procedure> procedures, IRepository<ProcedureVersion> versions, IRepository<ProcedureReader> readers, IRepository<ProcedureReceipt> receipts, IRepository<RecordFile> files, IRepository<RecordFileContent> contents,
    IRepository<User> users, ISignatureService signatures, FacilityPolicyService policy, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    private DateOnly Today => FacilityTime.Day(clock.UtcNow);

    /// <param name="manage">Include drafts, past versions, and who has signed. The endpoint checks the permission.</param>
    public async Task<IReadOnlyList<ProcedureDto>> ListAsync(bool manage, CancellationToken ct = default)
    {
        var soon = await policy.GetDueSoonDaysAsync(ct);
        var staff = (await users.ListAsync(u => u.IsActive && !u.IsServiceAccount, ct)).ToDictionary(u => u.UserName, u => u.DisplayName, StringComparer.OrdinalIgnoreCase);
        var named = (await readers.ListAsync(r => r.IsActive, ct)).ToLookup(r => r.ProcedureId, r => r.UserName);
        var signed = (await receipts.ListAsync(ct)).ToLookup(r => r.ProcedureVersionId);
        var all = (await versions.ListAsync(ct)).ToLookup(v => v.ProcedureId);
        var names = (await files.ListAsync(f => f.Kind == RecordKind.Procedure, ct)).ToDictionary(f => f.Id, f => f.FileName);
        var rows = new List<ProcedureDto>();
        foreach (var p in (await procedures.ListAsync(ct)).Where(p => manage || p.IsActive))
        {
            var mine = all[p.Id].ToList();
            var inForce = ProcedureRule.InForce(mine, Today);
            var toRead = ProcedureRule.ToRead(mine, Today);
            if (!manage && toRead is null) continue;
            ProcedureVersionDto Row(ProcedureVersion v) => new(v.Id, v.Label, ProcedureRule.State(v, mine, Today), v.RecordFileId, names.GetValueOrDefault(v.RecordFileId, "file"), v.ChangeSummary, v.AddedBy, v.AddedUtc, v.ApprovedBy, v.EffectiveOn, v.ReviewedOn, v.ReviewedBy, v.WithdrawReason);
            var must = p.EveryoneReads ? staff.Keys.ToList() : named[p.Id].Where(staff.ContainsKey).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var done = toRead is null ? [] : signed[toRead.Id].GroupBy(r => r.UserName, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.Min(r => r.SignedUtc), StringComparer.OrdinalIgnoreCase);
            DateTime? iSigned = done.TryGetValue(currentUser.UserName, out var when) ? when : null;
            var due = p.IsActive ? ProcedureRule.ReviewDue(inForce, p.ReviewMonths) : null;
            rows.Add(new(p.Id, p.Number, p.Title, p.Category, p.ReviewMonths, p.EveryoneReads, p.IsActive, inForce is null ? null : Row(inForce), toRead is null ? null : Row(toRead),
                p.IsActive && toRead is not null && iSigned is null && must.Contains(currentUser.UserName, StringComparer.OrdinalIgnoreCase), iSigned, due, due is null ? DueState.Current : DueRule.State(due, Today, soon),
                manage ? mine.OrderByDescending(v => v.AddedUtc).ThenByDescending(v => v.Id).Select(Row).ToList() : null,
                manage && toRead is not null
                    ? must.Concat(done.Keys).Distinct(StringComparer.OrdinalIgnoreCase).Select(u => new ProcedureReceiptDto(u, staff.GetValueOrDefault(u, u), done.TryGetValue(u, out var at) ? at : null)).OrderBy(r => r.SignedUtc is not null).ThenBy(r => r.DisplayName).ToList()
                    : null,
                manage ? named[p.Id].Order().ToList() : null));
        }

        return rows.OrderByDescending(r => r.IMustSign).ThenBy(r => !r.IsActive).ThenBy(r => r.Number, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<OperationResult<Procedure>> SaveAsync(long? id, SaveProcedureRequest request, CancellationToken ct = default)
    {
        var number = request.Number?.Trim() ?? string.Empty;
        if (number.Length == 0 || string.IsNullOrWhiteSpace(request.Title)) return OperationResult<Procedure>.Fail("Enter a number and a title.");
        if (request.ReviewMonths is < 0 or > 120) return OperationResult<Procedure>.Fail("Enter how many months between reviews, up to 120. Use 0 for no set review.");
        if (await procedures.AnyAsync(p => p.Number == number && p.Id != (id ?? 0), ct)) return OperationResult<Procedure>.Fail("Another procedure has that number.");
        var row = id is null ? new Procedure() : await procedures.GetByIdAsync(id.Value, ct);
        if (row is null) return OperationResult<Procedure>.Fail("Procedure not found.");
        (row.Number, row.Title, row.Category, row.ReviewMonths, row.EveryoneReads, row.IsActive) = (number, request.Title.Trim(), Optional.Text(request.Category), request.ReviewMonths, request.EveryoneReads, request.IsActive);
        if (id is null) await procedures.AddAsync(row, ct);
        var known = (await users.ListAsync(u => u.IsActive && !u.IsServiceAccount, ct)).Select(u => u.UserName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var wanted = (request.Readers ?? []).Select(r => r.Trim()).Where(known.Contains).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var old in id is null ? [] : await readers.ListAsync(r => r.ProcedureId == id, ct))
        {
            var keep = wanted.Remove(old.UserName);
            if (old.IsActive == keep) continue;
            var tracked = (await readers.GetByIdAsync(old.Id, ct))!;
            tracked.IsActive = keep;
        }

        foreach (var name in wanted) await readers.AddAsync(new ProcedureReader { Procedure = row, UserName = name }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Procedure>.Ok(row);
    }

    public async Task<OperationResult<ProcedureVersion>> AddVersionAsync(long id, string? label, string? change, string? fileName, byte[] content, CancellationToken ct = default)
    {
        if (Optional.Text(label) is not { } name || Optional.Text(change) is not { } summary) return OperationResult<ProcedureVersion>.Fail("Enter the version and what changed.");
        if (RecordFileRule.Problem(fileName, content) is { } problem) return OperationResult<ProcedureVersion>.Fail(problem);
        if (await procedures.GetByIdAsync(id, ct) is not { IsActive: true }) return OperationResult<ProcedureVersion>.Fail("Choose a procedure that is in use.");
        if (await versions.AnyAsync(v => v.ProcedureId == id && v.Label == name, ct)) return OperationResult<ProcedureVersion>.Fail("This procedure already has a version with that name.");
        var file = new RecordFile
        {
            Kind = RecordKind.Procedure, RecordId = id, FileName = fileName!.Trim(), ContentType = RecordFileRule.ContentType(fileName.Trim()), SizeBytes = content.Length, Sha256 = Convert.ToHexString(SHA256.HashData(content)),
            Description = $"Version {name}", AddedUtc = clock.UtcNow, AddedBy = currentUser.UserName
        };
        await contents.AddAsync(new RecordFileContent { File = file, Content = content }, ct);
        var row = new ProcedureVersion { ProcedureId = id, Label = name, File = file, ChangeSummary = summary, AddedBy = currentUser.UserName, AddedUtc = clock.UtcNow };
        await versions.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ProcedureVersion>.Ok(row);
    }

    public async Task<OperationResult<ProcedureVersion>> ApproveAsync(long versionId, ApproveProcedureRequest request, CancellationToken ct = default)
    {
        var row = await versions.GetByIdAsync(versionId, ct);
        if (row is null || row.ApprovedUtc is not null || row.WithdrawnUtc is not null) return OperationResult<ProcedureVersion>.Fail("Choose a draft version.");
        if (string.Equals(row.AddedBy, currentUser.UserName, StringComparison.OrdinalIgnoreCase)) return OperationResult<ProcedureVersion>.Fail("Someone else must approve a version you added.");
        if (request.EffectiveOn < Today) return OperationResult<ProcedureVersion>.Fail("A version cannot start on a past day.");
        var signature = await signatures.RecordAsync(ProcedureRule.ApproveAction, "I approve this procedure version for use", nameof(ProcedureVersion), row.Id, request.Password, ct);
        if (!signature.Succeeded) return OperationResult<ProcedureVersion>.Fail(signature.Error!);
        if (!await signatures.ConsumeAsync(signature.Value, ct)) return OperationResult<ProcedureVersion>.Fail("That signature was already used. Sign again.");
        (row.ApprovedBy, row.ApprovedUtc, row.EffectiveOn, row.ApprovalSignatureId) = (currentUser.UserName, clock.UtcNow, request.EffectiveOn, signature.Value);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ProcedureVersion>.Ok(row);
    }

    public async Task<OperationResult<ProcedureVersion>> WithdrawAsync(long versionId, string? reason, CancellationToken ct = default)
    {
        var row = await versions.GetByIdAsync(versionId, ct);
        if (row is null || row.WithdrawnUtc is not null) return OperationResult<ProcedureVersion>.Fail("Version not found.");
        if (Optional.Text(reason) is not { } why) return OperationResult<ProcedureVersion>.Fail("Enter a reason.");
        (row.WithdrawnUtc, row.WithdrawnBy, row.WithdrawReason) = (clock.UtcNow, currentUser.UserName, why);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ProcedureVersion>.Ok(row);
    }

    /// <summary>The version in force was read again and needs no change. The next review counts from today.</summary>
    public async Task<OperationResult<ProcedureVersion>> ReviewAsync(long versionId, CancellationToken ct = default)
    {
        var row = await versions.GetByIdAsync(versionId, ct);
        if (row is null || ProcedureRule.InForce(await versions.ListAsync(v => v.ProcedureId == row.ProcedureId, ct), Today)?.Id != row.Id) return OperationResult<ProcedureVersion>.Fail("Only the version in force can be reviewed.");
        (row.ReviewedOn, row.ReviewedBy) = (Today, currentUser.UserName);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ProcedureVersion>.Ok(row);
    }

    public async Task<OperationResult<ProcedureReceipt>> SignAsync(long versionId, SignProcedureRequest request, CancellationToken ct = default)
    {
        var row = await versions.GetByIdAsync(versionId, ct);
        if (row is null || ProcedureRule.ToRead(await versions.ListAsync(v => v.ProcedureId == row.ProcedureId, ct), Today)?.Id != row.Id) return OperationResult<ProcedureReceipt>.Fail("There is a newer version to read.");
        if (await receipts.AnyAsync(r => r.ProcedureVersionId == versionId && r.UserName == currentUser.UserName, ct)) return OperationResult<ProcedureReceipt>.Fail("You already signed this version.");
        var signature = await signatures.RecordAsync(ProcedureRule.ReadAction, "I have read this procedure version and will follow it", nameof(ProcedureVersion), row.Id, request.Password, ct);
        if (!signature.Succeeded) return OperationResult<ProcedureReceipt>.Fail(signature.Error!);
        if (!await signatures.ConsumeAsync(signature.Value, ct)) return OperationResult<ProcedureReceipt>.Fail("That signature was already used. Sign again.");
        var receipt = new ProcedureReceipt { ProcedureVersionId = versionId, UserName = currentUser.UserName, SignedUtc = clock.UtcNow, SignatureId = signature.Value };
        await receipts.AddAsync(receipt, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ProcedureReceipt>.Ok(receipt);
    }
}
