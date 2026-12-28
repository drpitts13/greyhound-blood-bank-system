namespace BloodBankLIS.Domain.Rules;

/// <summary>
/// When a stored specimen may be discarded (OCD-045): the facility's number of days after the
/// specimen expires or after the patient's last issue, whichever is later.
/// </summary>
public static class SpecimenRetentionRule
{
    public const int DefaultDays = 7;

    public static DateTime DiscardFrom(DateTime collectedUtc, DateTime? expiresUtc, DateTime? lastIssuedUtc, int days)
    {
        var from = expiresUtc ?? collectedUtc;
        if (lastIssuedUtc is DateTime issued && issued > from) from = issued;
        return from.AddDays(days);
    }
}
