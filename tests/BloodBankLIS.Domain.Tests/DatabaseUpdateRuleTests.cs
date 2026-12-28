using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Domain.Tests;

public class DatabaseUpdateRuleTests
{
    [Fact]
    public void Update_MayAddRowsAndTables_ButNeverLoseAny()
    {
        var before = new Dictionary<string, long> { ["Patients"] = 10, ["Orders"] = 5, ["Old"] = 2, ["Empty"] = 0 };
        Assert.Empty(DatabaseUpdateRule.Losses(before, new Dictionary<string, long> { ["Patients"] = 10, ["Orders"] = 6, ["Old"] = 2, ["New"] = 1 }));
        Assert.Equal(["Old had 2 rows and is gone.", "Patients had 10 rows and now has 9."], DatabaseUpdateRule.Losses(before, new Dictionary<string, long> { ["Patients"] = 9, ["Orders"] = 5 }));
    }

    [Fact]
    public void Database_UsedWithNewerSoftware_IsRecognized()
    {
        Assert.Equal(["C"], DatabaseUpdateRule.Unknown(["A", "B", "C"], ["A", "B"]));
        Assert.Empty(DatabaseUpdateRule.Unknown(["A"], ["A", "B"]));
    }
}
