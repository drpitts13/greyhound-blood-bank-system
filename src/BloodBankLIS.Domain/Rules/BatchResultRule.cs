using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

/// <summary>Which tests can be entered for many specimens on one screen.</summary>
public static class BatchResultRule
{
    public const int MostRows = 100;

    /// <summary>Null when the test fits the batch grid; otherwise why it has to be entered one at a time.</summary>
    public static string? NotInBatchReason(ResultValueType type, bool contributesToUnit, BloodAttributeKind? attributeScope) => type switch
    {
        ResultValueType.AboRh => "ABO/Rh is entered one specimen at a time.",
        ResultValueType.Crossmatch or ResultValueType.ComplexCrossmatch => "A crossmatch needs a unit, so it is entered one at a time.",
        ResultValueType.BloodAttribute => "Antigen typing is entered one specimen at a time.",
        _ when contributesToUnit => "Unit testing is entered one unit at a time.",
        _ when attributeScope is not null => "Antibody and antigen results are entered one specimen at a time.",
        _ => null
    };
}
