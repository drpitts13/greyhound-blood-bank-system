using BloodBankLIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BloodBankLIS.Infrastructure.Persistence.Configurations;

public sealed class PatientTransplantConfiguration : IEntityTypeConfiguration<PatientTransplant>
{
    public void Configure(EntityTypeBuilder<PatientTransplant> b)
    {
        b.ToTable("PatientTransplants");
        b.Property(t => t.PhaseSetBy).HasMaxLength(100).IsRequired();
        b.Property(t => t.Reason).HasMaxLength(500).IsRequired();
        b.Property(t => t.CreatedBy).HasMaxLength(100).IsRequired();
        b.Property(t => t.ModifiedBy).HasMaxLength(100);
        b.Ignore(t => t.RecipientType);
        b.Ignore(t => t.DonorType);
        b.HasOne<Patient>().WithMany().HasForeignKey(t => t.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(t => new { t.PatientId, t.IsActive });
    }
}

public sealed class DuplicatePatientReviewConfiguration : IEntityTypeConfiguration<DuplicatePatientReview>
{
    public void Configure(EntityTypeBuilder<DuplicatePatientReview> b)
    {
        b.ToTable("DuplicatePatientReviews");
        b.Property(r => r.Reason).HasMaxLength(500).IsRequired();
        b.Property(r => r.ReviewedBy).HasMaxLength(100).IsRequired();
        b.Property(r => r.CreatedBy).HasMaxLength(100).IsRequired();
        b.Property(r => r.ModifiedBy).HasMaxLength(100);
        b.HasIndex(r => new { r.FirstPatientId, r.SecondPatientId }).IsUnique();
    }
}

public sealed class HistoricalImportRowConfiguration : IEntityTypeConfiguration<HistoricalImportRow>
{
    public void Configure(EntityTypeBuilder<HistoricalImportRow> b)
    {
        b.ToTable("HistoricalImportRows");
        b.Property(r => r.BatchName).HasMaxLength(100).IsRequired();
        b.Property(r => r.MedicalRecordNumber).HasMaxLength(50).IsRequired();
        b.Property(r => r.LastName).HasMaxLength(100).IsRequired();
        b.Property(r => r.FirstName).HasMaxLength(100).IsRequired();
        b.Property(r => r.DateOfBirth).HasMaxLength(30).IsRequired();
        b.Property(r => r.Sex).HasMaxLength(20);
        b.Property(r => r.AboRh).HasMaxLength(30);
        b.Property(r => r.Antibodies).HasMaxLength(1000);
        b.Property(r => r.Requirements).HasMaxLength(1000);
        b.Property(r => r.Comment).HasMaxLength(1000);
        b.Property(r => r.UploadedBy).HasMaxLength(100).IsRequired();
        b.Property(r => r.ReviewedBy).HasMaxLength(100);
        b.Property(r => r.ReviewReason).HasMaxLength(500);
        b.Property(r => r.CreatedBy).HasMaxLength(100).IsRequired();
        b.Property(r => r.ModifiedBy).HasMaxLength(100);
        b.HasIndex(r => new { r.Status, r.BatchName });
    }
}
