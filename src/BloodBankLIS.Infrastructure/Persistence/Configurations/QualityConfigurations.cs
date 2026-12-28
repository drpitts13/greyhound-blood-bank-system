using BloodBankLIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BloodBankLIS.Infrastructure.Persistence.Configurations;

public sealed class DeviationTaskConfiguration : IEntityTypeConfiguration<DeviationTask>
{
    public void Configure(EntityTypeBuilder<DeviationTask> b)
    {
        b.ToTable("DeviationTasks");
        ActorColumns.Map(b);
        b.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        b.Property(x => x.AssignedTo).HasMaxLength(100).IsRequired();
        b.Property(x => x.CompletedBy).HasMaxLength(100);
        b.Property(x => x.CompletionNote).HasMaxLength(1000);
        b.Property(x => x.CancelReason).HasMaxLength(500);
        b.HasOne<Deviation>().WithMany().HasForeignKey(x => x.DeviationId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.DeviationId);
    }
}

public sealed class EquipmentItemConfiguration : IEntityTypeConfiguration<EquipmentItem>
{
    public void Configure(EntityTypeBuilder<EquipmentItem> b)
    {
        b.ToTable("EquipmentItems");
        ActorColumns.Map(b);
        b.Property(x => x.AssetTag).HasMaxLength(50).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.SerialNumber).HasMaxLength(100);
        b.Property(x => x.Location).HasMaxLength(200);
        b.Property(x => x.StatusReason).HasMaxLength(1500);
        b.HasIndex(x => x.AssetTag).IsUnique();
    }
}

public sealed class EquipmentTaskConfiguration : IEntityTypeConfiguration<EquipmentTask>
{
    public void Configure(EntityTypeBuilder<EquipmentTask> b)
    {
        b.ToTable("EquipmentTasks");
        ActorColumns.Map(b);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.HasOne<EquipmentItem>().WithMany().HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.EquipmentId);
    }
}

public sealed class EquipmentServiceRecordConfiguration : IEntityTypeConfiguration<EquipmentServiceRecord>
{
    public void Configure(EntityTypeBuilder<EquipmentServiceRecord> b)
    {
        b.ToTable("EquipmentServiceRecords");
        ActorColumns.Map(b);
        b.Property(x => x.Work).HasMaxLength(200).IsRequired();
        b.Property(x => x.PerformedBy).HasMaxLength(200).IsRequired();
        b.Property(x => x.Reference).HasMaxLength(200);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.Property(x => x.RecordedBy).HasMaxLength(100).IsRequired();
        b.HasOne<EquipmentItem>().WithMany().HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<EquipmentTask>().WithMany().HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.EquipmentId);
    }
}

public sealed class CompetencyDefinitionConfiguration : IEntityTypeConfiguration<CompetencyDefinition>
{
    public void Configure(EntityTypeBuilder<CompetencyDefinition> b)
    {
        b.ToTable("CompetencyDefinitions");
        ActorColumns.Map(b);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public sealed class CompetencyAssignmentConfiguration : IEntityTypeConfiguration<CompetencyAssignment>
{
    public void Configure(EntityTypeBuilder<CompetencyAssignment> b)
    {
        b.ToTable("CompetencyAssignments");
        ActorColumns.Map(b);
        b.Property(x => x.UserName).HasMaxLength(100).IsRequired();
        b.HasOne<CompetencyDefinition>().WithMany().HasForeignKey(x => x.CompetencyId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompetencyId, x.UserName }).IsUnique();
    }
}

public sealed class CompetencyRecordConfiguration : IEntityTypeConfiguration<CompetencyRecord>
{
    public void Configure(EntityTypeBuilder<CompetencyRecord> b)
    {
        b.ToTable("CompetencyRecords");
        ActorColumns.Map(b);
        b.Property(x => x.UserName).HasMaxLength(100).IsRequired();
        b.Property(x => x.AssessedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.Property(x => x.VoidedBy).HasMaxLength(100);
        b.Property(x => x.VoidReason).HasMaxLength(500);
        b.HasOne<CompetencyDefinition>().WithMany().HasForeignKey(x => x.CompetencyId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.UserName, x.CompetencyId });
    }
}

public sealed class ReagentLotComparisonConfiguration : IEntityTypeConfiguration<ReagentLotComparison>
{
    public void Configure(EntityTypeBuilder<ReagentLotComparison> b)
    {
        b.ToTable("ReagentLotComparisons");
        ActorColumns.Map(b);
        b.Property(x => x.Sample).HasMaxLength(200).IsRequired();
        b.Property(x => x.CurrentResult).HasMaxLength(200).IsRequired();
        b.Property(x => x.NewResult).HasMaxLength(200).IsRequired();
        b.Property(x => x.Comment).HasMaxLength(500);
        b.Property(x => x.TestedBy).HasMaxLength(100).IsRequired();
        b.HasOne<ReagentLot>().WithMany().HasForeignKey(x => x.CurrentLotId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ReagentLot>().WithMany().HasForeignKey(x => x.NewLotId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class QualityTargetConfiguration : IEntityTypeConfiguration<QualityTarget>
{
    public void Configure(EntityTypeBuilder<QualityTarget> b)
    {
        b.ToTable("QualityTargets");
        ActorColumns.Map(b);
        b.Property(x => x.Target).HasPrecision(12, 2);
        b.HasIndex(x => x.Indicator).IsUnique();
    }
}

public sealed class HemovigilanceTermConfiguration : IEntityTypeConfiguration<HemovigilanceTerm>
{
    public void Configure(EntityTypeBuilder<HemovigilanceTerm> b)
    {
        b.ToTable("HemovigilanceTerms");
        ActorColumns.Map(b);
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.HasIndex(x => new { x.Kind, x.Code }).IsUnique();
    }
}

public sealed class ReportScheduleConfiguration : IEntityTypeConfiguration<ReportSchedule>
{
    public void Configure(EntityTypeBuilder<ReportSchedule> b)
    {
        // Named before the facility had its own clock. The value is an hour on that clock.
        b.Property(x => x.Hour).HasColumnName("HourUtc");
        b.ToTable("ReportSchedules");
        ActorColumns.Map(b);
        b.Property(x => x.Format).HasMaxLength(10).IsRequired();
        // No foreign key: a report can be deleted, and the schedule then says so instead of stopping the delete.
        b.HasIndex(x => new { x.IsActive, x.NextRunUtc });
    }
}

public sealed class StoredReportConfiguration : IEntityTypeConfiguration<StoredReport>
{
    public void Configure(EntityTypeBuilder<StoredReport> b)
    {
        b.ToTable("StoredReports");
        ActorColumns.Map(b);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.FileName).HasMaxLength(200).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        b.Property(x => x.RunBy).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.Kind, x.ScheduleId, x.RunUtc });
    }
}

public sealed class AuditChainCheckConfiguration : IEntityTypeConfiguration<AuditChainCheck>
{
    public void Configure(EntityTypeBuilder<AuditChainCheck> b)
    {
        b.ToTable("AuditChainChecks");
        ActorColumns.Map(b);
        b.Property(x => x.CheckedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.Message).HasMaxLength(500).IsRequired();
        b.Property(x => x.TipHash).HasMaxLength(64);
    }
}
