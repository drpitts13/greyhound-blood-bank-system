using System.Globalization;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

public static class ShelfRule
{
    private const string Prefix = "SHELF-";

    /// <summary>The text in the printed barcode. It names the shelf, not its label, so renaming keeps old labels good.</summary>
    public static string Barcode(long id) => Prefix + id.ToString(CultureInfo.InvariantCulture);

    public static long? ReadBarcode(string? text)
    {
        var cleaned = ScanTextRule.Clean(text);
        return cleaned.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) && long.TryParse(cleaned[Prefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
    }
}

public static class UnitOfferRule
{
    /// <summary>Only a unit free in stock can be offered. One held for a patient is not surplus.</summary>
    public static string? OfferProblem(BloodUnit unit, DateTime nowUtc) =>
        unit.Status != UnitStatus.Available ? $"{unit.UnitNumber} is {unit.Status}. Only available units can be offered."
        : unit.ExpiresUtc <= nowUtc ? $"{unit.UnitNumber} has expired."
        : unit.ReservedPatientId is not null ? $"{unit.UnitNumber} is a donation for one patient."
        : null;
}

public static class WeekdayRule
{
    public static bool Has(int mask, DayOfWeek day) => (mask & (1 << (int)day)) != 0;

    public static bool IsDue(StandingOrder order, DateOnly today) => order.IsActive && Has(order.Weekdays, today.DayOfWeek) && order.LastDraftedOn != today;

    public static string Text(int mask) => string.Join(", ", Enum.GetValues<DayOfWeek>().Where(d => Has(mask, d)).Select(d => d.ToString()[..3]));
}

public static class ProductCostRule
{
    /// <summary>The cost in force on a day. A supplier's own cost comes before the cost for any supplier.</summary>
    public static decimal? For(IEnumerable<ProductCost> costs, long productTypeId, long? supplierId, DateOnly on) =>
        costs.Where(c => c.VoidedUtc is null && c.ProductTypeId == productTypeId && c.EffectiveFrom <= on && (c.BloodSupplierId is null || c.BloodSupplierId == supplierId))
            .OrderByDescending(c => c.BloodSupplierId is not null).ThenByDescending(c => c.EffectiveFrom).ThenByDescending(c => c.Id).FirstOrDefault()?.UnitCost;
}

public static class SupplyRule
{
    public static bool IsUsable(SupplyLot lot, DateOnly today) => lot.HoldReason is null && (lot.ExpiresOn is null || lot.ExpiresOn >= today);

    public static bool IsLow(SupplyItem item, int usable) => item.IsActive && item.ReorderPoint > 0 && usable <= item.ReorderPoint;

    public static string? TakeProblem(SupplyLot lot, SupplyMoveKind kind, int quantity, DateOnly today) => kind switch
    {
        SupplyMoveKind.Counted => quantity < 0 || quantity == lot.QuantityOnHand ? "Enter the number counted, if it differs." : null,
        _ when quantity < 1 || quantity > lot.QuantityOnHand => $"Enter 1 to {lot.QuantityOnHand}.",
        SupplyMoveKind.Used when lot.HoldReason is not null => $"This lot is on hold: {lot.HoldReason}",
        SupplyMoveKind.Used when !IsUsable(lot, today) => $"This lot expired on {lot.ExpiresOn:yyyy-MM-dd}.",
        _ => null
    };
}

public static class MonitorFileRule
{
    public static decimal ToCelsius(decimal value, bool fahrenheit) => fahrenheit ? Math.Round((value - 32m) * 5m / 9m, 2) : value;

    /// <summary>Reads a file's time. Day and month order is chosen by the person, because the text alone cannot tell.</summary>
    public static DateTime? ReadTimeUtc(string? text, bool dayFirst, bool isUtc)
    {
        var culture = CultureInfo.GetCultureInfo(dayFirst ? "en-GB" : "en-US");
        if (!DateTimeOffset.TryParse(text, culture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AllowWhiteSpaces, out var read)) return null;
        var hasOffset = text!.TrimEnd().EndsWith('Z') || System.Text.RegularExpressions.Regex.IsMatch(text, @"[+-]\d{2}:?\d{2}\s*$") && text.Contains(':');
        return hasOffset || isUtc ? read.UtcDateTime : FacilityTime.ToUtc(DateTime.SpecifyKind(read.DateTime, DateTimeKind.Unspecified));
    }

    /// <summary>The first number in the text, so "4.1 °C" reads as 4.1.</summary>
    public static decimal? ReadValue(string? text)
    {
        var match = System.Text.RegularExpressions.Regex.Match(text ?? "", @"[-+]?\d+(\.\d+)?");
        return match.Success && decimal.TryParse(match.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    public static string? Guess(IReadOnlyList<string> headers, params string[] words) =>
        words.Select(w => headers.FirstOrDefault(h => h.Contains(w, StringComparison.OrdinalIgnoreCase))).FirstOrDefault(h => h is not null);
}

public static class ModificationRunRule
{
    public static readonly IReadOnlyList<ModificationType> Types = [ModificationType.Irradiate, ModificationType.Thaw, ModificationType.Wash, ModificationType.VolumeReduction, ModificationType.Leukoreduction];

    public static string? Problem(ModificationRun run, int unitCount, DateTime nowUtc) =>
        !Types.Contains(run.Type) ? "This kind of work is not done as a run."
        : string.IsNullOrWhiteSpace(run.LoadNumber) ? "Enter the load number."
        : string.IsNullOrWhiteSpace(run.OperatorName) ? "Enter who ran it."
        : unitCount is < 1 or > 100 ? "Add from 1 to 100 units."
        : run.EndedUtc < run.StartedUtc ? "The end is before the start."
        : run.EndedUtc > nowUtc.AddMinutes(5) ? "The end is in the future. Record the run when it is finished."
        : !run.Passed && string.IsNullOrWhiteSpace(run.Notes) ? "Say what was wrong with the run."
        : null;
}
