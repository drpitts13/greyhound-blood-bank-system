using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.Reference;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages;

namespace BloodBankLIS.Help.Tests;

/// <summary>Modify Products shows a unit's ISBT code as the inventory list does (end-user testing loop 3 tick 114).</summary>
public class ModifyUnitIsbtCodeTests
{
    private static readonly List<ProductTypeDto> Products =
        [new(5, "FFP", "Fresh Frozen Plasma", ComponentClass.Plasma, null, false, true, "E0701")];

    private static BloodUnitDto Unit(string? labelCode) => new(
        1, "W0001230001008", null, null, labelCode, null, null, null, null, null, null, false,
        5, AboGroup.A, RhType.Positive, "A+", DateTime.UtcNow.AddDays(30), UnitStatus.Available, null,
        ComponentEntrySource.Manual, DateTime.UtcNow, "TEST");

    // TEST-BB-1467: a unit with no label product code shows its product's ISBT code (E0701), and a unit with a label
    // code shows its own; neither shows "—" when a code is known.
    [Fact]
    public void UnitIsbtCode_FallsBackToTheProduct()
    {
        Assert.Equal("E0701", Modifications.UnitIsbtCode(Unit(null), Products));
        Assert.Equal("E0712", Modifications.UnitIsbtCode(Unit("E0712"), Products));
        Assert.Null(Modifications.UnitIsbtCode(Unit(null), []));
    }
}
