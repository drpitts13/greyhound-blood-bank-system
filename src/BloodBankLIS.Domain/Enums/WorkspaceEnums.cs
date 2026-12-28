namespace BloodBankLIS.Domain.Enums;

public enum RecordKind
{
    Patient = 0,
    Unit = 1,
    Order = 2,
    SendOut = 3,
    Deviation = 4,
    Equipment = 5,

    /// <summary>Files of controlled procedures. They are added only through the procedure itself.</summary>
    Procedure = 6
}
