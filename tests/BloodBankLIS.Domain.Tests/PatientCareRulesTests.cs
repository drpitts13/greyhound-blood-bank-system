using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using Xunit;

namespace BloodBankLIS.Domain.Tests;

public sealed class PatientCareRulesTests
{
    private static readonly DateOnly Today = new(2026, 6, 1);
    private static readonly DateTime Noon = new(2026, 6, 1, 17, 0, 0, DateTimeKind.Utc);

    private static TransfusionConsent Record(ConsentKind kind, string components = "", DateOnly? lastDay = null, DateTime? ended = null) =>
        new() { Kind = kind, Components = components, SignedUtc = Noon, LastDay = lastDay, EndedUtc = ended };

    [Fact]
    public void Consent_RefusalAlwaysShows_AndMissingShowsOnlyWhenTheFacilityWantsIt()
    {
        Assert.Equal(ConsentRule.Missing, ConsentRule.Notice([], ComponentClass.Plasma, true, Today));
        Assert.Null(ConsentRule.Notice([], ComponentClass.Plasma, false, Today));
        Assert.Null(ConsentRule.Notice([Record(ConsentKind.Consent)], ComponentClass.Plasma, true, Today));
        Assert.StartsWith("The patient refused blood products", ConsentRule.Notice([Record(ConsentKind.Consent), Record(ConsentKind.Refusal)], ComponentClass.Plasma, false, Today));
    }

    [Fact]
    public void Consent_CoversOnlyItsProductsAndDays()
    {
        var platelets = Record(ConsentKind.Refusal, "Platelets");
        Assert.Null(ConsentRule.Notice([platelets], ComponentClass.RedBloodCells, false, Today));
        Assert.Contains("platelets", ConsentRule.Notice([platelets], ComponentClass.Platelets, false, Today));
        Assert.Null(ConsentRule.Notice([Record(ConsentKind.Consent, lastDay: Today)], null, true, Today));
        Assert.Equal(ConsentRule.Missing, ConsentRule.Notice([Record(ConsentKind.Consent, lastDay: Today.AddDays(-1))], null, true, Today));
        Assert.Equal(ConsentRule.Missing, ConsentRule.Notice([Record(ConsentKind.Consent, ended: Noon)], null, true, Today));
        Assert.True(ConsentRule.Overlap("", "Plasma"));
        Assert.False(ConsentRule.Overlap("RedBloodCells", "Plasma"));
    }

    [Theory]
    [InlineData(10, 40, 1.8, 3.0, 18000)]
    [InlineData(20, 15, 2.0, 4.0, -2500)]
    public void Cci_IsTheRiseTimesSurfaceOverPlateletsGiven(decimal before, decimal after, decimal bsa, decimal given, decimal expected) =>
        Assert.Equal(expected, PlateletResponseRule.Cci(before, after, bsa, given));

    [Fact]
    public void Platelets_AreMarkedPoorOnlyByAFacilityCutoff()
    {
        Assert.Null(PlateletResponseRule.IsPoor(100, true, 0, 5000));
        Assert.True(PlateletResponseRule.IsPoor(100, false, 0, 5000));
        Assert.False(PlateletResponseRule.IsPoor(5000, false, 0, 5000));
        Assert.True(PlateletResponseRule.IsEarly(Noon, Noon.AddMinutes(60), 60));
        Assert.False(PlateletResponseRule.IsEarly(Noon, Noon.AddMinutes(61), 60));
        Assert.Null(PlateletResponseRule.Problem(10, 40, 1.8m, 3, Noon, Noon.AddHours(1), Noon.AddHours(2)));
        Assert.NotNull(PlateletResponseRule.Problem(10, 40, 1.8m, 0, Noon, Noon.AddHours(1), Noon.AddHours(2)));
        Assert.NotNull(PlateletResponseRule.Problem(10, 40, 1.8m, 3, Noon, Noon.AddHours(-1), Noon.AddHours(2)));
        Assert.Equal("0", FacilityPolicyCatalog.Find(FacilityPolicyKeys.PlateletEarlyCutoff)!.DefaultValue);
        Assert.Equal("0", FacilityPolicyCatalog.Find(FacilityPolicyKeys.PlateletLaterCutoff)!.DefaultValue);
    }

    [Fact]
    public void LabCodes_ReadNamesAndIgnoreBlanks()
    {
        var codes = LabValueRule.Parse(" HGB = Hemoglobin, PLT,, =x, hgb=Twice ");
        Assert.Equal(2, codes.Count);
        Assert.Equal("Hemoglobin", codes["hgb"]);
        Assert.Equal("PLT", codes["PLT"]);
        Assert.Empty(LabValueRule.Parse(null));
        Assert.True(LabValueRule.TryValue(" 7.4 ", out var value));
        Assert.Equal(7.4m, value);
        Assert.False(LabValueRule.TryValue("<5", out _));
    }

    [Theory]
    [InlineData("hemolyzed, moderate", "Hemolyzed")]
    [InlineData("Not labeled", "Not labeled")]
    [InlineData("Dropped on the floor", "Other")]
    [InlineData(null, "Other")]
    public void RejectionReasons_AreCountedUnderTheOfferedOnes(string? text, string expected) => Assert.Equal(expected, SpecimenRejectionRule.CountAs(text));
}
