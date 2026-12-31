using BloodBankLIS.Domain.Rules;
using Xunit;

namespace BloodBankLIS.Domain.Tests;

public class AlertAreaTests
{
    [Fact]
    public void OnlySystemAlerts_FallUnderSystem()
    {
        var sources = typeof(AlertRule).GetFields().Where(f => f is { IsLiteral: true } && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue()!)
            .Where(s => AlertRule.HelpName(s) is not null);
        // A new kind of alert must be given its area.
        Assert.Equal(
            new[] { AlertRule.BackupFailed, AlertRule.BackupOverdue, AlertRule.ReportFailed, AlertRule.InterfaceStopped, AlertRule.AuditChainBroken,
                AlertRule.ChangeWaiting, AlertRule.AccessReviewDue, AlertRule.AccessKeyEnding, AlertRule.RestoreTestFailed }.Order(),
            sources.Where(s => AlertRule.Area(s) == "System").Order());
    }
}
