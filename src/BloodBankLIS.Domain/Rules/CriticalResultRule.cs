using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Domain.Rules;

/// <summary>Which results the facility wants called (OCD-043), and what a call must record.</summary>
public static class CriticalResultRule
{
    /// <summary>True when the interpretation or value of a result is the listed text.</summary>
    public static bool TextMatches(string? listed, string? value, string? interpretation)
    {
        if (string.IsNullOrWhiteSpace(listed)) return false;
        var wanted = listed.Trim();
        var shown = ResultInterpretation.Resolve(interpretation, value);
        return new[] { shown, interpretation, value }
            .Where(text => !string.IsNullOrWhiteSpace(text))
            .SelectMany(text => text!.Split(';', StringSplitOptions.TrimEntries))
            .Any(text => string.Equals(text, wanted, StringComparison.OrdinalIgnoreCase));
    }

    public static string? DefinitionProblem(CriticalResultDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(definition.Name)) return "Enter a name.";
        if (definition.Kind != CriticalRuleKind.ResultEquals) return null;
        if (string.IsNullOrWhiteSpace(definition.TestCode)) return "Choose a test.";
        return string.IsNullOrWhiteSpace(definition.ResultText) ? "Enter the result to look for." : null;
    }

    public static string? NoticeProblem(CriticalNoticeOutcome outcome, string? person, bool readBack, string? comment) => outcome switch
    {
        CriticalNoticeOutcome.Notified when string.IsNullOrWhiteSpace(person) => "Enter who was told.",
        CriticalNoticeOutcome.Notified when !readBack => "Confirm that the person read the result back.",
        CriticalNoticeOutcome.AttemptFailed when string.IsNullOrWhiteSpace(comment) => "Enter what was tried.",
        CriticalNoticeOutcome.NotRequired when string.IsNullOrWhiteSpace(comment) => "Enter why a call is not needed.",
        _ => null
    };

    public static bool Closes(CriticalNoticeOutcome outcome) => outcome != CriticalNoticeOutcome.AttemptFailed;
}
