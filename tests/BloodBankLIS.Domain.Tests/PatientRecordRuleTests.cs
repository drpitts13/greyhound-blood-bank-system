using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Reporting;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;
using Xunit;

namespace BloodBankLIS.Domain.Tests;

public class PatientRecordRuleTests
{
    private static readonly AboRh ONeg = new(AboGroup.O, RhType.Negative);
    private static readonly AboRh OPos = new(AboGroup.O, RhType.Positive);
    private static readonly AboRh APos = new(AboGroup.A, RhType.Positive);
    private static readonly AboRh BPos = new(AboGroup.B, RhType.Positive);

    [Theory]
    [InlineData(TransplantPhase.BeforeTransplant, false)] // recipient O: A red cells do not suit
    [InlineData(TransplantPhase.Transition, false)] // must suit both O and A
    [InlineData(TransplantPhase.DonorEstablished, true)]
    public void Transplant_A_red_cells_for_an_O_recipient_with_an_A_donor(TransplantPhase phase, bool suits)
    {
        var results = TransplantPhaseRule.Evaluate([new(OPos, APos, phase)], APos, ComponentClass.RedBloodCells);

        Assert.Equal(suits, results.All(r => r.Severity == RuleSeverity.Pass));
        Assert.DoesNotContain(results, r => r.Severity == RuleSeverity.HardStop);
    }

    [Fact]
    public void Transplant_transition_plasma_must_suit_both_types()
    {
        TransplantPhaseRule.Transplant t = new(OPos, APos, TransplantPhase.Transition);

        Assert.Contains(TransplantPhaseRule.Evaluate([t], OPos, ComponentClass.Plasma), r => r.Severity == RuleSeverity.Warning && r.Message.Contains("donor"));
        Assert.All(TransplantPhaseRule.Evaluate([t], APos, ComponentClass.Plasma), r => Assert.Equal(RuleSeverity.Pass, r.Severity));
        Assert.All(TransplantPhaseRule.Evaluate([t], ONeg, ComponentClass.RedBloodCells), r => Assert.Equal(RuleSeverity.Pass, r.Severity));
    }

    [Theory]
    [InlineData("Smith", "Ann", "1980-01-02", "SMITH", "Ann", "1980-01-02", true)]
    [InlineData("Smith", "Ann", "1980-01-02", "Ann", "Smith", "1980-01-02", true)]
    [InlineData("O'Neil", "Kathryn", "1980-01-02", "ONeil", "Katheryn", "1980-01-02", true)]
    [InlineData("Smith", "Ann", "1980-01-02", "Jones", "Ann", "1980-01-02", true)]
    [InlineData("Smith", "Ann", "1980-01-02", "Smith", "Ann", "1980-02-01", true)]
    [InlineData("Smith", "Ann", "1980-01-02", "Smith", "Ann", "1990-01-02", true)]
    [InlineData("Smith", "Ann", "1980-01-02", "Smith", "Ann", "1955-11-30", false)]
    [InlineData("Smith", "Ann", "1980-01-02", "Smith", "Beth", "1980-01-02", false)]
    [InlineData("Smith", "Ann", "1980-01-02", "Garcia", "Luz", "1980-01-02", false)]
    public void Duplicate_pairs(string last1, string first1, string dob1, string last2, string first2, string dob2, bool alike)
    {
        var found = DuplicatePatientRule.Find([Person(2, last2, first2, dob2), Person(1, last1, first1, dob1)]);

        Assert.Equal(alike ? 1 : 0, found.Count);
        if (alike) Assert.Equal((1L, 2L), (found[0].First.Id, found[0].Second.Id));
    }

    [Fact]
    public void Duplicate_known_different_sex_is_not_a_pair() =>
        Assert.Null(DuplicatePatientRule.Compare(Person(1, "Smith", "Pat", "1980-01-02"), Person(2, "Smith", "Pat", "1980-01-02") with { Sex = Sex.Male }));

    private static DuplicatePatientRule.Person Person(long id, string last, string first, string dob) =>
        new(id, last, first, DateOnly.Parse(dob), Sex.Female);

    [Theory]
    [InlineData("A Pos", "A+")]
    [InlineData("O-", "O-")]
    [InlineData("ab negative", "AB-")]
    public void Import_reads_full_types(string text, string expected)
    {
        Assert.True(HistoricalImportRule.TryAboRh(text, out var type));
        Assert.Equal(expected, type.ToString());
    }

    [Theory]
    [InlineData("A")]
    [InlineData("Pos")]
    [InlineData("A1 Pos")]
    [InlineData("0+")]
    [InlineData("")]
    public void Import_refuses_partial_types(string text) => Assert.False(HistoricalImportRule.TryAboRh(text, out _));

    [Fact]
    public void Import_list_keeps_antibodies_that_differ_only_by_case() =>
        Assert.Equal(["anti-C", "anti-c"], HistoricalImportRule.SplitList("anti-C; anti-c;anti-C"));

    [Fact]
    public void Csv_reads_quotes_commas_and_line_breaks()
    {
        var rows = CsvReader.Parse("\uFEFFa,b\r\n\"x, \"\"y\"\"\",\"two\nlines\"\r\n\r\nlast,\n");

        Assert.Equal(3, rows.Count);
        Assert.Equal(["a", "b"], rows[0]);
        Assert.Equal(["x, \"y\"", "two\nlines"], rows[1]);
        Assert.Equal(["last", ""], rows[2]);
    }
}
