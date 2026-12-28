using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// What a planned case still needs (OCD-044): an accepted specimen that is still in date at the
/// case time, a verified antibody screen on that specimen, and the requested units allocated.
/// </summary>
public static class SurgicalReadinessRule
{
    public sealed record SpecimenFacts(long Id, string AccessionNumber, SpecimenStatus Status, DateTime? ExpiresUtc, bool ScreenVerified);

    public sealed record Readiness(IReadOnlyList<string> Missing, SpecimenFacts? Specimen)
    {
        public bool IsReady => Missing.Count == 0;
    }

    public static Readiness Evaluate(DateTime caseUtc, IEnumerable<SpecimenFacts> specimens, int allocated, int requested)
    {
        var accepted = specimens.Where(s => s.Status == SpecimenStatus.Accepted).ToList();
        var covering = accepted
            .Where(s => s.ExpiresUtc is DateTime expires && expires >= caseUtc)
            .OrderByDescending(s => s.ScreenVerified)
            .ThenByDescending(s => s.ExpiresUtc)
            .FirstOrDefault();
        var missing = new List<string>();
        if (covering is null)
        {
            var latest = accepted.Where(s => s.ExpiresUtc is not null).OrderByDescending(s => s.ExpiresUtc).FirstOrDefault();
            missing.Add(latest is null
                ? "No accepted specimen"
                : $"Specimen {latest.AccessionNumber} expires {latest.ExpiresUtc:yyyy-MM-dd HH:mm} UTC, before the case");
            missing.Add("Antibody screen on a specimen that covers the case");
        }
        else if (!covering.ScreenVerified)
        {
            missing.Add($"Antibody screen not verified on {covering.AccessionNumber}");
        }

        if (allocated < requested)
        {
            missing.Add($"{allocated} of {requested} units allocated");
        }

        return new(missing, covering);
    }
}
