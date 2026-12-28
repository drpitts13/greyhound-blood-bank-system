using BloodBankLIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BloodBankLIS.Infrastructure.Persistence.Configurations;

public sealed class StorageShelfConfiguration : IEntityTypeConfiguration<StorageShelf>
{
    public void Configure(EntityTypeBuilder<StorageShelf> b)
    {
        b.ToTable("StorageShelves");
        ActorColumns.Map(b);
        b.Property(x => x.Name).HasMaxLength(60).IsRequired();
        b.HasOne(x => x.InventoryLocation).WithMany().HasForeignKey(x => x.InventoryLocationId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.InventoryLocationId, x.Name }).IsUnique();
    }
}

public sealed class UnitOfferConfiguration : IEntityTypeConfiguration<UnitOffer>
{
    public void Configure(EntityTypeBuilder<UnitOffer> b)
    {
        b.ToTable("UnitOffers");
        ActorColumns.Map(b);
        b.Property(x => x.OfferedTo).HasMaxLength(120).IsRequired();
        b.Property(x => x.Contact).HasMaxLength(120);
        b.Property(x => x.OfferedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.AnsweredBy).HasMaxLength(100);
        b.Property(x => x.Note).HasMaxLength(500);
        b.Property(x => x.ShippedBy).HasMaxLength(100);
        b.HasOne(x => x.BloodUnit).WithMany().HasForeignKey(x => x.BloodUnitId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.Status);
    }
}

