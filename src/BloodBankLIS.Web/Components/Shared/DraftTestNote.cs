using BloodBankLIS.Application.Admin;
using BloodBankLIS.Application.Reference;

namespace BloodBankLIS.Web.Components.Shared;

/// <summary>
/// Loop 3 ticks 160-161: builder pickers (grouper members, reflex trigger and reflex test) offer active tests only.
/// This names the draft tests left out, so the admin knows to activate them on Tests.
/// </summary>
public static class DraftTestNote
{
    /// <summary>Codes of draft tests not among the offered tests, in code order.</summary>
    public static List<string> LeftOut(IEnumerable<TestDefinitionListItemDto> offered, IEnumerable<TestDefinitionDto> adminTests)
    {
        var shown = offered.Select(t => t.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return adminTests.Where(t => t.IsDraft && !shown.Contains(t.Code))
            .Select(t => t.Code).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>The note's words before the Tests link, or null when no draft is left out.</summary>
    public static string? Text(IReadOnlyList<string> draftCodes) => draftCodes.Count switch
    {
        0 => null,
        1 => $"{draftCodes[0]} is a draft, so it is not listed. Activate it on",
        _ => $"{draftCodes.Count} draft tests are not listed ({string.Join(", ", draftCodes)}). Activate them on"
    };
}
