using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Common;

/// <summary>A row that belongs to one record of any kind, such as a note or a file. A patient merge moves the patient ones.</summary>
public interface IRecordLinked
{
    RecordKind Kind { get; set; }

    long RecordId { get; set; }
}