public sealed class DeliveryDiscrepancyConfiguration : IEntityTypeConfiguration<DeliveryDiscrepancy>
{
    public void Configure(EntityTypeBuilder<DeliveryDiscrepancy> b)
    {
        b.ToTable("DeliveryDiscrepancies");
        ActorColumns.Map(b);
        b.Property(x => x.UnitNumber).HasMaxLength(50);
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.FoundBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.ClaimReference).HasMaxLength(100);
        b.Property(x => x.ClaimedBy).HasMaxLength(100);
        b.Property(x => x.SettledBy).HasMaxLength(100);
        b.Property(x => x.SettleNote).HasMaxLength(500);
        b.Property(x => x.AmountClaimed).HasPrecision(12, 2);
        b.Property(x => x.AmountCredited).HasPrecision(12, 2);
        b.HasOne(x => x.BloodDelivery).WithMany().HasForeignKey(x => x.BloodDeliveryId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StandingOrderConfiguration : IEntityTypeConfiguration<StandingOrder>
{
    public void Configure(EntityTypeBuilder<StandingOrder> b)
    {
        b.ToTable("StandingOrders");
        ActorColumns.Map(b);
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.HasOne(x => x.BloodSupplier).WithMany().HasForeignKey(x => x.BloodSupplierId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class StandingOrderLineConfiguration : IEntityTypeConfiguration<StandingOrderLine>
{
    public void Configure(EntityTypeBuilder<StandingOrderLine> b)
    {
        b.ToTable("StandingOrderLines");
        ActorColumns.Map(b);
        b.HasOne(x => x.StandingOrder).WithMany().HasForeignKey(x => x.StandingOrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ProductType).WithMany().HasForeignKey(x => x.ProductTypeId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ProductCostConfiguration : IEntityTypeConfiguration<ProductCost>
{
    public void Configure(EntityTypeBuilder<ProductCost> b)
    {
        b.ToTable("ProductCosts");
        ActorColumns.Map(b);
        b.Property(x => x.UnitCost).HasPrecision(12, 2);
        b.Property(x => x.VoidedBy).HasMaxLength(100);
        b.HasOne(x => x.ProductType).WithMany().HasForeignKey(x => x.ProductTypeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.BloodSupplier).WithMany().HasForeignKey(x => x.BloodSupplierId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SupplyItemConfiguration : IEntityTypeConfiguration<SupplyItem>
{
    public void Configure(EntityTypeBuilder<SupplyItem> b)
    {
        b.ToTable("SupplyItems");
        ActorColumns.Map(b);
        b.Property(x => x.Name).HasMaxLength(120).IsRequired();
        b.Property(x => x.UnitOfCount).HasMaxLength(60).IsRequired();
        b.Property(x => x.Vendor).HasMaxLength(120);
        b.Property(x => x.CatalogNumber).HasMaxLength(60);
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public sealed class SupplyLotConfiguration : IEntityTypeConfiguration<SupplyLot>
{
    public void Configure(EntityTypeBuilder<SupplyLot> b)
    {
        b.ToTable("SupplyLots");
        ActorColumns.Map(b);
        b.Property(x => x.LotNumber).HasMaxLength(60).IsRequired();
        b.Property(x => x.HoldReason).HasMaxLength(300);
        b.HasOne(x => x.SupplyItem).WithMany().HasForeignKey(x => x.SupplyItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.SupplyItemId, x.LotNumber }).IsUnique();
    }
}

public sealed class SupplyMoveConfiguration : IEntityTypeConfiguration<SupplyMove>
{
    public void Configure(EntityTypeBuilder<SupplyMove> b)
    {
        b.ToTable("SupplyMoves");
        ActorColumns.Map(b);
        b.Property(x => x.Reason).HasMaxLength(300);
        b.Property(x => x.MovedBy).HasMaxLength(100).IsRequired();
        b.HasOne(x => x.SupplyLot).WithMany().HasForeignKey(x => x.SupplyLotId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MonitorDeviceConfiguration : IEntityTypeConfiguration<MonitorDevice>
{
    public void Configure(EntityTypeBuilder<MonitorDevice> b)
    {
        b.ToTable("MonitorDevices");
        ActorColumns.Map(b);
        b.Property(x => x.Name).HasMaxLength(120).IsRequired();
        b.HasOne(x => x.InventoryLocation).WithMany().HasForeignKey(x => x.InventoryLocationId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public sealed class TemperatureImportConfiguration : IEntityTypeConfiguration<TemperatureImport>
{
    public void Configure(EntityTypeBuilder<TemperatureImport> b)
    {
        b.ToTable("TemperatureImports");
        ActorColumns.Map(b);
        b.Property(x => x.FileName).HasMaxLength(200).IsRequired();
        b.Property(x => x.DeviceColumn).HasMaxLength(120).IsRequired();
        b.Property(x => x.TimeColumn).HasMaxLength(120).IsRequired();
        b.Property(x => x.ValueColumn).HasMaxLength(120).IsRequired();
        b.Property(x => x.ImportedBy).HasMaxLength(100).IsRequired();
    }
}

public sealed class ModificationRunConfiguration : IEntityTypeConfiguration<ModificationRun>
{
    public void Configure(EntityTypeBuilder<ModificationRun> b)
    {
        b.ToTable("ModificationRuns");
        ActorColumns.Map(b);
        b.Property(x => x.LoadNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.OperatorName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Settings).HasMaxLength(200);
        b.Property(x => x.Notes).HasMaxLength(500);
        b.Property(x => x.RecordedBy).HasMaxLength(100).IsRequired();
        b.HasOne(x => x.Equipment).WithMany().HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.EquipmentId, x.LoadNumber }).IsUnique();
    }
}

public sealed class ModificationRunUnitConfiguration : IEntityTypeConfiguration<ModificationRunUnit>
{
    public void Configure(EntityTypeBuilder<ModificationRunUnit> b)
    {
        b.ToTable("ModificationRunUnits");
        ActorColumns.Map(b);
        b.Property(x => x.Problem).HasMaxLength(500);
        b.HasOne(x => x.ModificationRun).WithMany(x => x.Units).HasForeignKey(x => x.ModificationRunId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.BloodUnit).WithMany().HasForeignKey(x => x.BloodUnitId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.UnitModification).WithMany().HasForeignKey(x => x.UnitModificationId).OnDelete(DeleteBehavior.Restrict);
    }
}
