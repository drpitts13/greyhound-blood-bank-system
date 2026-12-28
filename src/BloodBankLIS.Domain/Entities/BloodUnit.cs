using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Domain.Entities;

/// <summary>
/// Canonical blood-component record (persisted to <c>BloodProducts</c>).
/// Identity is DIN13 + full 8-character product data (+ extended division when required),
/// never DIN alone. Downstream workflows must use these normalized fields and must not
/// independently re-parse raw barcode strings.
/// ICCBBA_VALIDATION_REQUIRED / INSTITUTIONAL_POLICY_REVIEW: field semantics and
/// institutional expiration policy require local validation before clinical use.
/// </summary>
public class BloodUnit : BaseEntity
{
    /// <summary>
    /// Legacy/search key. For ISBT-normalized units this equals <see cref="ComponentIdentity"/>.
    /// </summary>
    public string UnitNumber { get; set; } = string.Empty;

    /// <summary>Canonical identity: DIN|ProductCodeData[|ExtendedDivision].</summary>
    public string? ComponentIdentity { get; set; }

    /// <summary>Persisted uniqueness key (extended division coalesced).</summary>
    public string? ComponentIdentityKey { get; set; }

    public long ProductTypeId { get; set; }

    public ProductType? ProductType { get; set; }

    public AboGroup Abo { get; set; } = AboGroup.Unknown;

    public RhType RhD { get; set; } = RhType.Unknown;

    // --- DIN quadrant ---
    public string? Din { get; set; }
    public string? Fin { get; set; }
    public string? NominalYear { get; set; }
    public string? DonationSequence { get; set; }
    public string? DinFlags { get; set; }
    public string? DinKeyboardCheck { get; set; }

    // --- ABO/RhD quadrant ---
    public string? AboRhdCode { get; set; }
    public string? DonationCollectionCategory { get; set; }
    public string? EncodedPhenotype { get; set; }
    public string? AboSpecialMessage { get; set; }

    // --- Product quadrant ---
    public string? ProductCodeData { get; set; }

    /// <summary>
    /// For a pool: the ABO/Rh of each source unit, as JSON (<see cref="Rules.PoolComponents"/>). Null for any other unit and
    /// for pools made before mixed-ABO pooling phase 1. Written once when the pool is made.
    /// </summary>
    public string? PoolComponentsJson { get; set; }
    public string? ProductDescriptionCode { get; set; }
    public string? CollectionTypeCode { get; set; }
    public string? DivisionCode { get; set; }
    public string? ExtendedDivisionCode { get; set; }

    // --- Expiration quadrant ---
    public string? ExpirationEncoded { get; set; }
    public DateTime? ExpirationLocal { get; set; }
    public string? ExpirationTimezone { get; set; }
    public bool ExpirationHasExplicitTime { get; set; }

    public DateTime? CollectionDateTime { get; set; }
    public string? ProcessingFacilityCode { get; set; }
    public string StandardVersion { get; set; } = "PLACEHOLDER-REQUIRES-ICCBBA";

    public ComponentEntrySource Source { get; set; } = ComponentEntrySource.Manual;

    /// <summary>Legacy free-text ISBT fields retained for back-compat / migration.</summary>
    public string? Isbt128ProductCode { get; set; }

    public string? Isbt128DonationId { get; set; }

    public string? CollectionFacility { get; set; }

    public string? Supplier { get; set; }

    public string? ShipmentId { get; set; }

    /// <summary>Supplier delivery this unit was received on. Null for units received before deliveries.</summary>
    public long? DeliveryId { get; set; }

    public BloodDelivery? Delivery { get; set; }

    public DateTime? CollectedUtc { get; set; }

    public DateTime ExpiresUtc { get; set; }

    public decimal? Volume { get; set; }

    private long? _currentLocationId;

    /// <summary>Moving the unit clears its shelf, so an old shelf can never be shown for a new location.</summary>
    public long? CurrentLocationId
    {
        get => _currentLocationId;
        set
        {
            if (value != _currentLocationId) StorageShelfId = null;
            _currentLocationId = value;
        }
    }

    public long? StorageShelfId { get; set; }

    public InventoryLocation? CurrentLocation { get; set; }

    private UnitStatus _status = UnitStatus.Quarantine;

    /// <summary>A unit that leaves the blood bank also leaves its shelf.</summary>
    public UnitStatus Status
    {
        get => _status;
        set
        {
            if (value is UnitStatus.Issued or UnitStatus.Transferred) StorageShelfId = null;
            _status = value;
        }
    }

