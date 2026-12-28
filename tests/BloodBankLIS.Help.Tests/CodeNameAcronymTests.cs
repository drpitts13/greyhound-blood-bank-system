using BloodBankLIS.Web.Services;

namespace BloodBankLIS.Help.Tests;

/// <summary>Code names in words keep QC, RhIG, Rh and RhD as written (end-user testing loop 3 tick 128: the Audit Trail type filter).</summary>
public class CodeNameAcronymTests
{
    // TEST-BB-1480: entity and enum names read with their blood bank spelling; ABO/Rh still reads as one term.
    [Theory]
    [InlineData("ReagentDailyQc", "Reagent daily QC")]
    [InlineData("RhigEvaluation", "RhIG evaluation")]
    [InlineData("ProductRhCompatibility", "Product Rh compatibility")]
    [InlineData("IsbtAboRhdCode", "ISBT ABO RhD code")]
    [InlineData("AboRh", "ABO/Rh")]
    [InlineData("AboRhRetype", "ABO/Rh retype")]
    public void CodeNameText_KeepsBloodBankSpelling(string name, string expected) =>
        Assert.Equal(expected, Ui.CodeNameText(name));
}
