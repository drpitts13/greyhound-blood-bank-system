using BloodBankLIS.Domain.Common;

namespace BloodBankLIS.Domain.Entities;

/// <summary>One display preference for one user, such as the theme or a saved filter.</summary>
public class UserPreference : BaseEntity, IUserInterfaceState
{
    public string UserName { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;
}