    public string? QuarantineReason { get; set; }

    /// <summary>Coded SoftBank/SafeTrace quality-quarantine disposition.</summary>
    public UnitQuarantineReason QuarantineReasonCode { get; set; } = UnitQuarantineReason.Unspecified;

    /// <summary>Reason the unit is in operational <see cref="UnitStatus.OnHold"/> (not a quality quarantine).</summary>
    public string? HoldReason { get; set; }

    /// <summary>Reason the unit cannot be located (SoftBank/SafeTrace inventory discrepancy).</summary>
    public string? MissingReason { get; set; }

    /// <summary>Reason the container was damaged in storage or handling (not a receive-time appearance reject).</summary>
    public string? DamagedReason { get; set; }

    public string? DiscardReason { get; set; }

    /// <summary>Catalog code from <c>UnitDiscardReasons</c>; the wastage report groups on it.</summary>
    public string? DiscardReasonCode { get; set; }

    public string? RecallReason { get; set; }

    /// <summary>Visual inspection at receipt (AABB / SoftBank intake appearance check).</summary>
    public bool ReceiveVisualAcceptable { get; set; } = true;

    public string? ReceiveVisualNotes { get; set; }

    /// <summary>Coded SoftBank/SafeTrace appearance at receipt.</summary>
    public UnitAppearance ReceiveAppearance { get; set; } = UnitAppearance.Acceptable;

    /// <summary>Shipping-container temperature in Celsius recorded at receipt.</summary>
    public decimal? ReceiveTemperatureCelsius { get; set; }

    /// <summary>Why the unit was returned to the supplier instead of entering (or remaining in) inventory.</summary>
    public string? SupplierReturnReason { get; set; }

    /// <summary>The facility the unit was shipped to (<see cref="UnitStatus.ShippedOut"/>); a recall or lookback notifies it.</summary>
    public string? ShippedToFacility { get; set; }

    public DateTime? ShippedUtc { get; set; }

    /// <summary>The outbound shipment's reference (packing list, courier number); <see cref="ShipmentId"/> is the inbound one.</summary>
    public string? OutboundShipmentReference { get; set; }

    /// <summary>OCD-072: the container the unit was shipped in.</summary>
    public string? ShipContainer { get; set; }

    /// <summary>OCD-072: the temperature (°C) read when the shipment was packed.</summary>
    public decimal? ShipPackingTemperatureC { get; set; }

    /// <summary>OCD-072: who packed the shipment.</summary>
    public string? ShipPackedBy { get; set; }

    /// <summary>OCD-072: who receives the shipment at the other facility (name, and phone if given).</summary>
    public string? ShipReceivingContact { get; set; }

    /// <summary>
    /// OCD-083 (option B): when the EHR reported this unit transfused while the blood bank had it recalled, quarantined,
    /// damaged or missing. The status is kept; this says the unit is no longer here to pull.
    /// </summary>
    public DateTime? TransfusionReportedUtc { get; set; }

    /// <summary>Allogeneic, autologous, or directed. Autologous/directed require <see cref="ReservedPatientId"/>.</summary>
    public DonationRestriction DonationRestriction { get; set; } = DonationRestriction.Allogeneic;

    /// <summary>Intended recipient when the unit is autologous or directed.</summary>
    public long? ReservedPatientId { get; set; }

    /// <summary>Why a directed unit was supervisor-converted to allogeneic inventory.</summary>
    public string? DirectedConversionReason { get; set; }

    public DateTime? DirectedConvertedUtc { get; set; }

    public string? DirectedConvertedBy { get; set; }

    /// <summary>When this packing-list / ASN unit is due to arrive (SoftBank expected inbound).</summary>
    public DateTime? ExpectedArrivalDueUtc { get; set; }

    /// <summary>
    /// Set on a result unit produced by a product modification (divide/pool/irradiate/
    /// thaw/volume-reduce/leukoreduce); null for units received directly into inventory.
    /// </summary>
    public long? DerivedFromModificationId { get; set; }

    public UnitModification? DerivedFromModification { get; set; }

    /// <summary>Convenience projection of the unit's ABO/Rh as a value object.</summary>
    public AboRh BloodType => new(Abo, RhD);

    public ICollection<BloodComponentRawScan> RawScans { get; set; } = new List<BloodComponentRawScan>();

    public ICollection<BloodComponentSpecialTest> SpecialTests { get; set; } = new List<BloodComponentSpecialTest>();
}
