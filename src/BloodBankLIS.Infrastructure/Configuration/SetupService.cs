using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Identity;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Infrastructure.Configuration;

/// <param name="IsDone">Seen by the system, or recorded by a person for a step it cannot see.</param>
public sealed record SetupStepDto(string Key, string Group, string Title, string Why, string? Link, bool IsChecked, bool IsDone, string? Found, SetupAnswer? Answer, string? Note, string? AnsweredBy, DateTime? AnsweredUtc);

public sealed record AnswerSetupRequest(SetupAnswer Answer, string? Note);

/// <summary>The go-live checklist: what the system can see for itself, and what people recorded.</summary>
public sealed class SetupService(BloodBankDbContext db, IClock clock, ICurrentUser user)
{
    public async Task<IReadOnlyList<SetupStepDto>> GetAsync(CancellationToken ct = default)
    {
        var found = await LookAsync(ct);
        var answers = await db.SetupSignOffs.AsNoTracking().ToDictionaryAsync(a => a.ItemKey, ct);
        return SetupChecklist.Steps.Select(s =>
        {
            var answer = answers.GetValueOrDefault(s.Key);
            var seen = found.TryGetValue(s.Key, out var look) ? look : default;
            // A step the system can see is done when it sees it. Someone can still say it is not needed here.
            return new SetupStepDto(s.Key, s.Group, s.Title, s.Why, s.Link, s.IsChecked, s.IsChecked ? seen.Done || answer?.Answer == SetupAnswer.NotNeeded : answer is not null, seen.Text, answer?.Answer, answer?.Note, answer?.AnsweredBy, answer?.AnsweredUtc);
        }).ToList();
    }

    public async Task<OperationResult<SetupSignOff>> AnswerAsync(string key, AnswerSetupRequest request, CancellationToken ct = default)
    {
        if (SetupChecklist.Find(key) is not { } step) return OperationResult<SetupSignOff>.Fail("Step not found.");
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (!Enum.IsDefined(request.Answer)) return OperationResult<SetupSignOff>.Fail("Choose an answer.");
        if (request.Answer == SetupAnswer.Done && step.IsChecked) return OperationResult<SetupSignOff>.Fail("The system checks this step itself.");
        if (request.Answer == SetupAnswer.NotNeeded && note is null) return OperationResult<SetupSignOff>.Fail("Say why this is not needed.");
        var row = await db.SetupSignOffs.FirstOrDefaultAsync(a => a.ItemKey == key, ct);
        if (row is null) db.SetupSignOffs.Add(row = new SetupSignOff { ItemKey = key });
        (row.Answer, row.Note, row.AnsweredBy, row.AnsweredUtc) = (request.Answer, note, user.UserName, clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return OperationResult<SetupSignOff>.Ok(row);
    }

    public async Task<OperationResult<bool>> ClearAsync(string key, CancellationToken ct = default)
    {
        var row = await db.SetupSignOffs.FirstOrDefaultAsync(a => a.ItemKey == key, ct);
        if (row is null) return OperationResult<bool>.Fail("Answer not found.");
        db.SetupSignOffs.Remove(row);
        await db.SaveChangesAsync(ct);
        return OperationResult<bool>.Ok(true);
    }

    private async Task<Dictionary<string, (bool Done, string Text)>> LookAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var zone = (await db.SystemSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == FacilityPolicyKeys.TimeZone, ct))?.Value;
        var managers = await db.Users.CountAsync(u => u.IsActive && !u.IsServiceAccount && !DatabaseSeeder.DemoUserNames.Contains(u.UserName) && u.UserRoles.Any(r => r.Role!.RolePermissions.Any(p => p.Permission!.Code == PermissionCodes.AdminUsersManage)), ct);
        var demo = (await db.Users.AsNoTracking().Where(u => u.IsActive && u.PasswordHash != null && DatabaseSeeder.DemoUserNames.Contains(u.UserName)).ToListAsync(ct))
            .Where(u => SecretHasher.Verify(AuthSessionOptions.DemoPassword, u.PasswordHash!)).Select(u => u.UserName).ToList();
        var tables = await db.Set<CompatibilityRuleVersion>().CountAsync(v => v.IsActive, ct);
        var backup = DatabaseBackupRule.LastGoodUtc(await db.DatabaseBackups.AsNoTracking().ToListAsync(ct));
        var restore = await db.RestoreTests.AsNoTracking().OrderByDescending(r => r.StartedUtc).FirstOrDefaultAsync(ct);
        return new()
        {
            [SetupChecklist.TimeZone] = (!string.IsNullOrWhiteSpace(zone) && zone != "UTC", string.IsNullOrWhiteSpace(zone) ? "Not chosen" : zone),
            [SetupChecklist.People] = (managers >= 2, $"{managers} found, demonstration accounts not counted"),
            [SetupChecklist.DemoAccounts] = (demo.Count == 0, demo.Count == 0 ? "None is on" : $"Still on: {string.Join(", ", demo)}"),
            [SetupChecklist.Tests] = await CountAsync(db.TestDefinitions.Where(t => t.IsActive), 1),
            [SetupChecklist.Products] = await CountAsync(db.ProductTypes.Where(t => t.IsActive), 1),
            [SetupChecklist.Compatibility] = (tables == 1, tables == 1 ? "One in use" : $"{tables} in use"),
            [SetupChecklist.Locations] = await CountAsync(db.Set<OrderingLocation>().Where(t => t.IsActive), 1),
            [SetupChecklist.Storage] = await CountAsync(db.Set<InventoryLocation>().Where(t => t.IsActive), 1),
            [SetupChecklist.Suppliers] = await CountAsync(db.Set<BloodSupplier>().Where(t => t.IsActive), 1),
            [SetupChecklist.Printers] = (await db.PdfPrinters.AnyAsync(p => p.IsActive, ct) || await db.ZebraPrinters.AnyAsync(p => p.IsActive, ct)) is var any ? (any, any ? "Found" : "None yet") : default,
            [SetupChecklist.Backup] = (backup >= now.AddHours(-48), backup is DateTime b ? $"Last good backup {b.FacilityStamp()}" : "None yet"),
            [SetupChecklist.RestoreTest] = (restore is { Passed: true }, restore is null ? "Not tested yet" : $"{(restore.Passed ? "Passed" : "Failed")} {restore.StartedUtc.FacilityStamp()}")
        };

        async Task<(bool, string)> CountAsync<T>(IQueryable<T> rows, int least) => await rows.CountAsync(ct) is var n ? (n >= least, $"{n} in use") : default;
    }
}
