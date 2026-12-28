using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// Transport container setup and MTP packing checks. The plausibility limits catch typing errors only; they are not
/// storage specifications. Any acceptable range comes from the facility's own container validation.
/// </summary>
public static class TransportContainerRule
{
    public const string ContainerCode = "XPORT-CONTAINER";
    public const string PackCode = "MTP-PACKING";
    public const decimal LowestPlausibleC = -40m;
    public const decimal HighestPlausibleC = 60m;
    public const int MaxValidatedHours = 168;

    public static RuleEvaluation Validate(TransportContainer c, bool duplicateCode)
    {
        var results = new List<RuleResult>();
        if (string.IsNullOrWhiteSpace(c.Code))
        {
            results.Add(RuleResult.HardStop(ContainerCode, "Enter a code for the container."));
        }
        else if (c.Code.Trim().Length > 20)
        {
            results.Add(RuleResult.HardStop(ContainerCode, "The container code can be at most 20 characters."));
        }
        else if (duplicateCode)
        {
            results.Add(RuleResult.HardStop(ContainerCode, $"Another container already uses the code {c.Code.Trim()}."));
        }

        if (string.IsNullOrWhiteSpace(c.Name))
        {
            results.Add(RuleResult.HardStop(ContainerCode, "Enter a name for the container."));
        }

        if (!Plausible(c.MinTemperatureC) || !Plausible(c.MaxTemperatureC))
        {
            results.Add(RuleResult.HardStop(ContainerCode, $"Temperatures must be between {LowestPlausibleC} and {HighestPlausibleC} °C."));
        }
        else if (c.MinTemperatureC is decimal min && c.MaxTemperatureC is decimal max && min >= max)
        {
            results.Add(RuleResult.HardStop(ContainerCode, "The lowest temperature must be below the highest."));
        }

        if (c.ValidatedHours is int hours && (hours < 1 || hours > MaxValidatedHours))
        {
            results.Add(RuleResult.HardStop(ContainerCode, $"Validated hours must be from 1 to {MaxValidatedHours}, or left blank."));
        }

        if (results.Count == 0)
        {
            results.Add(RuleResult.Pass(ContainerCode));
        }

        return new RuleEvaluation(results);
    }

    /// <summary>False when the container has no facility range on the side being checked.</summary>
    public static bool IsOutsideRange(TransportContainer c, decimal temperatureC) =>
        (c.MinTemperatureC is decimal min && temperatureC < min)
        || (c.MaxTemperatureC is decimal max && temperatureC > max);

    /// <summary>
    /// Packing needs an active protocol, an active container, a plausible temperature reading, and at least one
    /// eligible unit. An eligible unit was issued under this protocol, is still issued, and is in no other pack.
    /// A reading outside the container's validated range is refused (a regulatory requirement); the service then
    /// quarantines the units that were to go in the pack.
    /// </summary>
    public static RuleEvaluation EvaluatePacking(
        MtpActivationStatus activationStatus,
        TransportContainer? container,
        decimal? temperatureC,
        int selectedUnits,
        IReadOnlyList<string> ineligibleUnits)
    {
        var results = new List<RuleResult>();
        if (activationStatus != MtpActivationStatus.Active)
        {
            results.Add(RuleResult.HardStop(PackCode, "This massive transfusion protocol is closed. Packs can only be recorded while it is active."));
        }

        if (container is null || !container.IsActive)
        {
            results.Add(RuleResult.HardStop(PackCode, "Choose an active transport container."));
        }
        else if (!HasValidatedRange(container.MinTemperatureC, container.MaxTemperatureC))
        {
            results.Add(RuleResult.HardStop(PackCode, NoRangeText(container.Name)));
        }

        if (temperatureC is not decimal t)
        {
            results.Add(RuleResult.HardStop(PackCode, "Record the temperature of the pack."));
        }
        else if (!Plausible(t))
        {
            results.Add(RuleResult.HardStop(PackCode, $"A reading of {t} °C is not plausible. Check the thermometer and re-enter it."));
        }
        else if (container is not null && IsOutsideRange(container, t))
        {
            results.Add(RuleResult.HardStop(PackCode, OutOfRangeText(container.Name, t)));
        }

        if (selectedUnits == 0)
        {
            results.Add(RuleResult.HardStop(PackCode, "Choose at least one issued unit for the pack."));
        }

        if (ineligibleUnits.Count > 0)
        {
            results.Add(RuleResult.HardStop(PackCode,
                $"These units cannot go in this pack (not issued under this protocol, no longer issued, or already packed): {string.Join(", ", ineligibleUnits)}."));
        }

        if (results.Count == 0)
        {
            results.Add(RuleResult.Pass(PackCode));
        }

        return new RuleEvaluation(results);
    }

    /// <summary>
    /// A container can be packed only once the facility has entered its validated range (at least one limit). Without one
    /// a packing temperature cannot be judged in or out of range, so the container cannot be used (regulatory).
    /// </summary>
    public static bool HasValidatedRange(decimal? minC, decimal? maxC) => minC is not null || maxC is not null;

    public static string NoRangeText(string containerName) =>
        $"{containerName} has no validated temperature range, so units cannot be packed in it. Enter the range from your container validation under Administration › Transport Containers, or choose another container.";

    public static string NotSetUpText(string containerCode) =>
        $"{containerCode.Trim().ToUpperInvariant()} is not a transport container set up under Administration › Transport Containers. Choose one with a validated temperature range.";

    /// <summary>A plausible reading outside the container's validated range: the pack or shipment is refused and its units quarantined.</summary>
    public static bool RefusesAndQuarantines(TransportContainer? container, decimal? temperatureC) =>
        container is not null && temperatureC is decimal t && Plausible(t) && IsOutsideRange(container, t);

    public static string OutOfRangeText(string containerName, decimal temperatureC) =>
        $"{temperatureC} °C is outside the validated range of {containerName}. The units cannot be sent in it: they are quarantined (Transport temperature excursion). Repack them in a container within range once they are released.";

    private static bool Plausible(decimal? value) =>
        value is null || (value >= LowestPlausibleC && value <= HighestPlausibleC);
}
