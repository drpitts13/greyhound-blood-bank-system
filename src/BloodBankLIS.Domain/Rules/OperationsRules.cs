using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// Catches typing mistakes in vital signs. The limits are only what a person can have; they do not
/// say whether a reading is normal, and nothing here suggests a reaction.
/// </summary>
public static class VitalSignsRule
{
    public static string? Problem(decimal? temperatureC, int? pulse, int? systolic, int? diastolic, int? respirations, int? oxygen)
    {
        if (temperatureC is null && pulse is null && systolic is null && diastolic is null && respirations is null && oxygen is null) return "Enter at least one reading.";
        if (temperatureC is < 20 or > 45) return "Enter the temperature in Celsius, between 20 and 45.";
        if (pulse is < 0 or > 350) return "Check the pulse.";
        if (systolic is < 0 or > 350 || diastolic is < 0 or > 250) return "Check the blood pressure.";
        if (systolic is null != diastolic is null) return "Enter both blood pressure numbers.";
        if (systolic < diastolic) return "The first blood pressure number cannot be lower than the second.";
        if (respirations is < 0 or > 120) return "Check the respirations.";
        return oxygen is < 0 or > 100 ? "Oxygen saturation is a percentage from 0 to 100." : null;
    }
}

public static class CoolerRule
{
    public static DateTime Due(DateTime sentUtc, decimal holdHours) => sentUtc.AddMinutes((double)(holdHours * 60));

    /// <summary>Why the cooler cannot be sent, or null.</summary>
    public static string? SendProblem(TransportCooler cooler, bool isOut, DateOnly today) =>
        !cooler.IsActive ? "This cooler is not in use."
        : isOut ? "This cooler is already out. Record its return first."
        : cooler.ValidatedThrough < today ? $"The validation of this cooler ended {cooler.ValidatedThrough:yyyy-MM-dd}."
        : null;
}

/// <summary>Matches what was scanned at a location with what the record says is there.</summary>
public static class InventoryCountRule
{
    /// <summary>Statuses in which the unit is physically in the blood bank.</summary>
    public static readonly IReadOnlyList<UnitStatus> InHouse =
    [
        UnitStatus.Quarantine, UnitStatus.Available, UnitStatus.Allocated, UnitStatus.Returned, UnitStatus.Expired, UnitStatus.Received, UnitStatus.Selected,
        UnitStatus.Assigned, UnitStatus.Crossmatched, UnitStatus.ReturnPending, UnitStatus.Recalled, UnitStatus.Damaged, UnitStatus.OnHold
    ];

    public sealed record UnitFacts(long Id, UnitStatus Status, long? LocationId);

    public static CountOutcome ForScan(UnitFacts? unit, long locationId) =>
        unit is null ? CountOutcome.NotRecognized
        : !InHouse.Contains(unit.Status) ? CountOutcome.NotInStock
        : unit.LocationId != locationId ? CountOutcome.WrongLocation
        : CountOutcome.Found;
}

/// <summary>
/// Suggests a par level from past use: the average units used each day, times the days of stock to
/// keep, rounded up. It is simple arithmetic on the past and does not predict an unusual day.
/// </summary>
public static class ParForecastRule
{
    public const int DefaultDaysOfHistory = 28;
    public const int DefaultDaysOfStock = 3;

    public static int Suggest(int used, int daysOfHistory, int daysOfStock) =>
        used <= 0 || daysOfHistory <= 0 || daysOfStock <= 0 ? 0 : (int)(((long)used * daysOfStock + daysOfHistory - 1) / daysOfHistory);
}

/// <summary>Reads a pasted or imported list of donation numbers, one on each line.</summary>
public static class DonationListRule
{
    public const int Most = 500;

    /// <summary>The first column of each line. A full barcode scan or a typed number is accepted.</summary>
    public static (IReadOnlyList<string> Numbers, IReadOnlyList<string> Unreadable) Parse(string? text)
    {
        var numbers = new List<string>();
        var unreadable = new List<string>();
        foreach (var line in (text ?? string.Empty).Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var cell = line.Split([',', ';', '\t'])[0].Trim().Trim('"').Trim();
            if (cell.Length == 0) continue;
            var number = ScanTextRule.DonationNumber(cell) ?? string.Concat(cell.Where(char.IsAsciiLetterOrDigit)).ToUpperInvariant();
            if (number.Length == ScanTextRule.DinLength && number.Any(char.IsAsciiDigit)) numbers.Add(number);
            else unreadable.Add(cell.Length > 40 ? cell[..40] : cell);
        }

        return (numbers.Distinct(StringComparer.Ordinal).ToList(), unreadable);
    }
}

public static class DerivativeRule
{
    public static bool IsUsable(DerivativeLot lot, DateOnly today) => lot.HoldReason is null && lot.ExpiresOn >= today;

    /// <summary>Why items cannot be given out from this lot, or null.</summary>
    public static string? TakeProblem(DerivativeLot lot, int quantity, DateOnly today) =>
        quantity <= 0 ? "Enter how many."
        : lot.HoldReason is not null ? $"Lot {lot.LotNumber} is on hold: {lot.HoldReason}"
        : lot.ExpiresOn < today ? $"Lot {lot.LotNumber} expired {lot.ExpiresOn:yyyy-MM-dd}."
        : quantity > lot.QuantityOnHand ? $"Lot {lot.LotNumber} has only {lot.QuantityOnHand} left."
        : null;
}

/// <summary>
/// Puts compatible units in the order to use them and says why. Units with the patient's own ABO and
/// Rh come first so scarce types are kept, then the earliest expiry. There is no score.
/// </summary>
public static class UnitSuggestionRule
{
    public sealed record Facts(long UnitId, bool SameType, int Warnings, int Untyped, DateTime ExpiresUtc);

    public static IReadOnlyList<Facts> Order(IEnumerable<Facts> units) =>
        units.OrderBy(u => u.Warnings > 0).ThenBy(u => u.Untyped > 0).ThenByDescending(u => u.SameType).ThenBy(u => u.ExpiresUtc).ThenBy(u => u.UnitId).ToList();
}
