using System.Globalization;
using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

/// <summary>What to tell staff about consent. A notice never blocks an allocation or an issue.</summary>
public static class ConsentRule
{
    public const string Missing = "No transfusion consent on file.";

    public static bool IsActive(TransfusionConsent c, DateOnly today) =>
        c.EndedUtc is null && (c.LastDay is null || c.LastDay >= today);

    public static bool Covers(TransfusionConsent c, ComponentClass? component) =>
        c.Components.Length == 0 || component is null
        || c.Components.Split(',').Contains(component.Value.ToString(), StringComparer.Ordinal);

    /// <summary>True when the two records speak about at least one product in common.</summary>
    public static bool Overlap(string a, string b) =>
        a.Length == 0 || b.Length == 0 || a.Split(',').Intersect(b.Split(','), StringComparer.Ordinal).Any();

    /// <summary>A refusal always shows. A missing consent shows only when the facility wants it to.</summary>
    public static string? Notice(IEnumerable<TransfusionConsent> records, ComponentClass? component, bool warnWhenMissing, DateOnly today)
    {
        var active = records.Where(r => IsActive(r, today) && Covers(r, component)).ToList();
        var refusal = active.Where(r => r.Kind == ConsentKind.Refusal).OrderByDescending(r => r.SignedUtc).FirstOrDefault();
        if (refusal is not null)
        {
            var what = refusal.Components.Length == 0 ? "blood products" : ComponentNames(refusal.Components);
            return $"The patient refused {what} on {refusal.SignedUtc.FacilityDay()}{(refusal.Comment is null ? "." : $": {refusal.Comment}")}";
        }

        return warnWhenMissing && active.Count == 0 ? Missing : null;
    }

    public static string ComponentNames(string components) =>
        components.Length == 0 ? "All blood products" : string.Join(", ", components.Split(',').Select(Name));

    public static string Name(string component) => component switch
    {
        nameof(ComponentClass.RedBloodCells) => "red cells",
        nameof(ComponentClass.WholeBlood) => "whole blood",
        _ => component.ToLowerInvariant()
    };
}

/// <summary>
/// Corrected count increment. The arithmetic is standard; whether a value is poor is
/// decided only by cutoffs the facility enters. Zero means no cutoff.
/// </summary>
public static class PlateletResponseRule
{
    /// <summary>CCI = rise per microliter x body surface area / platelets given in units of 10^11.</summary>
    public static decimal Cci(decimal before, decimal after, decimal bodySurfaceArea, decimal plateletsGiven) =>
        Math.Round((after - before) * 1000m * bodySurfaceArea / plateletsGiven, 0, MidpointRounding.AwayFromZero);

    public static bool IsEarly(DateTime transfusedUtc, DateTime countUtc, int earlyMinutes) =>
        countUtc - transfusedUtc <= TimeSpan.FromMinutes(earlyMinutes);

    /// <summary>Null when the facility has entered no cutoff for that count.</summary>
    public static bool? IsPoor(decimal cci, bool early, int earlyCutoff, int laterCutoff)
    {
        var cutoff = early ? earlyCutoff : laterCutoff;
        return cutoff <= 0 ? null : cci < cutoff;
    }

    public static string? Problem(decimal before, decimal after, decimal bodySurfaceArea, decimal plateletsGiven, DateTime transfusedUtc, DateTime afterUtc, DateTime nowUtc)
    {
        if (before < 0 || after < 0 || before > 5000 || after > 5000) return "Enter both counts in units of 10⁹/L.";
        if (bodySurfaceArea is < 0.1m or > 4m) return "Enter a body surface area between 0.1 and 4 m².";
        if (plateletsGiven is <= 0m or > 50m) return "Enter the platelets given in units of 10¹¹.";
        if (afterUtc < transfusedUtc) return "The count after must be taken after the transfusion.";
        return afterUtc > nowUtc.AddMinutes(5) ? "The count after cannot be in the future." : null;
    }
}

/// <summary>Which codes from another laboratory are kept for display beside orders.</summary>
public static class LabValueRule
{
    public const string DefaultCodes = "HGB=Hemoglobin, HCT=Hematocrit, PLT=Platelet count, INR=INR, FIB=Fibrinogen";

    /// <summary>Reads "HGB=Hemoglobin, PLT=Platelet count". A code with no name uses the code as its name.</summary>
    public static IReadOnlyDictionary<string, string> Parse(string? text)
    {
        var codes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in (text ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = part.Split('=', 2, StringSplitOptions.TrimEntries);
            if (pair[0].Length > 0) codes.TryAdd(pair[0], pair.Length == 2 && pair[1].Length > 0 ? pair[1] : pair[0]);
        }

        return codes;
    }

    public static bool TryValue(string? text, out decimal value) =>
        decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out value);
}

/// <summary>Reasons offered when rejecting a specimen, and how free text is counted.</summary>
public static class SpecimenRejectionRule
{
    public const string Other = "Other";

    public static readonly IReadOnlyList<string> Reasons =
    [
        "Not labeled", "Label incomplete or wrong", "Identity does not match", "Hemolyzed", "Too little volume",
        "Wrong tube", "Too old", "Damaged or leaking", "Collected from an IV line", "Duplicate, not needed"
    ];

    public static string CountAs(string? reason) =>
        Reasons.FirstOrDefault(r => reason?.Trim().StartsWith(r, StringComparison.OrdinalIgnoreCase) == true) ?? Other;
}
