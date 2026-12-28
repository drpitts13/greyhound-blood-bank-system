using BloodBankLIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BloodBankLIS.Infrastructure.Persistence.Configurations;

public sealed class MtpPackDefinitionConfiguration : IEntityTypeConfiguration<MtpPackDefinition>
{
    public void Configure(EntityTypeBuilder<MtpPackDefinition> b)
    {
        b.ToTable("MtpPackDefinitions");
        ActorColumns.Map(b);
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Comment).HasMaxLength(500);
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public sealed class MassiveTransfusionEventConfiguration : IEntityTypeConfiguration<MassiveTransfusionEvent>
{
    public void Configure(EntityTypeBuilder<MassiveTransfusionEvent> b)
    {
        b.ToTable("MassiveTransfusionEvents");
        ActorColumns.Map(b);
        b.Property(x => x.StartedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.Location).HasMaxLength(200).IsRequired();
        b.Property(x => x.Contact).HasMaxLength(200);
        b.Property(x => x.EndedBy).HasMaxLength(100);
        b.Property(x => x.EndReason).HasMaxLength(500);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.EndedUtc);
    }
}

public sealed class MtpRoundConfiguration : IEntityTypeConfiguration<MtpRound>
{
    public void Configure(EntityTypeBuilder<MtpRound> b)
    {
        b.ToTable("MtpRounds");
        ActorColumns.Map(b);
        b.Property(x => x.PackName).HasMaxLength(100).IsRequired();
        b.Property(x => x.RequestedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.ReadyBy).HasMaxLength(100);
        b.Property(x => x.SentBy).HasMaxLength(100);
        b.Property(x => x.CancelReason).HasMaxLength(500);
        b.HasOne<MassiveTransfusionEvent>().WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.EventId, x.Number }).IsUnique();
    }
}

public sealed class BloodPickupRequestConfiguration : IEntityTypeConfiguration<BloodPickupRequest>
{
    public void Configure(EntityTypeBuilder<BloodPickupRequest> b)
    {
        b.ToTable("BloodPickupRequests");
        ActorColumns.Map(b);
        b.Property(x => x.RequestedBy).HasMaxLength(200).IsRequired();
        b.Property(x => x.Destination).HasMaxLength(200).IsRequired();
        b.Property(x => x.ReadyBy).HasMaxLength(100);
        b.Property(x => x.PickedUpBy).HasMaxLength(200);
        b.Property(x => x.Comment).HasMaxLength(500);
        b.Property(x => x.CancelReason).HasMaxLength(500);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductType>().WithMany().HasForeignKey(x => x.ProductTypeId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.Status, x.RequestedUtc });
    }
}

public sealed class TransportCoolerConfiguration : IEntityTypeConfiguration<TransportCooler>
{
    public void Configure(EntityTypeBuilder<TransportCooler> b)
    {
        b.ToTable("TransportCoolers");
        ActorColumns.Map(b);
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.Property(x => x.Description).HasMaxLength(200);
        b.Property(x => x.HoldHours).HasPrecision(6, 2);
        b.HasIndex(x => x.Code).IsUnique();
    }
}

public sealed class CoolerTripConfiguration : IEntityTypeConfiguration<CoolerTrip>
{
    public void Configure(EntityTypeBuilder<CoolerTrip> b)
    {
        b.ToTable("CoolerTrips");
        ActorColumns.Map(b);
        b.Property(x => x.Destination).HasMaxLength(200).IsRequired();
        b.Property(x => x.SentBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.ReturnedBy).HasMaxLength(100);
        b.Property(x => x.Comment).HasMaxLength(500);
        b.HasOne<TransportCooler>().WithMany().HasForeignKey(x => x.CoolerId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CoolerId, x.ReturnedUtc });
    }
}

public sealed class TransfusionVitalConfiguration : IEntityTypeConfiguration<TransfusionVital>
{
    public void Configure(EntityTypeBuilder<TransfusionVital> b)
    {
        b.ToTable("TransfusionVitals");
        ActorColumns.Map(b);
        b.Property(x => x.Comment).HasMaxLength(500);
        b.Property(x => x.RecordedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.VoidedBy).HasMaxLength(100);
        b.Property(x => x.VoidReason).HasMaxLength(500);
        b.HasOne<Issue>().WithMany().HasForeignKey(x => x.IssueId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.TemperatureC).HasPrecision(4, 1);
        b.HasIndex(x => new { x.IssueId, x.MeasuredUtc });
    }
}

