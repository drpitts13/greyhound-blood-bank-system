using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Domain.Tests;

public class IsbtFrozenStorageRuleTests
{
    // TEST-BB-1436: the auto-thaw picker offers only plasma codes that may be stored frozen; a code named thawed or
    // liquid, or stating an above-zero storage range, is left out; a code stating no storage stays offered.
    [Theory]
    [InlineData("FRESH FROZEN PLASMA|CPD/XX/<=-18C", true)]
    [InlineData("PLASMA|CPD/XX/<=-18C|Frozen within 24 hours", true)]
    [InlineData("PLASMA|CPD/XX/<=-25C", true)]
    [InlineData("THAWED PLASMA|CPD/XX/1-6C", false)]
    [InlineData("LIQUID PLASMA|CPD/XX/1-6C", false)]
    [InlineData("PLASMA|CPD/XX/1-6C", false)]
    [InlineData("PLASMA|None/XX/20-24C", false)]
    [InlineData("Plasma", true)]
    [InlineData(null, true)]
    public void MayBeFrozen_ReadsTheStatedStorage(string? description, bool expected) =>
        Assert.Equal(expected, IsbtFrozenStorageRule.MayBeFrozen(description));
}
