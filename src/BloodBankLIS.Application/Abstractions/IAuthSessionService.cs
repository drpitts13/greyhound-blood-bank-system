using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Identity;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Abstractions;

public interface IAuthSessionService
{
    Task<OperationResult<AuthLoginResult>> LoginAsync(
        string userName,
        string? password,
        string? workstation,
        string? oneTimeCode = null,
        string? newPassword = null,
        CancellationToken cancellationToken = default);

    Task<OperationResult<bool>> LogoutAsync(string? token, CancellationToken cancellationToken = default);

    Task<AuthSessionPrincipal?> ResolveAsync(string? token, CancellationToken cancellationToken = default);

    Task TouchAsync(long sessionId, CancellationToken cancellationToken = default);

    Task LockAsync(long sessionId, CancellationToken cancellationToken = default);

    Task<OperationResult<bool>> UnlockAsync(long sessionId, string? secret, CancellationToken cancellationToken = default);

    Task RevokeUserSessionsAsync(long userId, string reason, CancellationToken cancellationToken = default);

    Task<OperationResult<PasswordRulesDto>> GetPasswordRulesAsync(string userName, CancellationToken cancellationToken = default);

    Task<OperationResult<bool>> ChangePasswordAsync(
        string userName, long? currentSessionId, ChangePasswordRequest request, CancellationToken cancellationToken = default);

    Task<OperationResult<TemporaryPasswordDto>> SetTemporaryPasswordAsync(
        long userId, string? reason, string? actingUserName, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SessionDto>> ListOpenSessionsAsync(string? userName, long? currentSessionId, CancellationToken cancellationToken = default);

    Task<OperationResult<bool>> RevokeSessionAsync(
        long sessionId, string? ownerUserName, string reason, string? actingUserName, CancellationToken cancellationToken = default);
}
