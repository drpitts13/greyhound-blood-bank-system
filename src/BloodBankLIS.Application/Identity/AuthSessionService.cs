using System.Security.Cryptography;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Identity;

public sealed partial class AuthSessionService : IAuthSessionService
{
    public const int FailedSignInLockoutThreshold = 5;

    private readonly IRepository<User> _users;
    private readonly IRepository<AuthSession> _sessions;
    private readonly IUserSignInStore _signIns;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly IAuditWriter _audit;
    private readonly IPermissionEvaluator _permissions;
    private readonly AuthSessionOptions _options;
    private readonly FacilityPolicyService? _policy;
    private readonly ISecretProtector? _protector;

    public AuthSessionService(
        IRepository<User> users,
        IRepository<AuthSession> sessions,
        IUserSignInStore signIns,
        IUnitOfWork unitOfWork,
        IClock clock,
        IAuditWriter audit,
        IPermissionEvaluator permissions,
        AuthSessionOptions options,
        FacilityPolicyService? policy = null,
        ISecretProtector? protector = null)
    {
        _users = users;
        _sessions = sessions;
        _signIns = signIns;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _audit = audit;
        _permissions = permissions;
        _options = options;
        _policy = policy;
        _protector = protector;
    }

    public async Task<OperationResult<AuthLoginResult>> LoginAsync(
        string userName,
        string? password,
        string? workstation,
        string? oneTimeCode = null,
        string? newPassword = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return OperationResult<AuthLoginResult>.Fail("Sign-in failed.");
        }

        var user = await _users.FirstOrDefaultAsync(u => u.UserName == userName.Trim(), cancellationToken);
        if (user is null || !user.IsActive || user.IsServiceAccount)
        {
            return OperationResult<AuthLoginResult>.Fail("Sign-in failed.");
        }

        if (user.IsLocked)
        {
            _audit.Record(
                AuditEventType.Lockout,
                nameof(User),
                user.Id,
                reason: "Locked account sign-in attempt",
                actingUserName: user.UserName);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return OperationResult<AuthLoginResult>.Fail("Sign-in failed.");
        }

        if (string.IsNullOrEmpty(user.PasswordHash)
            || !SecretHasher.Verify(password ?? string.Empty, user.PasswordHash))
        {
            return await FailSignInAsync(user, "Failed sign-in", cancellationToken);
        }

        if (password == AuthSessionOptions.DemoPassword && !_options.AllowDemoPassword)
        {
            _audit.Record(AuditEventType.Login, nameof(User), user.Id, newValue: new { Refused = "Demonstration password outside training" }, reason: "Sign-in refused: the demonstration password works only in training.", actingUserName: user.UserName);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return OperationResult<AuthLoginResult>.Fail("Sign-in failed.");
        }

        if (user.MustChangePassword)
        {
            // Asked before the one-time code, so a rejected new password does not use up the code.
            var check = string.IsNullOrEmpty(newPassword) ? null : await CheckNewPasswordAsync(user, newPassword, cancellationToken);
            if (check is null || check.Severity != RuleSeverity.Pass)
            {
                return OperationResult<AuthLoginResult>.Ok(Pending(user, new MfaChallenge(
                    MfaRequirement.PasswordChange,
                    Message: check?.Message ?? $"Your password is temporary. Choose your own, at least {await MinLengthAsync(cancellationToken)} characters.")));
            }
        }

        var now = _clock.UtcNow;
        var codes = await _permissions.GetPermissionsAsync(user.UserName, cancellationToken);
        var mfaEnabled = _policy is not null && await _policy.GetMfaEnabledAsync(cancellationToken);
        var required = mfaEnabled && MfaRule.IsRequired(
            mfaEnabled,
            await _policy!.GetRequireAllUsersMfaAsync(cancellationToken),
            await _policy.GetRequirePrivilegedMfaAsync(cancellationToken),
            MfaRule.IsPrivileged(codes));
        var mfa = MfaRule.Evaluate(mfaEnabled, required, user.TotpSecretProtected is not null);
        if (mfa != MfaRequirement.None && _protector is null)
        {
            // A second factor is needed but cannot be checked here: refuse rather than skip it.
            return OperationResult<AuthLoginResult>.Fail("Sign-in failed.");
        }

