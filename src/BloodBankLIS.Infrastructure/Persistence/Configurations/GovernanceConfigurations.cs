using BloodBankLIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BloodBankLIS.Infrastructure.Persistence.Configurations;

public sealed class HeldChangeConfiguration : IEntityTypeConfiguration<HeldChange>
{
    public void Configure(EntityTypeBuilder<HeldChange> b)
    {
        b.ToTable("HeldChanges");
        ActorColumns.Map(b);
        b.Property(x => x.Area).HasMaxLength(60).IsRequired();
        b.Property(x => x.Title).HasMaxLength(300).IsRequired();
        b.Property(x => x.ActionName).HasMaxLength(60).IsRequired();
        b.Property(x => x.Method).HasMaxLength(10).IsRequired();
        b.Property(x => x.Path).HasMaxLength(300).IsRequired();
        b.Property(x => x.Reason).HasMaxLength(1000);
        b.Property(x => x.RequestedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.DecidedBy).HasMaxLength(100);
        b.Property(x => x.DecisionReason).HasMaxLength(500);
        b.HasIndex(x => x.State);
    }
}

public sealed class SetupSignOffConfiguration : IEntityTypeConfiguration<SetupSignOff>
{
    public void Configure(EntityTypeBuilder<SetupSignOff> b)
    {
        b.ToTable("SetupSignOffs");
        ActorColumns.Map(b);
        b.Property(x => x.ItemKey).HasMaxLength(60).IsRequired();
        b.Property(x => x.Note).HasMaxLength(500);
        b.Property(x => x.AnsweredBy).HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.ItemKey).IsUnique();
    }
}

public sealed class RestoreTestConfiguration : IEntityTypeConfiguration<RestoreTest>
{
    public void Configure(EntityTypeBuilder<RestoreTest> b)
    {
        b.ToTable("RestoreTests");
        ActorColumns.Map(b);
        b.Property(x => x.Trigger).HasMaxLength(20).IsRequired();
        b.Property(x => x.RequestedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.Detail).HasMaxLength(2000).IsRequired();
        b.HasOne(x => x.Backup).WithMany().HasForeignKey(x => x.DatabaseBackupId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ChartAccessConfiguration : IEntityTypeConfiguration<ChartAccess>
{
    public void Configure(EntityTypeBuilder<ChartAccess> b)
    {
        b.ToTable("ChartAccesses");
        ActorColumns.Map(b);
        b.Property(x => x.UserName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Workstation).HasMaxLength(100);
        b.HasOne(x => x.Patient).WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.PatientId, x.OpenedUtc });
        b.HasIndex(x => new { x.UserName, x.OpenedUtc });
    }
}

public sealed class AccessReviewConfiguration : IEntityTypeConfiguration<AccessReview>
{
    public void Configure(EntityTypeBuilder<AccessReview> b)
    {
        b.ToTable("AccessReviews");
        ActorColumns.Map(b);
        b.Property(x => x.StartedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.FinishedBy).HasMaxLength(100);
        b.Property(x => x.CancelReason).HasMaxLength(500);
    }
}

public sealed class AccessReviewItemConfiguration : IEntityTypeConfiguration<AccessReviewItem>
{
    public void Configure(EntityTypeBuilder<AccessReviewItem> b)
    {
        b.ToTable("AccessReviewItems");
        ActorColumns.Map(b);
        b.Property(x => x.UserName).HasMaxLength(100).IsRequired();
        b.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
        b.Property(x => x.Roles).HasMaxLength(1000).IsRequired();
        b.Property(x => x.Note).HasMaxLength(500);
        b.Property(x => x.DecidedBy).HasMaxLength(100);
        b.HasOne(x => x.Review).WithMany(x => x.Items).HasForeignKey(x => x.AccessReviewId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.AccessReviewId, x.UserId }).IsUnique();
    }
}
