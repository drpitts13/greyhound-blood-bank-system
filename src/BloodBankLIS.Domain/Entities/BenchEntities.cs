using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Entities;

/// <summary>Who is working on a pending test. It tells the bench; it does not lock result entry.</summary>
public class BenchAssignment : BaseEntity
{
    public long OrderLineId { get; set; }

    /// <summary>Null once the test has been released.</summary>
    public string? AssignedTo { get; set; }

    public string AssignedBy { get; set; } = string.Empty;

    public DateTime AssignedUtc { get; set; }
}

/// <summary>One titer of one antibody. A mistake is voided with a reason, never edited or removed.</summary>
public class AntibodyTiter : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }

    public long? SpecimenId { get; set; }

    /// <summary>Case matters: anti-C and anti-c are different antibodies.</summary>
    public string AntibodyName { get; set; } = string.Empty;

    /// <summary>Reciprocal of the last reactive dilution. 16 means 1:16; 0 means no dilution reacted.</summary>
    public int Titer { get; set; }

    public string? Method { get; set; }

    public DateTime TestedUtc { get; set; }

    public string RecordedBy { get; set; } = string.Empty;

    public string? Comment { get; set; }

    public DateTime? VoidedUtc { get; set; }

    public string? VoidedBy { get; set; }

    public string? VoidReason { get; set; }
}

/// <summary>A specimen sent to a reference laboratory, until its report comes back.</summary>
public class ReferenceSendOut : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }

    public long SpecimenId { get; set; }

    public string LaboratoryName { get; set; } = string.Empty;

    public string TestsRequested { get; set; } = string.Empty;

    public SendOutStatus Status { get; set; } = SendOutStatus.Sent;

    public DateTime SentUtc { get; set; }

    public string SentBy { get; set; } = string.Empty;

    public DateTime DueUtc { get; set; }

    /// <summary>When the reference laboratory confirmed it has the specimen.</summary>
    public DateTime? ArrivedUtc { get; set; }

    public string? TrackingNumber { get; set; }

    public string? ReferenceNumber { get; set; }

    public DateTime? ResultedUtc { get; set; }

    public string? ResultText { get; set; }

    public string? ResultRecordedBy { get; set; }

    public string? CancelReason { get; set; }
}

/// <summary>Where one specimen is kept, and when it was taken out or discarded.</summary>
public class SpecimenStorage : BaseEntity
{
    public long SpecimenId { get; set; }

    public string Rack { get; set; } = string.Empty;

    public string Position { get; set; } = string.Empty;

    public DateTime StoredUtc { get; set; }

    public string StoredBy { get; set; } = string.Empty;

    /// <summary>Set while the specimen is out of its rack. Cleared when it is put back.</summary>
    public DateTime? RetrievedUtc { get; set; }

    public string? RetrievedBy { get; set; }

    public DateTime? DiscardedUtc { get; set; }

    public string? DiscardedBy { get; set; }
}

/// <summary>A result the facility wants called to the care team.</summary>
public class CriticalResultDefinition : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public CriticalRuleKind Kind { get; set; }

    public string? TestCode { get; set; }

    public string? ResultText { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Results from before this time are not listed.</summary>
    public DateTime AppliesFromUtc { get; set; }
}

/// <summary>One call about a critical result. Calls are added, never changed.</summary>
public class CriticalResultNotice : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }

    /// <summary>TestResult or Crossmatch.</summary>
    public string SourceType { get; set; } = string.Empty;

    public long SourceId { get; set; }

    public string RuleName { get; set; } = string.Empty;

    public CriticalNoticeOutcome Outcome { get; set; }

    public string? PersonNotified { get; set; }

    public bool ReadBackConfirmed { get; set; }

    public DateTime NotifiedUtc { get; set; }

    public string NotifiedBy { get; set; } = string.Empty;

    public string? Comment { get; set; }
}

/// <summary>A named group of tests and products that fills in the order form.</summary>
public class OrderSet : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public OrderPriority Priority { get; set; } = OrderPriority.Routine;

    /// <summary>Test codes, separated by commas.</summary>
    public string TestCodes { get; set; } = string.Empty;

    /// <summary>Product codes, separated by commas.</summary>
    public string ProductCodes { get; set; } = string.Empty;

    public string? Comment { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>A planned procedure that needs blood set up in advance.</summary>
public class SurgicalCase : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }

    public string ProcedureName { get; set; } = string.Empty;

    public DateTime ScheduledUtc { get; set; }

    public string? Location { get; set; }

    public string? Surgeon { get; set; }

    public int UnitsRequested { get; set; }

    /// <summary>The product the units must be. Null counts any allocated product.</summary>
    public long? ProductTypeId { get; set; }

    public SurgicalCaseStatus Status { get; set; } = SurgicalCaseStatus.Scheduled;

    public string? Comment { get; set; }

    public string? CancelReason { get; set; }
}
