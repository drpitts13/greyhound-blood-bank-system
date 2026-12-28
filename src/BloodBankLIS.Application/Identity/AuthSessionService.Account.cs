using System.Linq.Expressions;
using System.Security.Cryptography;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Identity;

/// <summary>A signed-in session. <see cref="Current"/> marks the one asking.</summary>
public sealed record SessionDto(
    long Id, string UserName, string DisplayName, string? Workstation, DateTime IssuedUtc, DateTime LastActivityUtc, DateTime EndsUtc, bool Current);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

/// <summary>Shown to the administrator once. Only its hash is stored.</summary>
public sealed record TemporaryPasswordDto(string UserName, string TemporaryPassword, bool Locked);

public sealed record PasswordRulesDto(int MinLength, int MaxLength, DateTime? ChangedUtc);

public sealed partial class AuthSessionService
{
    /// <summary>Letters and digits that are not mistaken for each other when read from paper.</summary>
    private const string TemporaryAlphabet = "abcdefghjkmnpqrstuvwxyz23456789";

    public async Task<OperationResult<PasswordRulesDto>> GetPasswordRulesAsync(string userName, CancellationToken cancellationToken = default)
    {
        var user = await _users.FirstOrDefaultAsync(u => u.UserName == userName, cancellationToken);
        return user is null
            ? OperationResult<PasswordRulesDto>.Fail("User not found.")
            : OperationResult<PasswordRulesDto>.Ok(new(await MinLengthAsync(cancellationToken), PasswordRule.MaxLength, user.PasswordChangedUtc));
    }