public sealed class InventoryCountConfiguration : IEntityTypeConfiguration<InventoryCount>
{
    public void Configure(EntityTypeBuilder<InventoryCount> b)
    {
        b.ToTable("InventoryCounts");
        ActorColumns.Map(b);
        b.Property(x => x.StartedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.ClosedBy).HasMaxLength(100);
        b.Property(x => x.Comment).HasMaxLength(1000);
        b.HasOne<InventoryLocation>().WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.LocationId, x.ClosedUtc });
    }
}

public sealed class InventoryCountScanConfiguration : IEntityTypeConfiguration<InventoryCountScan>
{
    public void Configure(EntityTypeBuilder<InventoryCountScan> b)
    {
        b.ToTable("InventoryCountScans");
        ActorColumns.Map(b);
        b.Property(x => x.Text).HasMaxLength(100).IsRequired();
        b.Property(x => x.ScannedBy).HasMaxLength(100).IsRequired();
        b.HasOne<InventoryCount>().WithMany().HasForeignKey(x => x.CountId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<BloodUnit>().WithMany().HasForeignKey(x => x.BloodProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.CountId);
    }
}

public sealed class InventoryCountLineConfiguration : IEntityTypeConfiguration<InventoryCountLine>
{
    public void Configure(EntityTypeBuilder<InventoryCountLine> b)
    {
        b.ToTable("InventoryCountLines");
        ActorColumns.Map(b);
        b.Property(x => x.UnitText).HasMaxLength(100).IsRequired();
        b.Property(x => x.Detail).HasMaxLength(300);
        b.HasOne<InventoryCount>().WithMany().HasForeignKey(x => x.CountId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<BloodUnit>().WithMany().HasForeignKey(x => x.BloodProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.CountId);
    }
}

public sealed class DerivativeProductConfiguration : IEntityTypeConfiguration<DerivativeProduct>
{
    public void Configure(EntityTypeBuilder<DerivativeProduct> b)
    {
        b.ToTable("DerivativeProducts");
        ActorColumns.Map(b);
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.UnitOfIssue).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
    }
}

public sealed class DerivativeLotConfiguration : IEntityTypeConfiguration<DerivativeLot>
{
    public void Configure(EntityTypeBuilder<DerivativeLot> b)
    {
        b.ToTable("DerivativeLots");
        ActorColumns.Map(b);
        b.Property(x => x.LotNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.Manufacturer).HasMaxLength(200);
        b.Property(x => x.HoldReason).HasMaxLength(500);
        b.HasOne<DerivativeProduct>().WithMany().HasForeignKey(x => x.DerivativeProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.DerivativeProductId, x.LotNumber }).IsUnique();
    }
}

public sealed class DerivativeDispenseConfiguration : IEntityTypeConfiguration<DerivativeDispense>
{
    public void Configure(EntityTypeBuilder<DerivativeDispense> b)
    {
        b.ToTable("DerivativeDispenses");
        ActorColumns.Map(b);
        b.Property(x => x.DispensedTo).HasMaxLength(200).IsRequired();
        b.Property(x => x.DispensedBy).HasMaxLength(100).IsRequired();
        b.HasOne<DerivativeLot>().WithMany().HasForeignKey(x => x.LotId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.LotId);
    }
}

public sealed class DerivativeMoveConfiguration : IEntityTypeConfiguration<DerivativeMove>
{
    public void Configure(EntityTypeBuilder<DerivativeMove> b)
    {
        b.ToTable("DerivativeMoves");
        ActorColumns.Map(b);
        b.Property(x => x.Reason).HasMaxLength(500);
        b.Property(x => x.MovedBy).HasMaxLength(100).IsRequired();
        b.HasOne(x => x.Lot).WithMany().HasForeignKey(x => x.LotId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Dispense).WithMany().HasForeignKey(x => x.DispenseId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.LotId);
    }
}
