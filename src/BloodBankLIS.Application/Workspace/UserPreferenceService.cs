using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Workspace;

public sealed record SavePreferenceRequest(string Key, string? Value);

/// <summary>Reads and saves the signed-in user's own display preferences.</summary>
public sealed class UserPreferenceService
{
    private readonly IRepository<UserPreference> _preferences;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public UserPreferenceService(IRepository<UserPreference> preferences, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _preferences = preferences;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyDictionary<string, string>> GetAsync(CancellationToken ct = default)
    {
        var user = _currentUser.UserName;
        return (await _preferences.ListAsync(p => p.UserName == user, ct))
            .Where(p => p.Value.Length > 0)
            .ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
    }

    /// <summary>Saves one preference. An empty value clears it.</summary>
    public async Task<OperationResult<bool>> SaveAsync(SavePreferenceRequest request, CancellationToken ct = default)
    {
        if (UserPreferenceRule.Validate(request.Key, request.Value) is { } error)
        {
            return OperationResult<bool>.Fail(error);
        }

        var user = _currentUser.UserName;
        var value = request.Value ?? string.Empty;
        var row = await _preferences.FirstOrDefaultAsync(p => p.UserName == user && p.Key == request.Key, ct);
        if (row is null)
        {
            await _preferences.AddAsync(new UserPreference { UserName = user, Key = request.Key, Value = value }, ct);
        }
        else
        {
            row.Value = value;
            _preferences.Update(row);
        }

        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<bool>.Ok(true);
    }
}