    /// <summary>
    /// Changes the signed-in person's own password. A wrong current password counts as a
    /// failed sign-in, so an unattended screen cannot be used to guess it. Every other
    /// session of that person ends.
    /// </summary>
    public async Task<OperationResult<bool>> ChangePasswordAsync(
        string userName, long? currentSessionId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await _users.FirstOrDefaultAsync(u => u.UserName == userName && u.IsActive && !u.IsLocked, cancellationToken);
        if (user is null || user.IsServiceAccount || string.IsNullOrEmpty(user.PasswordHash))
        {
            return OperationResult<bool>.Fail("This account has no password to change.");
        }

        if (!SecretHasher.Verify(request.CurrentPassword ?? string.Empty, user.PasswordHash))
        {
            await FailSignInAsync(user, "Wrong current password while changing it", cancellationToken);
            return OperationResult<bool>.Fail(user.IsLocked
                ? "The account is now locked after too many wrong passwords. Ask an administrator to unlock it."
                : "The current password is not right.");
        }

        var check = await CheckNewPasswordAsync(user, request.NewPassword, cancellationToken);
        if (check.Severity != RuleSeverity.Pass)
        {
            return OperationResult<bool>.Fail(check.Message);
        }

        user.FailedSignInCount = 0;
        SetPassword(user, request.NewPassword, mustChange: false, "Password changed by the user.");
        await RevokeOpenSessionsAsync(user.Id, "Password changed", cancellationToken, except: currentSessionId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<bool>.Ok(true);
    }

    /// <summary>
    /// Gives a person a random password that works for one sign-in, where they must choose
    /// their own. The caller checks permission. The account stays locked if it was locked.
    /// </summary>
    public async Task<OperationResult<TemporaryPasswordDto>> SetTemporaryPasswordAsync(
        long userId, string? reason, string? actingUserName, CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return OperationResult<TemporaryPasswordDto>.Fail("User not found.");
        }

        if (user.IsServiceAccount)
        {
            return OperationResult<TemporaryPasswordDto>.Fail("A service account does not sign in, so it has no password.");
        }

        if (string.Equals(user.UserName, actingUserName, StringComparison.OrdinalIgnoreCase))
        {
            return OperationResult<TemporaryPasswordDto>.Fail("Change your own password under Password and sessions.");
        }

        var length = Math.Max(16, await MinLengthAsync(cancellationToken));
        var temporary = string.Join('-', RandomNumberGenerator.GetString(TemporaryAlphabet, length).Chunk(4).Select(c => new string(c)));
        SetPassword(user, temporary, mustChange: true, string.IsNullOrWhiteSpace(reason) ? "Temporary password set." : reason.Trim(), actingUserName);
        await RevokeOpenSessionsAsync(user.Id, "Temporary password set", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<TemporaryPasswordDto>.Ok(new(user.UserName, temporary, user.IsLocked));
    }

    /// <summary>Locks one screen. The session stays open and still ends when it has been idle too long.</summary>
    public async Task LockAsync(long sessionId, CancellationToken cancellationToken = default)
    {
        var session = await _sessions.GetByIdAsync(sessionId, cancellationToken);
        if (session is null || session.RevokedUtc is not null || session.LockedUtc is not null) return;
        session.LockedUtc = _clock.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Opens a locked screen for the person who locked it. A wrong secret counts as a failed sign-in.</summary>
    public async Task<OperationResult<bool>> UnlockAsync(long sessionId, string? secret, CancellationToken cancellationToken = default)
    {
        var session = await _sessions.GetByIdAsync(sessionId, cancellationToken);
        var user = session is null ? null : await _users.GetByIdAsync(session.UserId, cancellationToken);
        if (session is null || user is null || session.RevokedUtc is not null || !user.IsActive || user.IsLocked) return OperationResult<bool>.Fail("This session has ended. Sign in again.");
        var good = !string.IsNullOrEmpty(secret)
            && ((!string.IsNullOrEmpty(user.PasswordHash) && SecretHasher.Verify(secret, user.PasswordHash)) || (!string.IsNullOrEmpty(user.PinHash) && SecretHasher.Verify(secret, user.PinHash)));
        if (!good)
        {
            await FailSignInAsync(user, "Wrong password at a locked screen", cancellationToken);
            return OperationResult<bool>.Fail(user.IsLocked ? "The account is now locked after too many wrong passwords. Ask an administrator to unlock it." : "That password or PIN is not right.");
        }

        user.FailedSignInCount = 0;
        session.LockedUtc = null;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<bool>.Ok(true);
    }

    /// <summary>Open sessions, newest activity first; one person's, or everyone's when <paramref name="userName"/> is null.</summary>
    public async Task<IReadOnlyList<SessionDto>> ListOpenSessionsAsync(string? userName, long? currentSessionId, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        long? userId = userName is null ? null : (await _users.FirstOrDefaultAsync(u => u.UserName == userName, cancellationToken))?.Id ?? 0;
        var open = await _sessions.ListAsync(IsOpen(now, userId), cancellationToken);
        var ids = open.Select(s => s.UserId).Distinct().ToList();
        var people = (await _users.ListAsync(u => ids.Contains(u.Id), cancellationToken)).ToDictionary(u => u.Id);
        return open
            .Where(s => people.ContainsKey(s.UserId))
            .OrderByDescending(s => s.LastActivityUtc)
            .Select(s => new SessionDto(
                s.Id, people[s.UserId].UserName, people[s.UserId].DisplayName, s.Workstation, s.IssuedUtc, s.LastActivityUtc,
                s.IdleExpiresUtc < s.AbsoluteExpiresUtc ? s.IdleExpiresUtc : s.AbsoluteExpiresUtc, s.Id == currentSessionId))
            .ToList();
    }

    /// <summary>Ends one session. With <paramref name="ownerUserName"/> set, only that person's own session can be ended.</summary>
    public async Task<OperationResult<bool>> RevokeSessionAsync(
        long sessionId, string? ownerUserName, string reason, string? actingUserName, CancellationToken cancellationToken = default)
    {
        var session = await _sessions.GetByIdAsync(sessionId, cancellationToken);
        var user = session is null ? null : await _users.GetByIdAsync(session.UserId, cancellationToken);
        if (session is null || user is null || (ownerUserName is not null && user.UserName != ownerUserName))
        {
            return OperationResult<bool>.Fail("Session not found.");
        }

        if (session.RevokedUtc is not null)
        {
            return OperationResult<bool>.Ok(true);
        }

        session.RevokedUtc = _clock.UtcNow;
        session.RevokedReason = reason;
        _audit.Record(
            AuditEventType.Logout, nameof(User), user.Id,
            newValue: new { SessionId = session.Id, session.Workstation }, reason: reason, actingUserName: actingUserName);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<bool>.Ok(true);
    }

    private async Task<int> MinLengthAsync(CancellationToken cancellationToken) =>
        _policy is null ? PasswordRule.DefaultMinLength : await _policy.GetPasswordMinLengthAsync(cancellationToken);

    private async Task<RuleResult> CheckNewPasswordAsync(User user, string? password, CancellationToken cancellationToken) =>
        PasswordRule.Evaluate(
            password, user.UserName,
            // Hashing is slow on purpose, so only compare input that could be accepted.
            password is { Length: <= PasswordRule.MaxLength } && SecretHasher.Verify(password, user.PasswordHash),
            await MinLengthAsync(cancellationToken));

    private void SetPassword(User user, string password, bool mustChange, string reason, string? actingUserName = null)
    {
        user.PasswordHash = SecretHasher.Hash(password);
        user.PasswordChangedUtc = _clock.UtcNow;
        user.MustChangePassword = mustChange;
        _audit.Record(
            actingUserName is null ? AuditEventType.Update : AuditEventType.UserRole, nameof(User), user.Id,
            newValue: new { PasswordChanged = true, MustChangePassword = mustChange }, reason: reason, actingUserName: actingUserName ?? user.UserName);
    }

    private static Expression<Func<AuthSession, bool>> IsOpen(DateTime now, long? userId) =>
        s => s.RevokedUtc == null && s.AbsoluteExpiresUtc > now && s.IdleExpiresUtc > now && (userId == null || s.UserId == userId);
}