        // What a good code changes, applied only after the sign-in itself is recorded below: that step re-reads the user.
        Action? applySecondFactor = null;
        if (mfa == MfaRequirement.Challenge)
        {
            if (string.IsNullOrWhiteSpace(oneTimeCode))
            {
                // Right password, code still needed: not a failed attempt, and no session yet.
                return OperationResult<AuthLoginResult>.Ok(Pending(user, new MfaChallenge(MfaRequirement.Challenge)));
            }

            var step = Totp.Verify(Totp.FromBase32(_protector!.Unprotect(user.TotpSecretProtected!)), oneTimeCode, now, user.TotpLastStep);
            if (step is null)
            {
                return await FailSignInAsync(user, "Failed one-time code", cancellationToken);
            }

            applySecondFactor = () => user.TotpLastStep = step;
        }
        else if (mfa == MfaRequirement.EnrollmentRequired)
        {
            // OCD-037: no session until the user has an authenticator. The key is set up on
            // the sign-in screen and the first valid code completes enrollment and sign-in.
            if (user.TotpPendingSecretProtected is null)
            {
                user.TotpPendingSecretProtected = _protector!.Protect(Totp.ToBase32(Totp.NewSecret()));
            }

            var pending = Totp.FromBase32(_protector!.Unprotect(user.TotpPendingSecretProtected));
            if (string.IsNullOrWhiteSpace(oneTimeCode))
            {
                _audit.Record(
                    AuditEventType.Login,
                    nameof(User),
                    user.Id,
                    newValue: new { Refused = "Authenticator required by facility policy" },
                    reason: "Sign-in refused until an authenticator is set up.",
                    actingUserName: user.UserName);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                return OperationResult<AuthLoginResult>.Ok(Pending(user, new MfaChallenge(
                    MfaRequirement.EnrollmentRequired,
                    Totp.ToBase32(pending),
                    Totp.ProvisioningUri(MfaService.Issuer, user.UserName, pending))));
            }

            var step = Totp.Verify(pending, oneTimeCode, now, null);
            if (step is null)
            {
                return await FailSignInAsync(user, "Failed one-time code during authenticator setup", cancellationToken);
            }

            var enrolled = user.TotpPendingSecretProtected;
            applySecondFactor = () =>
            {
                user.TotpSecretProtected = enrolled;
                user.TotpPendingSecretProtected = null;
                user.TotpEnrolledUtc = now;
                user.TotpLastStep = step;
                _audit.Record(
                    AuditEventType.Update,
                    nameof(User),
                    user.Id,
                    new { MfaEnrolled = false },
                    new { MfaEnrolled = true },
                    "Authenticator enrolled at sign-in.",
                    actingUserName: user.UserName);
            };
        }

        if (!await _signIns.RecordSuccessfulSignInAsync(user.Id, now, cancellationToken))
        {
            // Locked or deactivated by a concurrent request after the checks above.
            return OperationResult<AuthLoginResult>.Fail("Sign-in failed.");
        }

        applySecondFactor?.Invoke();
        if (user.MustChangePassword)
        {
            SetPassword(user, newPassword!, mustChange: false, "Temporary password replaced at sign-in.");
        }

        var idle = TimeSpan.FromMinutes(Math.Max(1, _options.IdleTimeoutMinutes));
        var absolute = TimeSpan.FromHours(Math.Max(1, _options.AbsoluteTimeoutHours));
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        var session = new AuthSession
        {
            UserId = user.Id,
            TokenHash = SecretHasher.HashOpaqueToken(rawToken),
            IssuedUtc = now,
            LastActivityUtc = now,
            AbsoluteExpiresUtc = now.Add(absolute),
            IdleExpiresUtc = now.Add(idle),
            Workstation = string.IsNullOrWhiteSpace(workstation) ? null : workstation.Trim()
        };

