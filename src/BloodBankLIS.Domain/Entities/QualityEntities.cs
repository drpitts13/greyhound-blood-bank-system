using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Entities;

/// <summary>One step of the corrective action on a deviation.</summary>
public class DeviationTask : BaseEntity
{
    public long DeviationId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string AssignedTo { get; set; } = string.Empty;
    public DateOnly DueOn { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public string? CompletedBy { get; set; }
    public string? CompletionNote { get; set; }
    public DateTime? CancelledUtc { get; set; }
    public string? CancelReason { get; set; }
}

public class EquipmentItem : BaseEntity
{
    public string AssetTag { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public string? Location { get; set; }
    public EquipmentStatus Status { get; set; } = EquipmentStatus.InService;
    public string? StatusReason { get; set; }
}

/// <summary>Work an item needs again and again. The facility enters the interval.</summary>
public class EquipmentTask : BaseEntity
{
    public long EquipmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int IntervalDays { get; set; }
    public DateOnly NextDueOn { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>Work done on an item. Rows are never edited.</summary>
public class EquipmentServiceRecord : BaseEntity
{
    public long EquipmentId { get; set; }

    /// <summary>Null for work that is not on a schedule, such as a repair.</summary>
    public long? TaskId { get; set; }
    public string Work { get; set; } = string.Empty;
    public DateOnly PerformedOn { get; set; }
    public string PerformedBy { get; set; } = string.Empty;
    public bool Passed { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public string RecordedBy { get; set; } = "system";
    public DateTime RecordedUtc { get; set; }
}

/// <summary>Something staff are assessed on. The facility enters the list and how long each assessment lasts.</summary>
public class CompetencyDefinition : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>0 means it never expires.</summary>
    public int ValidMonths { get; set; }
    public bool IsActive { get; set; } = true;
}

public class CompetencyAssignment : BaseEntity
{
    public long CompetencyId { get; set; }
    public string UserName { get; set; } = string.Empty;
}

public class CompetencyRecord : BaseEntity
{
    public long CompetencyId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public DateOnly AssessedOn { get; set; }
    public DateOnly? ExpiresOn { get; set; }
    public bool Passed { get; set; }
    public string AssessedBy { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime? VoidedUtc { get; set; }
    public string? VoidedBy { get; set; }
    public string? VoidReason { get; set; }
}

/// <summary>One sample tested with the lot in use and with the new lot.</summary>
public class ReagentLotComparison : BaseEntity
{
    public long CurrentLotId { get; set; }
    public long NewLotId { get; set; }
    public string Sample { get; set; } = string.Empty;
    public string CurrentResult { get; set; } = string.Empty;
    public string NewResult { get; set; } = string.Empty;

    /// <summary>The person testing decides this. The system does not judge agreement.</summary>
    public bool Acceptable { get; set; }
    public string? Comment { get; set; }
    public string TestedBy { get; set; } = "system";
    public DateTime TestedUtc { get; set; }
}

/// <summary>A target the facility sets for one quality indicator. None ship.</summary>
public class QualityTarget : BaseEntity
{
    public QualityIndicator Indicator { get; set; }

    /// <summary>Null when the facility took the target away.</summary>
    public decimal? Target { get; set; }
}

/// <summary>One choice in the facility's own list of reaction categories or imputability levels.</summary>
public class HemovigilanceTerm : BaseEntity
{
    public HemovigilanceListKind Kind { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ReportSchedule : BaseEntity
{
    public long ReportDefinitionId { get; set; }
    public string Format { get; set; } = "pdf";
    public ReportFrequency Frequency { get; set; }

    /// <summary>Weekly: 0 is Sunday. Monthly: 1 to 28.</summary>
    public int Day { get; set; }
    /// <summary>Hour of the day on the facility clock.</summary>
    public int Hour { get; set; }

    /// <summary>Fills any date range the report asks for with this many days up to the run.</summary>
    public int DaysBack { get; set; }
    public int KeepCount { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime NextRunUtc { get; set; }
    public DateTime? LastRunUtc { get; set; }
    public string? LastError { get; set; }
}

/// <summary>A finished file kept in the app.</summary>
public class StoredReport : BaseEntity
{
    public StoredReportKind Kind { get; set; }
    public long? ScheduleId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public byte[] Content { get; set; } = [];
    public int SizeBytes { get; set; }
    public DateTime RunUtc { get; set; }
    public string RunBy { get; set; } = "system";
}

/// <summary>One check of the audit hash chain, kept so a later check can notice missing rows.</summary>
public class AuditChainCheck : BaseEntity
{
    public DateTime CheckedUtc { get; set; }
    public string CheckedBy { get; set; } = "system";
    public int RowsChecked { get; set; }
    public bool Passed { get; set; }
    public string Message { get; set; } = string.Empty;

    /// <summary>Hash of the newest row at the time of the check.</summary>
    public string? TipHash { get; set; }
}
