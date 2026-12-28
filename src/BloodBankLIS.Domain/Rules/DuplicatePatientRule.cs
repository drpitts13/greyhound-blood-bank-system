using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// Finds records that may be the same person, with the reason in words. It is a prompt to look:
/// it never merges, and a person decides from the full record.
/// </summary>
public static class DuplicatePatientRule
{
    public readonly record struct Person(long Id, string LastName, string FirstName, DateOnly DateOfBirth, Sex Sex);

    /// <summary>Why two records look alike, or null when they do not.</summary>
    public static string? Compare(Person a, Person b)
    {
        if (a.Id == b.Id || (a.Sex != b.Sex && a.Sex != Sex.Unknown && b.Sex != Sex.Unknown))
        {
            return null;
        }

        var (lastA, firstA, lastB, firstB) = (Normalize(a.LastName), Normalize(a.FirstName), Normalize(b.LastName), Normalize(b.FirstName));
        if (lastA.Length == 0 || lastB.Length == 0 || firstA.Length == 0 || firstB.Length == 0)
        {
            return null;
        }

        var sameName = lastA == lastB && firstA == firstB;
        if (a.DateOfBirth == b.DateOfBirth)
        {
            if (sameName) return PossibleDuplicatePatientRule.SameNameAndBirthday;
            if (lastA == firstB && firstA == lastB) return "Same date of birth, first and last names are swapped";
            if (lastA == lastB && (firstA[0] == firstB[0] || Similar(firstA, firstB))) return "Same last name and date of birth, first names are similar";
            if (firstA == firstB && Similar(lastA, lastB)) return "Same first name and date of birth, last names are similar";
            if (firstA == firstB && a.Sex == b.Sex && a.Sex != Sex.Unknown) return "Same first name, sex, and date of birth, last names differ, as after a name change";
            return null;
        }

        if (!sameName) return null;
        if (DayAndMonthSwapped(a.DateOfBirth, b.DateOfBirth)) return "Same name, day and month of birth are swapped";
        return OneDigitApart(a.DateOfBirth, b.DateOfBirth) ? "Same name, dates of birth differ by one digit" : null;
    }

    /// <summary>
    /// Compares only records that share a date of birth or a name, so the work stays close to
    /// linear in the number of patients.
    /// </summary>
    public static IReadOnlyList<(Person First, Person Second, string Reason)> Find(IEnumerable<Person> people)
    {
        var all = people.ToList();
        var found = new Dictionary<(long, long), (Person, Person, string)>();
        var groups = all.GroupBy(p => p.DateOfBirth).Select(g => g.ToList())
            .Concat(all.GroupBy(p => (Normalize(p.LastName), Normalize(p.FirstName))).Select(g => g.ToList()));
        foreach (var group in groups)
        {
            for (var i = 0; i < group.Count; i++)
            {
                for (var j = i + 1; j < group.Count; j++)
                {
                    var (x, y) = group[i].Id < group[j].Id ? (group[i], group[j]) : (group[j], group[i]);
                    if (!found.ContainsKey((x.Id, y.Id)) && Compare(x, y) is { } reason)
                    {
                        found[(x.Id, y.Id)] = (x, y, reason);
                    }
                }
            }
        }

        return found.Values.OrderBy(f => f.Item1.LastName, StringComparer.OrdinalIgnoreCase).ThenBy(f => f.Item1.Id).ToList();
    }

    private static string Normalize(string? name) =>
        string.Concat((name ?? string.Empty).Where(char.IsLetter)).ToUpperInvariant();

    private static bool Similar(string a, string b)
    {
        var (shorter, longer) = a.Length <= b.Length ? (a, b) : (b, a);
        return (shorter.Length >= 3 && longer.StartsWith(shorter, StringComparison.Ordinal))
            || (shorter.Length >= 4 && OneEditApart(shorter, longer));
    }

    /// <summary>One letter changed, added, missing, or two neighbors swapped.</summary>
    private static bool OneEditApart(string shorter, string longer)
    {
        if (longer.Length - shorter.Length > 1) return false;
        var i = 0;
        while (i < shorter.Length && shorter[i] == longer[i]) i++;
        if (i == shorter.Length) return true;
        if (longer.Length > shorter.Length) return shorter[i..] == longer[(i + 1)..];
        if (shorter[(i + 1)..] == longer[(i + 1)..]) return true;
        return i + 1 < shorter.Length
            && shorter[i] == longer[i + 1] && shorter[i + 1] == longer[i]
            && shorter[(i + 2)..] == longer[(i + 2)..];
    }

    private static bool DayAndMonthSwapped(DateOnly a, DateOnly b) =>
        a.Year == b.Year && a.Month == b.Day && a.Day == b.Month;

    private static bool OneDigitApart(DateOnly a, DateOnly b)
    {
        var (x, y) = (a.ToString("yyyyMMdd"), b.ToString("yyyyMMdd"));
        return x.Zip(y).Count(p => p.First != p.Second) == 1;
    }
}
