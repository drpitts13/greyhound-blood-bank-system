using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Entities;

/// <summary>
/// One patient's history from an earlier system, held apart from the chart until a person
/// accepts it. The text is kept exactly as it arrived.
/// </summary>
public class HistoricalImportRow : BaseEntity
{
    public string BatchName { get; set; } = string.Empty;

    public int LineNumber { get; set; }

    public string MedicalRecordNumber { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string DateOfBirth { get; set; } = string.Empty;

    public string? Sex { get; set; }

    public string? AboRh { get; set; }

    public string? Antibodies { get; set; }

    public string? Requirements { get; set; }

    public string? Comment { get; set; }

    public HistoricalImportStatus Status { get; set; }

    public long? PatientId { get; set; }

    public string UploadedBy { get; set; } = string.Empty;

    public string? ReviewedBy { get; set; }

    public DateTime? ReviewedUtc { get; set; }

    public string? ReviewReason { get; set; }
}
