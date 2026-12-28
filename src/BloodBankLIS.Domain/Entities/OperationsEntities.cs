using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Entities;

/// <summary>What the facility puts in one massive transfusion pack. The software ships none.</summary>
public class MtpPackDefinition : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public int RedCells { get; set; }
    public int Plasma { get; set; }
    public int Platelets { get; set; }
    public int Cryo { get; set; }
    public string? Comment { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>One activation of the massive transfusion protocol. Units are still issued one by one through the issue gate.</summary>
public class MassiveTransfusionEvent : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }
    public DateTime StartedUtc { get; set; }
    public string StartedBy { get; set; } = "system";
    public string Location { get; set; } = string.Empty;

    /// <summary>Who to call at the bedside.</summary>
    public string? Contact { get; set; }
    public DateTime? EndedUtc { get; set; }
    public string? EndedBy { get; set; }
    public string? EndReason { get; set; }
}

/// <summary>One pack asked for during an event. The contents are copied from the definition when it is requested.</summary>
public class MtpRound : BaseEntity
{
    public long EventId { get; set; }
    public int Number { get; set; }
    public string PackName { get; set; } = string.Empty;
    public int RedCells { get; set; }
    public int Plasma { get; set; }
    public int Platelets { get; set; }
    public int Cryo { get; set; }
    public DateTime RequestedUtc { get; set; }
    public string RequestedBy { get; set; } = "system";
    public DateTime? ReadyUtc { get; set; }
    public string? ReadyBy { get; set; }
    public DateTime? SentUtc { get; set; }
    public string? SentBy { get; set; }
    public DateTime? CancelledUtc { get; set; }
    public string? CancelReason { get; set; }
}

/// <summary>A ward's request for someone to collect blood.</summary>
public class BloodPickupRequest : BaseEntity, IPatientOwned
{
    public long PatientId { get; set; }
    public string RequestedBy { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public long? ProductTypeId { get; set; }
    public int Quantity { get; set; } = 1;
    public OrderPriority Priority { get; set; } = OrderPriority.Routine;
    public DateTime RequestedUtc { get; set; }
    public DateTime? NeededByUtc { get; set; }
    public PickupStatus Status { get; set; } = PickupStatus.Waiting;
    public DateTime? ReadyUtc { get; set; }
    public string? ReadyBy { get; set; }
    public DateTime? PickedUpUtc { get; set; }
    public string? PickedUpBy { get; set; }
    public string? Comment { get; set; }
    public string? CancelReason { get; set; }
}

/// <summary>A transport cooler the facility has validated, and for how long it holds temperature.</summary>
public class TransportCooler : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Hours the facility validated this cooler to hold temperature. Entered by the facility.</summary>
    public decimal HoldHours { get; set; }

    /// <summary>When the validation must be repeated.</summary>
    public DateOnly? ValidatedThrough { get; set; }
    public bool IsActive { get; set; } = true;
}

public class CoolerTrip : BaseEntity
{
    public long CoolerId { get; set; }
    public string Destination { get; set; } = string.Empty;
    public DateTime SentUtc { get; set; }
    public string SentBy { get; set; } = "system";
    public DateTime DueUtc { get; set; }
    public DateTime? ReturnedUtc { get; set; }
    public string? ReturnedBy { get; set; }

    /// <summary>Whether the cooler still read in range when it came back.</summary>
    public bool? TemperatureAcceptable { get; set; }
    public string? Comment { get; set; }
}

/// <summary>One set of vital signs taken for an issued unit.</summary>
public class TransfusionVital : BaseEntity, IPatientOwned
{
    public long IssueId { get; set; }
    public long PatientId { get; set; }
    public VitalStage Stage { get; set; }
    public DateTime MeasuredUtc { get; set; }
    public decimal? TemperatureC { get; set; }
    public int? Pulse { get; set; }
    public int? Systolic { get; set; }
    public int? Diastolic { get; set; }
    public int? Respirations { get; set; }
    public int? OxygenSaturation { get; set; }
    public string? Comment { get; set; }
    public string RecordedBy { get; set; } = "system";
    public DateTime? VoidedUtc { get; set; }
    public string? VoidedBy { get; set; }
    public string? VoidReason { get; set; }
}

/// <summary>A physical count of one storage location.</summary>
public class InventoryCount : BaseEntity
{
    public long LocationId { get; set; }
    public DateTime StartedUtc { get; set; }
    public string StartedBy { get; set; } = "system";
    public DateTime? ClosedUtc { get; set; }
    public string? ClosedBy { get; set; }
    public string? Comment { get; set; }
}

public class InventoryCountScan : BaseEntity
{
    public long CountId { get; set; }

    /// <summary>What was typed or scanned.</summary>
    public string Text { get; set; } = string.Empty;
    public long? BloodProductId { get; set; }
    public DateTime ScannedUtc { get; set; }
    public string ScannedBy { get; set; } = "system";
}

/// <summary>What a closed count found. Written once, so later moves do not change the record of the count.</summary>
public class InventoryCountLine : BaseEntity
{
    public long CountId { get; set; }
    public long? BloodProductId { get; set; }
    public string UnitText { get; set; } = string.Empty;
    public CountOutcome Outcome { get; set; }
    public string? Detail { get; set; }
}

/// <summary>A plasma derivative or similar product kept by lot and quantity, such as albumin or a factor concentrate.</summary>
public class DerivativeProduct : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    /// <summary>What one counted item is, such as "250 mL vial".</summary>
    public string UnitOfIssue { get; set; } = string.Empty;

    /// <summary>Low-stock mark across every usable lot. 0 means none.</summary>
    public int MinimumOnHand { get; set; }
    public bool IsActive { get; set; } = true;
}

public class DerivativeLot : BaseEntity
{
    public long DerivativeProductId { get; set; }
    public string LotNumber { get; set; } = string.Empty;
    public string? Manufacturer { get; set; }

    /// <summary>The last day the lot may be used.</summary>
    public DateOnly ExpiresOn { get; set; }
    public int QuantityOnHand { get; set; }
    public string? HoldReason { get; set; }
}

/// <summary>Every change to a lot's quantity. Rows are never edited.</summary>
public class DerivativeMove : BaseEntity
{
    public long LotId { get; set; }
    public DerivativeLot? Lot { get; set; }
    public DerivativeMoveKind Kind { get; set; }

    /// <summary>Positive adds to the lot, negative takes from it.</summary>
    public int Change { get; set; }
    public int QuantityAfter { get; set; }
    public long? DispenseId { get; set; }
    public DerivativeDispense? Dispense { get; set; }
    public string? Reason { get; set; }
    public DateTime MovedUtc { get; set; }
    public string MovedBy { get; set; } = "system";
}

/// <summary>Items from one lot given out for one patient.</summary>
public class DerivativeDispense : BaseEntity, IPatientOwned
{
    public long LotId { get; set; }
    public long PatientId { get; set; }
    public int Quantity { get; set; }
    public int QuantityReturned { get; set; }
    public string DispensedTo { get; set; } = string.Empty;
    public DateTime DispensedUtc { get; set; }
    public string DispensedBy { get; set; } = "system";
}