        await _sessions.AddAsync(session, cancellationToken);
        _audit.Record(
            AuditEventType.Login,
            nameof(User),
            user.Id,
            newValue: new
            {
                session.Workstation,
                AbsoluteExpiresUtc = session.AbsoluteExpiresUtc,
                SecondFactor = mfa == MfaRequirement.None ? null : "TOTP"
            },
            actingUserName: user.UserName);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var securityLevel = await _permissions.GetMaxSecurityLevelAsync(user.UserName, cancellationToken);
        return OperationResult<AuthLoginResult>.Ok(new AuthLoginResult(
            rawToken,
            user.UserName,
            user.DisplayName,
            securityLevel,
            codes.OrderBy(c => c).ToArray()));
    }

    /// <summary>Password accepted, second factor outstanding: no token and no permissions.</summary>
    private static AuthLoginResult Pending(User user, MfaChallenge challenge) =>
        new(string.Empty, user.UserName, user.DisplayName, 0, [], challenge);

    /// <summary>Counts a failed attempt; the fifth in a row locks the account.</summary>
    private async Task<OperationResult<AuthLoginResult>> FailSignInAsync(User user, string reason, CancellationToken cancellationToken)
    {
        // One conditional UPDATE per step, so failures at the same moment never lose a count;
        // the explicit audit events below carry what the bypassed audit hook would have.
        var failure = await _signIns.RecordFailedSignInAsync(user.Id, FailedSignInLockoutThreshold, cancellationToken);
        if (failure.LockedNow)
        {
            _audit.Record(
                AuditEventType.Lockout,
                nameof(User),
                user.Id,
                newValue: new { failure.FailedSignInCount, IsLocked = true },
                reason: reason + " lockout",
                actingUserName: user.UserName);
            await RevokeOpenSessionsAsync(user.Id, "Account locked after failed sign-in", cancellationToken);
        }
        else
        {
            _audit.Record(
                AuditEventType.SignatureFailed,
                nameof(User),
                user.Id,
                newValue: new { failure.FailedSignInCount },
                reason: reason,
                actingUserName: user.UserName);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<AuthLoginResult>.Fail("Sign-in failed.");
    }

    public async Task<OperationResult<bool>> LogoutAsync(string? token, CancellationToken cancellationToken = default)
    {
        var session = await FindByTokenAsync(token, cancellationToken);
        if (session is null)
        {
            return OperationResult<bool>.Ok(true);
        }

        if (session.RevokedUtc is null)
        {
            session.RevokedUtc = _clock.UtcNow;
            session.RevokedReason = "Logout";
            _audit.Record(
                AuditEventType.Logout,
                nameof(User),
                session.UserId,
                newValue: new { SessionId = session.Id },
                actingUserName: session.User?.UserName);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return OperationResult<bool>.Ok(true);
    }

    public async Task<AuthSessionPrincipal?> ResolveAsync(string? token, CancellationToken cancellationToken = default)
    {
        var session = await FindByTokenAsync(token, cancellationToken);
        if (session?.User is null)
        {
            return null;
        }

        var check = AuthSessionValidityRule.Evaluate(
            _clock.UtcNow,
            session.RevokedUtc,
            session.AbsoluteExpiresUtc,
            session.IdleExpiresUtc,
            session.User.IsActive,
            session.User.IsLocked);

        return check.Severity == RuleSeverity.Pass
            ? new AuthSessionPrincipal(session.Id, session.UserId, session.User.UserName, session.Workstation, session.LockedUtc is not null)
            : null;
    }

    public async Task TouchAsync(long sessionId, CancellationToken cancellationToken = default)
    {
        var session = await _sessions.GetByIdAsync(sessionId, cancellationToken);
        if (session is null || session.RevokedUtc is not null)
        {
            return;
        }

        var now = _clock.UtcNow;
        if (now - session.LastActivityUtc < TimeSpan.FromMinutes(1))
        {
            return;
        }

        var idle = TimeSpan.FromMinutes(Math.Max(1, _options.IdleTimeoutMinutes));
        session.LastActivityUtc = now;
        session.IdleExpiresUtc = now.Add(idle);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeUserSessionsAsync(long userId, string reason, CancellationToken cancellationToken = default)
    {
        await RevokeOpenSessionsAsync(userId, reason, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task RevokeOpenSessionsAsync(long userId, string reason, CancellationToken cancellationToken, long? except = null)
    {
        var open = await _sessions.ListAsync(
            s => s.UserId == userId && s.RevokedUtc == null && s.Id != except,
            cancellationToken);
        var now = _clock.UtcNow;
        foreach (var session in open)
        {
            var tracked = await _sessions.GetByIdAsync(session.Id, cancellationToken);
            if (tracked is null || tracked.RevokedUtc is not null)
            {
                continue;
            }

            tracked.RevokedUtc = now;
            tracked.RevokedReason = reason;
        }
    }

    private async Task<AuthSession?> FindByTokenAsync(string? token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var hash = SecretHasher.HashOpaqueToken(token);
        var session = await _sessions.FirstOrDefaultAsync(s => s.TokenHash == hash, cancellationToken);
        if (session is null)
        {
            return null;
        }

        if (session.User is null)
        {
            session.User = await _users.GetByIdAsync(session.UserId, cancellationToken);
        }

        return session;
    }
}
