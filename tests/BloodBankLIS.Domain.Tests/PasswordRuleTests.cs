using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Domain.Tests;

public class PasswordRuleTests
{
    [Theory]
    [InlineData("copper lantern river", true)]
    [InlineData("nine8seven6five", true)]
    [InlineData("short", false)]
    [InlineData("            ", false)]
    [InlineData("password1234!", false)]
    [InlineData("Welcome2026!!", false)]
    [InlineData("123456789012", false)]
    [InlineData("aaaaaaaaaaaaaa", false)]
    [InlineData("my name is TECH1 ok", false)]
    public void Password_IsRefusedWhenShortOrEasyToGuess(string password, bool accepted) =>
        Assert.Equal(accepted, PasswordRule.Evaluate(password, "tech1", false, 12).Severity == RuleSeverity.Pass);

    [Fact]
    public void Password_IsRefusedWhenUnchangedOrTooLong()
    {
        Assert.Equal(RuleSeverity.HardStop, PasswordRule.Evaluate("copper lantern river", "tech1", true, 12).Severity);
        Assert.Equal(RuleSeverity.HardStop, PasswordRule.Evaluate(string.Concat(Enumerable.Repeat("copper ", 30)), "tech1", false, 12).Severity);
    }
}
