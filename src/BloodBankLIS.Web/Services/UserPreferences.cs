using BloodBankLIS.Domain.Rules;
using Microsoft.JSInterop;

namespace BloodBankLIS.Web.Services;

/// <summary>The signed-in user's saved display preferences for this circuit.</summary>
public sealed class UserPreferences
{
    private readonly BloodBankApiClient _api;
    private readonly UserSession _session;
    private Dictionary<string, string> _values = new(StringComparer.Ordinal);
    private string? _loadedFor;
    private Task? _loading;

    public UserPreferences(BloodBankApiClient api, UserSession session)
    {
        _api = api;
        _session = session;
    }

    public event Action? Changed;

    /// <summary>Loads once per signed-in user. A failed load leaves the defaults and is tried again next time.</summary>
    public Task EnsureLoadedAsync()
    {
        if (!_session.IsSignedIn || _loadedFor == _session.UserName)
        {
            return Task.CompletedTask;
        }

        return _loading is { IsCompleted: false } ? _loading : _loading = LoadAsync();
    }

    public string? Get(string key) => _values.TryGetValue(key, out var value) ? value : null;

    public long? GetId(string key) => long.TryParse(Get(key), out var id) ? id : null;

    /// <summary>Rows on one page of a list, as this person chose.</summary>
    public int Rows(int usual = 50) => int.TryParse(Get(UserPreferenceRule.Rows), out var rows) ? rows : usual;

    public async Task<ApiResult<object>> SaveAsync(string key, string? value)
    {
        var result = await _api.SavePreferenceAsync(key, value);
        if (result.Succeeded)
        {
            if (string.IsNullOrEmpty(value)) _values.Remove(key);
            else _values[key] = value;
            Changed?.Invoke();
        }

        return result;
    }

    public ValueTask ApplyAppearanceAsync(IJSRuntime js) => js.InvokeVoidAsync(
        "bbAppearance.apply", Get(UserPreferenceRule.Theme) ?? "light", Get(UserPreferenceRule.TextSize) ?? "normal",
        Get(UserPreferenceRule.Touch) ?? "auto", Get(UserPreferenceRule.ScanSignal) ?? "sound",
        Get(UserPreferenceRule.Density) ?? "normal");

    private async Task LoadAsync()
    {
        var user = _session.UserName;
        var result = await _api.GetPreferencesAsync();
        if (result.Succeeded && result.Value is not null)
        {
            _values = new Dictionary<string, string>(result.Value, StringComparer.Ordinal);
            _loadedFor = user;
            Changed?.Invoke();
        }
    }
}
