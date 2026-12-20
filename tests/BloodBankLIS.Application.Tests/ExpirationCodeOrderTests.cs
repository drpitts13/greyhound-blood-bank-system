using BloodBankLIS.Application.Admin;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Application.Tests;

/// <summary>Expiration codes list by length of time, not as text (end-user testing loop 3 tick 157).</summary>
public class ExpirationCodeOrderTests
{
    private static ExpirationModificationCodeDto Code(string code, int amount, ExpirationOffsetUnit unit, ExpirationRelativeTo relativeTo) =>
        new(0, code, amount, unit, relativeTo, null, 1, true);

    // TEST-BB-1505: codes from modification come first, shortest first (4H, 6H, 24H, 5D, 14D, 28D), then codes from
    // collection (42D, 365D, 3650D); sorted as text they read 14D, 24H, 28D, 3650D, 365D, 42D, 4H ...
    [Fact]
    public void InTimeOrder_ShortestFirst_ModificationBeforeCollection()
    {
        var m = ExpirationRelativeTo.ModificationDateTime;
        var c = ExpirationRelativeTo.CollectionDateTime;
        var h = ExpirationOffsetUnit.Hours;
        var d = ExpirationOffsetUnit.Days;
        var codes = new[]
        {
            Code("14D", 14, d, m), Code("24H", 24, h, m), Code("28D", 28, d, m), Code("3650D", 3650, d, c), Code("365D", 365, d, c),
            Code("42D", 42, d, c), Code("4H", 4, h, m), Code("5D", 5, d, m), Code("6H", 6, h, m)
        };

        Assert.Equal(["4H", "6H", "24H", "5D", "14D", "28D", "42D", "365D", "3650D"],
            ExpirationModificationCodeDto.InTimeOrder(codes).Select(x => x.Code));
    }
}
