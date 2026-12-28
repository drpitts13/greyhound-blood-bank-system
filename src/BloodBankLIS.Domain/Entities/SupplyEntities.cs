using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Entities;

/// <summary>A shelf or position inside a storage location, with a barcode of its own.</summary>
public class StorageShelf : BaseEntity
{
    public long InventoryLocationId { get; set; }
    public InventoryLocation? InventoryLocation { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

/// <summary>A unit offered to another hospital or back to the supplier before it expires.</summary>
public class UnitOffer : BaseEntity
{
    public long BloodUnitId { get; set; }
    public BloodUnit? BloodUnit { get; set; }
    public UnitOfferKind Kind { get; set; }
    public UnitOfferStatus Status { get; set; }
    public string OfferedTo { get; set; } = string.Empty;
    public string? Contact { get; set; }
    public DateTime OfferedUtc { get; set; }
    public string OfferedBy { get; set; } = string.Empty;
    public DateTime? AnsweredUtc { get; set; }
    public string? AnsweredBy { get; set; }
    public string? Note { get; set; }
    public DateTime? ShippedUtc { get; set; }
    public string? ShippedBy { get; set; }
}

/// <summary>Something wrong with a delivery, and the credit asked for because of it.</summary>
public class DeliveryDiscrepancy : BaseEntity
{
    public long BloodDeliveryId { get; set; }
    public BloodDelivery? BloodDelivery { get; set; }
    public DiscrepancyKind Kind { get; set; }
    public int Quantity { get; set; }
    public string? UnitNumber { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime FoundUtc { get; set; }
    public string FoundBy { get; set; } = string.Empty;
    public ClaimStatus Claim { get; set; }
    public decimal? AmountClaimed { get; set; }
    public string? ClaimReference { get; set; }
    public DateTime? ClaimedUtc { get; set; }
    public string? ClaimedBy { get; set; }
    public decimal? AmountCredited { get; set; }
    public DateTime? SettledUtc { get; set; }
    public string? SettledBy { get; set; }
    public string? SettleNote { get; set; }
}

/// <summary>The same order on the same weekdays. It becomes a draft that a person still checks and signs.</summary>
public class StandingOrder : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public long BloodSupplierId { get; set; }
    public BloodSupplier? BloodSupplier { get; set; }

    /// <summary>One bit for each day, Sunday first.</summary>
    public int Weekdays { get; set; }
    public bool IsActive { get; set; } = true;
    public DateOnly? LastDraftedOn { get; set; }
}

public class StandingOrderLine : BaseEntity
{
    public long StandingOrderId { get; set; }
    public StandingOrder? StandingOrder { get; set; }
    public long ProductTypeId { get; set; }
    public ProductType? ProductType { get; set; }
    public AboGroup? Abo { get; set; }

    /// <summary>0 means the line was taken off.</summary>
    public int Quantity { get; set; }
}

/// <summary>What the facility pays for one unit, from a day on. Entered by the facility.</summary>
public class ProductCost : BaseEntity
{
    public long ProductTypeId { get; set; }
    public ProductType? ProductType { get; set; }

    /// <summary>Null means any supplier without a cost of its own.</summary>
    public long? BloodSupplierId { get; set; }
    public BloodSupplier? BloodSupplier { get; set; }
    public decimal UnitCost { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateTime? VoidedUtc { get; set; }
    public string? VoidedBy { get; set; }
}

public class SupplyItem : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public SupplyKind Kind { get; set; }

    /// <summary>What one counted item is, such as "box of 10".</summary>
    public string UnitOfCount { get; set; } = string.Empty;
    public string? Vendor { get; set; }
    public string? CatalogNumber { get; set; }

    /// <summary>Order more at or below this many usable. 0 means no reorder point.</summary>
    public int ReorderPoint { get; set; }
    public int ReorderQuantity { get; set; }
    public bool IsActive { get; set; } = true;
}

public class SupplyLot : BaseEntity
{
    public long SupplyItemId { get; set; }
    public SupplyItem? SupplyItem { get; set; }
    public string LotNumber { get; set; } = string.Empty;
    public DateOnly? ExpiresOn { get; set; }
    public int QuantityOnHand { get; set; }
    public string? HoldReason { get; set; }
}

/// <summary>Every change to a lot's quantity. Rows are never edited.</summary>
public class SupplyMove : BaseEntity
{
    public long SupplyLotId { get; set; }
    public SupplyLot? SupplyLot { get; set; }
    public SupplyMoveKind Kind { get; set; }
    public int Change { get; set; }
    public int QuantityAfter { get; set; }
    public string? Reason { get; set; }
    public DateTime MovedUtc { get; set; }
    public string MovedBy { get; set; } = string.Empty;
}

/// <summary>The name a temperature monitoring system uses for one of our storage devices.</summary>
public class MonitorDevice : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public long InventoryLocationId { get; set; }
    public InventoryLocation? InventoryLocation { get; set; }
}

/// <summary>One monitoring file read in, and how its columns were read, so the next file starts the same way.</summary>
public class TemperatureImport : BaseEntity
{
    public string FileName { get; set; } = string.Empty;
    public string DeviceColumn { get; set; } = string.Empty;
    public string TimeColumn { get; set; } = string.Empty;
    public string ValueColumn { get; set; } = string.Empty;
    public bool Fahrenheit { get; set; }
    public bool DayFirst { get; set; }
    public bool TimesAreUtc { get; set; }
    public int Added { get; set; }
    public int AlreadyThere { get; set; }
    public int OutOfRange { get; set; }
    public int NotRead { get; set; }
    public DateTime ImportedUtc { get; set; }
    public string ImportedBy { get; set; } = string.Empty;
}

/// <summary>One load through an irradiator, thaw bath, or washer.</summary>
public class ModificationRun : BaseEntity
{
    public ModificationType Type { get; set; }
    public long EquipmentId { get; set; }
    public EquipmentItem? Equipment { get; set; }
    public string LoadNumber { get; set; } = string.Empty;
    public DateTime StartedUtc { get; set; }
    public DateTime EndedUtc { get; set; }
    public string OperatorName { get; set; } = string.Empty;
    public string? Settings { get; set; }

    /// <summary>The operator's own check of the indicator or readout. False leaves every unit unchanged.</summary>
    public bool Passed { get; set; }
    public string? Notes { get; set; }
    public string RecordedBy { get; set; } = string.Empty;
    public ICollection<ModificationRunUnit> Units { get; set; } = new List<ModificationRunUnit>();
}

public class ModificationRunUnit : BaseEntity
{
    public long ModificationRunId { get; set; }
    public ModificationRun? ModificationRun { get; set; }
    public long BloodUnitId { get; set; }
    public BloodUnit? BloodUnit { get; set; }

    /// <summary>The change recorded on the unit. Null when nothing was changed.</summary>
    public long? UnitModificationId { get; set; }
    public UnitModification? UnitModification { get; set; }
    public string? Problem { get; set; }
}
