namespace BloodBankLIS.Application.Common;

internal static class Optional
{
    public static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
