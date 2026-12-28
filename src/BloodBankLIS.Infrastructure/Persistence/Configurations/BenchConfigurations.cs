using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BloodBankLIS.Infrastructure.Persistence.Configurations;

internal static class ActorColumns
{
    public static void Map<T>(EntityTypeBuilder<T> b) where T : BaseEntity
    {
        b.Property(t => t.CreatedBy).HasMaxLength(100).IsRequired();
        b.Property(t => t.ModifiedBy).HasMaxLength(100);
    }
}

public sealed class BenchAssignmentConfiguration : IEntityTypeConfiguration<BenchAssignment>
{
    public void Configure(EntityTypeBuilder<BenchAssignment> b)
    {
        b.ToTable("BenchAssignments");
        ActorColumns.Map(b);
        b.Property(a => a.AssignedTo).HasMaxLength(100);
        b.Property(a => a.AssignedBy).HasMaxLength(100).IsRequired();
        b.HasOne<OrderLine>().WithMany().HasForeignKey(a => a.OrderLineId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(a => a.OrderLineId).IsUnique();
    }
}

public sealed class AntibodyTiterConfiguration : IEntityTypeConfiguration<AntibodyTiter>
{
    public void Configure(EntityTypeBuilder<AntibodyTiter> b)
    {
        b.ToTable("AntibodyTiters");
        ActorColumns.Map(b);
        b.Property(t => t.AntibodyName).HasMaxLength(100).IsRequired();
        b.Property(t => t.Method).HasMaxLength(100);
        b.Property(t => t.RecordedBy).HasMaxLength(100).IsRequired();
        b.Property(t => t.Comment).HasMaxLength(500);
        b.Property(t => t.VoidedBy).HasMaxLength(100);
        b.Property(t => t.VoidReason).HasMaxLength(500);
        b.HasOne<Patient>().WithMany().HasForeignKey(t => t.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Specimen>().WithMany().HasForeignKey(t => t.SpecimenId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(t => new { t.PatientId, t.TestedUtc });
    }
}

public sealed class ReferenceSendOutConfiguration : IEntityTypeConfiguration<ReferenceSendOut>
{
    public void Configure(EntityTypeBuilder<ReferenceSendOut> b)
    {
        b.ToTable("ReferenceSendOuts");
        ActorColumns.Map(b);
        b.Property(s => s.LaboratoryName).HasMaxLength(200).IsRequired();
        b.Property(s => s.TestsRequested).HasMaxLength(500).IsRequired();
        b.Property(s => s.SentBy).HasMaxLength(100).IsRequired();
        b.Property(s => s.TrackingNumber).HasMaxLength(100);
        b.Property(s => s.ReferenceNumber).HasMaxLength(100);
        b.Property(s => s.ResultText).HasMaxLength(4000);
        b.Property(s => s.ResultRecordedBy).HasMaxLength(100);
        b.Property(s => s.CancelReason).HasMaxLength(500);
        b.HasOne<Patient>().WithMany().HasForeignKey(s => s.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Specimen>().WithMany().HasForeignKey(s => s.SpecimenId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(s => new { s.Status, s.DueUtc });
    }
}

public sealed class SpecimenStorageConfiguration : IEntityTypeConfiguration<SpecimenStorage>
{
    public void Configure(EntityTypeBuilder<SpecimenStorage> b)
    {
        b.ToTable("SpecimenStorage");
        ActorColumns.Map(b);
        b.Property(s => s.Rack).HasMaxLength(50).IsRequired();
        b.Property(s => s.Position).HasMaxLength(20).IsRequired();
        b.Property(s => s.StoredBy).HasMaxLength(100).IsRequired();
        b.Property(s => s.RetrievedBy).HasMaxLength(100);
        b.Property(s => s.DiscardedBy).HasMaxLength(100);
        b.HasOne<Specimen>().WithMany().HasForeignKey(s => s.SpecimenId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(s => s.SpecimenId).IsUnique();
        b.HasIndex(s => new { s.Rack, s.Position });
    }
}

public sealed class CriticalResultDefinitionConfiguration : IEntityTypeConfiguration<CriticalResultDefinition>
{
    public void Configure(EntityTypeBuilder<CriticalResultDefinition> b)
    {
        b.ToTable("CriticalResultDefinitions");
        ActorColumns.Map(b);
        b.Property(d => d.Name).HasMaxLength(100).IsRequired();
        b.Property(d => d.TestCode).HasMaxLength(50);
        b.Property(d => d.ResultText).HasMaxLength(200);
        b.HasIndex(d => d.Name).IsUnique();
    }
}

public sealed class CriticalResultNoticeConfiguration : IEntityTypeConfiguration<CriticalResultNotice>
{
    public void Configure(EntityTypeBuilder<CriticalResultNotice> b)
    {
        b.ToTable("CriticalResultNotices");
        ActorColumns.Map(b);
        b.Property(n => n.SourceType).HasMaxLength(50).IsRequired();
        b.Property(n => n.RuleName).HasMaxLength(100).IsRequired();
        b.Property(n => n.PersonNotified).HasMaxLength(200);
        b.Property(n => n.NotifiedBy).HasMaxLength(100).IsRequired();
        b.Property(n => n.Comment).HasMaxLength(500);
        b.HasOne<Patient>().WithMany().HasForeignKey(n => n.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(n => new { n.SourceType, n.SourceId });
        b.HasIndex(n => n.NotifiedUtc);
    }
}

public sealed class OrderSetConfiguration : IEntityTypeConfiguration<OrderSet>
{
    public void Configure(EntityTypeBuilder<OrderSet> b)
    {
        b.ToTable("OrderSets");
        ActorColumns.Map(b);
        b.Property(s => s.Name).HasMaxLength(100).IsRequired();
        b.Property(s => s.TestCodes).HasMaxLength(1000).IsRequired();
        b.Property(s => s.ProductCodes).HasMaxLength(1000).IsRequired();
        b.Property(s => s.Comment).HasMaxLength(500);
        b.HasIndex(s => s.Name).IsUnique();
    }
}

public sealed class SurgicalCaseConfiguration : IEntityTypeConfiguration<SurgicalCase>
{
    public void Configure(EntityTypeBuilder<SurgicalCase> b)
    {
        b.ToTable("SurgicalCases");
        ActorColumns.Map(b);
        b.Property(c => c.ProcedureName).HasMaxLength(200).IsRequired();
        b.Property(c => c.Location).HasMaxLength(100);
        b.Property(c => c.Surgeon).HasMaxLength(200);
        b.Property(c => c.Comment).HasMaxLength(500);
        b.Property(c => c.CancelReason).HasMaxLength(500);
        b.HasOne<Patient>().WithMany().HasForeignKey(c => c.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductType>().WithMany().HasForeignKey(c => c.ProductTypeId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(c => new { c.Status, c.ScheduledUtc });
    }
}
