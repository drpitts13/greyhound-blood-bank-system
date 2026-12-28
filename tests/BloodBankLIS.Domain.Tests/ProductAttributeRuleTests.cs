using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Domain.Tests;

/// <summary>A new product attribute needs a code with no spaces, a name, and a code not already used (loop 3 tick 185).</summary>
public class ProductAttributeRuleTests
{
    // TEST-BB-1519: a code with no spaces and a name pass; a blank or spaced code, a blank name, or a code already in the
    // catalog (case ignored) is refused with its own code.
    [Theory]
    [InlineData("HBSNEG", "HbS Negative", null)]
    [InlineData("", "HbS Negative", ProductAttributeRule.CodeRequired)]
    [InlineData("HBS NEG", "HbS Negative", ProductAttributeRule.CodeRequired)]
    [InlineData("HBSNEG", "  ", ProductAttributeRule.NameRequired)]
    [InlineData("irrad", "Irradiated again", ProductAttributeRule.Duplicate)]
    public void Validate_ChecksCodeNameAndDuplicates(string code, string name, string? expected)
    {
        var result = ProductAttributeRule.Validate(code, name, ["IRRAD", "LR"]);
        Assert.Equal(expected, result?.Code);
    }
}
