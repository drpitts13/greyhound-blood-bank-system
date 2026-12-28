using BloodBankLIS.Domain.Common;

namespace BloodBankLIS.Domain.Entities;

/// <summary>A decision that two similar patient records are different people. The lower id is always first.</summary>
public class DuplicatePatientReview : BaseEntity
{
    public long FirstPatientId { get; set; }

    public long SecondPatientId { get; set; }

    public string Reason { get; set; } = string.Empty;

    public string ReviewedBy { get; set; } = string.Empty;

    public DateTime ReviewedUtc { get; set; }
}
