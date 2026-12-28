using BloodBankLIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BloodBankLIS.Infrastructure.Persistence.Configurations;

public sealed class RecordNoteConfiguration : IEntityTypeConfiguration<RecordNote>
{
    public void Configure(EntityTypeBuilder<RecordNote> b)
    {
        b.ToTable("RecordNotes");
        ActorColumns.Map(b);
        b.Property(x => x.Text).HasMaxLength(500).IsRequired();
        b.Property(x => x.WrittenBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.EndedBy).HasMaxLength(100);
        b.HasIndex(x => new { x.Kind, x.RecordId });
    }
}

public sealed class AnnouncementConfiguration : IEntityTypeConfiguration<Announcement>
{
    public void Configure(EntityTypeBuilder<Announcement> b)
    {
        b.ToTable("Announcements");
        ActorColumns.Map(b);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Text).HasMaxLength(4000).IsRequired();
        b.Property(x => x.PostedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.WithdrawnBy).HasMaxLength(100);
    }
}

public sealed class AnnouncementReceiptConfiguration : IEntityTypeConfiguration<AnnouncementReceipt>
{
    public void Configure(EntityTypeBuilder<AnnouncementReceipt> b)
    {
        b.ToTable("AnnouncementReceipts");
        ActorColumns.Map(b);
        b.Property(x => x.UserName).HasMaxLength(100).IsRequired();
        b.HasOne<Announcement>().WithMany().HasForeignKey(x => x.AnnouncementId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.AnnouncementId, x.UserName }).IsUnique();
    }
}

public sealed class StaffTaskConfiguration : IEntityTypeConfiguration<StaffTask>
{
    public void Configure(EntityTypeBuilder<StaffTask> b)
    {
        b.ToTable("StaffTasks");
        ActorColumns.Map(b);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Detail).HasMaxLength(2000);
        b.Property(x => x.AssignedTo).HasMaxLength(100).IsRequired();
        b.Property(x => x.AssignedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.Link).HasMaxLength(300);
        b.Property(x => x.DoneBy).HasMaxLength(100);
        b.Property(x => x.Outcome).HasMaxLength(1000);
        b.HasIndex(x => new { x.AssignedTo, x.DoneUtc });
    }
}

public sealed class RecordFileConfiguration : IEntityTypeConfiguration<RecordFile>
{
    public void Configure(EntityTypeBuilder<RecordFile> b)
    {
        b.ToTable("RecordFiles");
        ActorColumns.Map(b);
        b.Property(x => x.FileName).HasMaxLength(200).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(120).IsRequired();
        b.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
        b.Property(x => x.Description).HasMaxLength(300);
        b.Property(x => x.AddedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.RemovedBy).HasMaxLength(100);
        b.Property(x => x.RemoveReason).HasMaxLength(500);
        b.HasIndex(x => new { x.Kind, x.RecordId });
    }
}

public sealed class RecordFileContentConfiguration : IEntityTypeConfiguration<RecordFileContent>
{
    public void Configure(EntityTypeBuilder<RecordFileContent> b)
    {
        b.ToTable("RecordFileContents");
        ActorColumns.Map(b);
        b.Property(x => x.Content).IsRequired();
        b.HasOne(x => x.File).WithMany().HasForeignKey(x => x.RecordFileId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.RecordFileId).IsUnique();
    }
}

public sealed class AccessKeyConfiguration : IEntityTypeConfiguration<AccessKey>
{
    public void Configure(EntityTypeBuilder<AccessKey> b)
    {
        b.ToTable("AccessKeys");
        ActorColumns.Map(b);
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Scope).HasMaxLength(50).IsRequired();
        b.Property(x => x.Prefix).HasMaxLength(20).IsRequired();
        b.Property(x => x.KeyHash).HasMaxLength(200).IsRequired();
        b.Property(x => x.RevokedBy).HasMaxLength(100);
        b.Property(x => x.RevokeReason).HasMaxLength(500);
        b.HasIndex(x => x.KeyHash).IsUnique();
    }
}
