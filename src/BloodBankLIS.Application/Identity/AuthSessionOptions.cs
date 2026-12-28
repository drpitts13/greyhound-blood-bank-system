namespace BloodBankLIS.Application.Identity;

/// <summary>
/// Interactive authentication. Legacy <c>X-User</c> is off unless an explicit
/// test host sets <see cref="AllowLegacyIdentityHeader"/>.
/// </summary>
public sealed class AuthSessionOptions
{
    public const string SectionName = "Auth";

    public bool AllowLegacyIdentityHeader { get; set; }

    /// <summary>
    /// The password every seeded demonstration account has. Accepted only in development and training, whichever
    /// account it is on, so a demonstration account copied to a live system cannot be used there.
    /// </summary>
    public const string DemoPassword = "demo";

    public bool AllowDemoPassword { get; set; }

    public int IdleTimeoutMinutes { get; set; } = 30;

    public int AbsoluteTimeoutHours { get; set; } = 12;
}
