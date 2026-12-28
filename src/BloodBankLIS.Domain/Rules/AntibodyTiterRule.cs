using System.Numerics;

namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// Doubling-dilution arithmetic for antibody titers. It reports how many dilutions a titer moved
/// and gives no opinion on whether the change matters.
/// </summary>
public static class AntibodyTiterRule
{
    public const int Highest = 65536;

    /// <summary>0 (no dilution reacted), or 1, 2, 4, 8 and so on.</summary>
    public static bool IsValid(int titer) => titer == 0 || (titer is > 0 and <= Highest && BitOperations.IsPow2(titer));

    /// <summary>0 for no reaction, 1 for undiluted, 2 for 1:2, 3 for 1:4.</summary>
    public static int Step(int titer) => titer <= 0 ? 0 : BitOperations.Log2((uint)titer) + 1;

    public static string Label(int titer) => titer <= 0 ? "No reaction" : $"1:{titer}";

    public static string Change(int? previous, int current)
    {
        if (previous is not int before) return "First titer";
        var steps = Step(current) - Step(before);
        return steps == 0
            ? $"Same as {Label(before)}"
            : $"{(steps > 0 ? "Up" : "Down")} {Math.Abs(steps)} dilution{(Math.Abs(steps) == 1 ? "" : "s")} from {Label(before)}";
    }
}
