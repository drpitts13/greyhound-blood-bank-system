namespace BloodBankLIS.Domain.Common;

/// <summary>A record that belongs to one patient and follows that patient through a merge.</summary>
public interface IPatientOwned
{
    long PatientId { get; set; }
}
