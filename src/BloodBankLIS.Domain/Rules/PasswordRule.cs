namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// What a new password must be. Length does the work: there are no rules about symbols or
/// digits, which push people toward predictable changes. The facility sets the length.
/// </summary>
public static class PasswordRule
{
    public const string Code = "SEC-PASSWORD";
    public const int DefaultMinLength = 12;

    /// <summary>Longer input is refused so hashing cannot be used to tie up the server.</summary>
    public const int MaxLength = 128;

    /// <summary>Words that make a password easy to guess when they are nearly all of it.</summary>
    private static readonly string[] Common =
        ["password", "passw0rd", "p@ssword", "p@ssw0rd", "letmein", "welcome", "qwerty", "qwertyuiop", "asdfghjkl", "iloveyou", "administrator", "admin", "bloodbank", "greyhound", "changeme", "abcdefghijkl", "abc", "1q2w3e4r5t6y"];

    public static RuleResult Evaluate(string? password, string userName, bool sameAsCurrent, int minLength)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < minLength)
        {
            return RuleResult.HardStop(Code, $"Use at least {minLength} characters.");
        }

        if (password.Length > MaxLength)
        {
            return RuleResult.HardStop(Code, $"Use at most {MaxLength} characters.");
        }

        if (sameAsCurrent)
        {
            return RuleResult.HardStop(Code, "Choose a password that is not the one you have now.");
        }

        if (userName.Length >= 3 && password.Contains(userName, StringComparison.OrdinalIgnoreCase))
        {
            return RuleResult.HardStop(Code, "Leave your username out of the password.");
        }

        return IsEasyToGuess(password)
            ? RuleResult.HardStop(Code, "This password is easy to guess. Try several unrelated words.")
            : RuleResult.Pass(Code, "Password accepted.");
    }

    /// <summary>One character over and over, a run of digits, or a common word padded with digits and symbols.</summary>
    private static bool IsEasyToGuess(string password)
    {
        if (password.Distinct().Count() < 4)
        {
            return true;
        }

        var core = new string(password.Where(char.IsLetter).ToArray());
        var trimmed = password.Trim().TrimEnd("0123456789!@#$%^&*().,_-+= ".ToCharArray());
        return core.Length == 0
            || Common.Any(word =>
                string.Equals(core, word, StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, word, StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, word + word, StringComparison.OrdinalIgnoreCase));
    }
}
