namespace BloodBankLIS.Domain.Enums;

public enum EffectivenessResult
{
    NotChecked = 0,
    Effective = 1,
    NotEffective = 2
}

public enum EquipmentStatus
{
    InService = 0,
    OutOfService = 1,
    Retired = 2
}

/// <summary>Where a dated obligation stands today.</summary>
public enum DueState
{
    Current = 0,
    DueSoon = 1,
    Overdue = 2,
    Missing = 3
}

public enum HemovigilanceListKind
{
    Category = 0,
    Imputability = 1
}

public enum ReportFrequency
{
    Daily = 0,
    Weekly = 1,
    Monthly = 2
}

public enum StoredReportKind
{
    Report = 0,
    DowntimePacket = 1
}

public enum QualityIndicator
{
    WastedUnits = 0,
    WastagePercent = 1,
    CrossmatchToTransfusion = 2,
    DeviationsReported = 3,
    TurnaroundOnTimePercent = 4,
    ReactionsPerThousand = 5
}
