using BloodBankLIS.Web.Components.Pages.Admin;

namespace BloodBankLIS.Help.Tests;

/// <summary>Auto thaw products offers frozen cryoprecipitate codes as well as frozen plasma (end-user testing loop 3 tick 195).</summary>
public class AutoThawCryoCodesTests
{
    // TEST-BB-1524: plasma and cryoprecipitate are offered; red cells, platelets and other classes are not.
    [Theory]
    [InlineData("Plasma", true)]
    [InlineData("Cryoprecipitate", true)]
    [InlineData("cryoprecipitate", true)]
    [InlineData("RedBloodCells", false)]
    [InlineData("Platelets", false)]
    [InlineData(null, false)]
    public void ThawableClasses_ArePlasmaAndCryo(string? componentClass, bool offered) =>
        Assert.Equal(offered, AdminAutoThawProducts.IsThawableClass(componentClass));
}
