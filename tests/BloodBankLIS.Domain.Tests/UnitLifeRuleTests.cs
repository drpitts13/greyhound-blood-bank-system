using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Domain.Tests;

public class UnitLifeRuleTests
{
    [Fact]
    public void EveryStatus_HasAPlace_AndOnlyAFinishedUnitHasNothingNext()
    {
        foreach (var status in Enum.GetValues<UnitStatus>())
        {
            var place = UnitLifeRule.For(status);
            Assert.Equal(place.Ended, place.Next is null);
            if (place.Step is int step) Assert.InRange(step, 0, UnitLifeRule.Steps.Count - 1);
        }
    }

    [Theory]
    [InlineData(UnitStatus.Expected, "Expected")]
    [InlineData(UnitStatus.Received, "Received")]
    [InlineData(UnitStatus.Available, "Available")]
    [InlineData(UnitStatus.Crossmatched, "Reserved")]
    [InlineData(UnitStatus.Issued, "Issued")]
    [InlineData(UnitStatus.Transfused, "Transfused")]
    public void TheUsualPath_IsInOrder(UnitStatus status, string step) => Assert.Equal(step, UnitLifeRule.Steps[UnitLifeRule.For(status).Step!.Value]);

    // A unit set aside is never shown as if it were on its way to a patient.
    [Theory]
    [InlineData(UnitStatus.Quarantine)]
    [InlineData(UnitStatus.OnHold)]
    [InlineData(UnitStatus.Missing)]
    [InlineData(UnitStatus.Damaged)]
    [InlineData(UnitStatus.Expired)]
    [InlineData(UnitStatus.Recalled)]
    [InlineData(UnitStatus.Discarded)]
    [InlineData(UnitStatus.ReturnedToSupplier)]
    [InlineData(UnitStatus.ShippedOut)]
    [InlineData(UnitStatus.Modified)]
    public void AUnitSetAside_IsOffThePath(UnitStatus status) => Assert.Null(UnitLifeRule.For(status).Step);
}
