using BloodBankLIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BloodBankLIS.Infrastructure.Persistence.Configurations;

public sealed class DowntimeOutageConfiguration : IEntityTypeConfiguration<DowntimeOutage>
{
    public void Configure(EntityTypeBuilder<DowntimeOutage> b)
    {
        b.ToTable("DowntimeOutages");
        ActorColumns.Map(b);
        b.Property(x => x.Description).HasMaxLength(200).IsRequired();
        b.Property(x => x.OpenedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.ClosedBy).HasMaxLength(100);
        b.Property(x => x.CloseComment).HasMaxLength(500);
    }
}

public sealed class DowntimeEntryConfiguration : IEntityTypeConfiguration<DowntimeEntry>
{
    public void Configure(EntityTypeBuilder<DowntimeEntry> b)
    {
        b.ToTable("DowntimeEntries");
        ActorColumns.Map(b);
        b.Property(x => x.FormNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.UnitNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.ScanJson).HasMaxLength(1000);
        b.Property(x => x.Mrn).HasMaxLength(50);
        b.Property(x => x.DateOfBirth).HasMaxLength(20);
        b.Property(x => x.PerformedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.SecondVerifier).HasMaxLength(100);
        b.Property(x => x.Location).HasMaxLength(100);
        b.Property(x => x.Comment).HasMaxLength(500);
        b.Property(x => x.OverrideReason).HasMaxLength(500);
        b.Property(x => x.AuthorizedBy).HasMaxLength(100);
        b.Property(x => x.ReturnReason).HasMaxLength(300);
        b.Property(x => x.VolumeTransfused).HasPrecision(9, 2);
        b.Property(x => x.EnteredBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.Problem).HasMaxLength(1000);
        b.Property(x => x.CheckedBy).HasMaxLength(100);
        b.Property(x => x.SetAsideReason).HasMaxLength(500);
        b.HasOne(x => x.Outage).WithMany().HasForeignKey(x => x.OutageId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Issue>().WithMany().HasForeignKey(x => x.IssueId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PreparationTaskConfiguration : IEntityTypeConfiguration<PreparationTask>
{
    public void Configure(EntityTypeBuilder<PreparationTask> b)
    {
        b.ToTable("PreparationTasks");
        ActorColumns.Map(b);
        b.Property(x => x.Comment).HasMaxLength(500);
        b.Property(x => x.RequestedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.StartedBy).HasMaxLength(100);
        b.Property(x => x.CancelledBy).HasMaxLength(100);
        b.Property(x => x.CancelReason).HasMaxLength(500);
        b.HasOne<BloodUnit>().WithMany().HasForeignKey(x => x.BloodUnitId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.RequestedUtc);
    }
}

public sealed class OverrideReviewConfiguration : IEntityTypeConfiguration<OverrideReview>
{
    public void Configure(EntityTypeBuilder<OverrideReview> b)
    {
        b.ToTable("OverrideReviews");
        ActorColumns.Map(b);
        b.Property(x => x.Comment).HasMaxLength(1000);
        b.Property(x => x.ReviewedBy).HasMaxLength(100).IsRequired();
        b.HasOne<Override>().WithMany().HasForeignKey(x => x.OverrideId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Deviation>().WithMany().HasForeignKey(x => x.DeviationId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.OverrideId).IsUnique();
    }
}
