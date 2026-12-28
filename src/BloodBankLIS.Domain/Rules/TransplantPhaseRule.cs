using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// Warns when a product does not suit the type or types a transplant patient's phase calls for.
/// It only adds warnings: the normal ABO/Rh hard stops against the current type always apply.
/// REQUIRES REGULATORY / SME VERIFICATION (OCD-096).
/// </summary>
public static class TransplantPhaseRule
{
    public const string Code = "ISS-TRANSPLANT-PHASE";

    public readonly record struct Transplant(AboRh Recipient, AboRh Donor, TransplantPhase Phase);

    /// <summary>The types a product must suit in this phase.</summary>
    public static IReadOnlyList<(string Label, AboRh Type)> TypesToMatch(Transplant transplant) => transplant.Phase switch
    {
        TransplantPhase.BeforeTransplant => [("recipient", transplant.Recipient)],
        TransplantPhase.DonorEstablished => [("donor", transplant.Donor)],
        _ => transplant.Recipient == transplant.Donor
            ? [("recipient and donor", transplant.Recipient)]
            : [("recipient", transplant.Recipient), ("donor", transplant.Donor)]
    };

    public static IReadOnlyList<RuleResult> Evaluate(
        IEnumerable<Transplant> transplants, AboRh unit, ComponentClass componentClass, IReadOnlyList<PoolComponent>? components = null)
    {
        ArgumentNullException.ThrowIfNull(transplants);
        var results = new List<RuleResult>();
        foreach (var transplant in transplants)
        {
            foreach (var (label, type) in TypesToMatch(transplant))
            {
                var problems = AboCompatibilityRule.EvaluateUnit(type, unit, components, componentClass)
                    .Where(r => r.Severity != RuleSeverity.Pass)
                    .ToList();
                if (problems.Count > 0)
                {
                    results.Add(RuleResult.Warning(
                        Code,
                        $"Transplant patient, phase \"{Label(transplant.Phase)}\": unit {unit} does not suit the {label} type {type}."));
                }
            }
        }

        return results.Count == 0 ? [RuleResult.Pass(Code)] : results;
    }

    public static string Label(TransplantPhase phase) => phase switch
    {
        TransplantPhase.BeforeTransplant => "Before transplant",
        TransplantPhase.Transition => "Transition",
        TransplantPhase.DonorEstablished => "Donor type established",
        _ => phase.ToString()
    };
}
