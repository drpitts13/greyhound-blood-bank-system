using BloodBankLIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BloodBankLIS.Infrastructure.Persistence.Configurations;

public sealed class UserPreferenceConfiguration : IEntityTypeConfiguration<UserPreference>
{
    public void Configure(EntityTypeBuilder<UserPreference> b)
    {
        b.ToTable("UserPreferences");
        b.Property(p => p.UserName).HasMaxLength(100).IsRequired();
        b.Property(p => p.Key).HasMaxLength(100).IsRequired();
        b.Property(p => p.Value).HasMaxLength(4000).IsRequired();
        b.Property(p => p.CreatedBy).HasMaxLength(100).IsRequired();
        b.Property(p => p.ModifiedBy).HasMaxLength(100);
        b.HasIndex(p => new { p.UserName, p.Key }).IsUnique();
    }
}

public sealed class RecentItemConfiguration : IEntityTypeConfiguration<RecentItem>
{
    public void Configure(EntityTypeBuilder<RecentItem> b)
    {
        b.ToTable("RecentItems");
        b.Property(r => r.UserName).HasMaxLength(100).IsRequired();
        b.Property(r => r.Kind).HasMaxLength(20).IsRequired();
        b.Property(r => r.CreatedBy).HasMaxLength(100).IsRequired();
        b.Property(r => r.ModifiedBy).HasMaxLength(100);
        b.HasIndex(r => new { r.UserName, r.Kind, r.RecordId }).IsUnique();
        b.HasIndex(r => new { r.UserName, r.OpenedUtc });
    }
}

public sealed class EntryDraftConfiguration : IEntityTypeConfiguration<EntryDraft>
{
    public void Configure(EntityTypeBuilder<EntryDraft> b)
    {
        b.ToTable("EntryDrafts");
        b.Property(d => d.UserName).HasMaxLength(100).IsRequired();
        b.Property(d => d.Address).HasMaxLength(400).IsRequired();
        b.Property(d => d.Title).HasMaxLength(200).IsRequired();
        b.Property(d => d.Fields).IsRequired();
        b.Property(d => d.CreatedBy).HasMaxLength(100).IsRequired();
        b.Property(d => d.ModifiedBy).HasMaxLength(100);
        b.HasIndex(d => new { d.UserName, d.Address }).IsUnique();
        b.HasIndex(d => d.TypedUtc);
    }
}
