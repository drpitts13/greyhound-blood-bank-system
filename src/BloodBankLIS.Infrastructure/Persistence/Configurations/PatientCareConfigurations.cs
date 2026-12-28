using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BloodBankLIS.Infrastructure.Persistence.Configurations;

public sealed class TransfusionConsentConfiguration : IEntityTypeConfiguration<TransfusionConsent>
{
    public void Configure(EntityTypeBuilder<TransfusionConsent> b)
    {
        b.ToTable("TransfusionConsents");
        ActorColumns.Map(b);
        b.Property(x => x.Components).HasMaxLength(200).IsRequired();
        b.Property(x => x.ObtainedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.Comment).HasMaxLength(500);
        b.Property(x => x.RecordedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.EndedBy).HasMaxLength(100);
        b.Property(x => x.EndReason).HasMaxLength(500);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MaternalLinkConfiguration : IEntityTypeConfiguration<MaternalLink>
{
    public void Configure(EntityTypeBuilder<MaternalLink> b)
    {
        b.ToTable("MaternalLinks");
        ActorColumns.Map(b);
        b.Property(x => x.LinkedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.EndedBy).HasMaxLength(100);
        b.Property(x => x.EndReason).HasMaxLength(500);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.MotherPatientId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CordBloodWorkupConfiguration : IEntityTypeConfiguration<CordBloodWorkup>
{
    public void Configure(EntityTypeBuilder<CordBloodWorkup> b)
    {
        b.ToTable("CordBloodWorkups");
        ActorColumns.Map(b);
        b.Property(x => x.DatDetail).HasMaxLength(500);
        b.Property(x => x.RecordedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.CompletedBy).HasMaxLength(100);
        b.Property(x => x.VoidedBy).HasMaxLength(100);
        b.Property(x => x.VoidReason).HasMaxLength(500);
        b.Property(x => x.Comment).HasMaxLength(1000);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Specimen>().WithMany().HasForeignKey(x => x.SpecimenId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GenotypeReportConfiguration : IEntityTypeConfiguration<GenotypeReport>
{
    public void Configure(EntityTypeBuilder<GenotypeReport> b)
    {
        b.ToTable("GenotypeReports");
        ActorColumns.Map(b);
        b.Property(x => x.Laboratory).HasMaxLength(200).IsRequired();
        b.Property(x => x.ReportNumber).HasMaxLength(100).IsRequired();
        b.Property(x => x.EnteredBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.ReviewedBy).HasMaxLength(100);
        b.Property(x => x.ReviewNote).HasMaxLength(1000);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Findings).WithOne().HasForeignKey(x => x.GenotypeReportId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class GenotypeFindingConfiguration : IEntityTypeConfiguration<GenotypeFinding>
{
    public void Configure(EntityTypeBuilder<GenotypeFinding> b)
    {
        b.ToTable("GenotypeFindings");
        ActorColumns.Map(b);
        b.Property(x => x.Allele).HasMaxLength(100);
        b.HasOne<BloodAttributeDefinition>().WithMany().HasForeignKey(x => x.BloodAttributeDefinitionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PlateletResponseConfiguration : IEntityTypeConfiguration<PlateletResponse>
{
    public void Configure(EntityTypeBuilder<PlateletResponse> b)
    {
        b.ToTable("PlateletResponses");
        ActorColumns.Map(b);
        b.Property(x => x.UnitNumber).HasMaxLength(50);
        b.Property(x => x.Comment).HasMaxLength(500);
        b.Property(x => x.RecordedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.VoidedBy).HasMaxLength(100);
        b.Property(x => x.VoidReason).HasMaxLength(500);
        b.Property(x => x.CountBefore).HasPrecision(9, 2);
        b.Property(x => x.CountAfter).HasPrecision(9, 2);
        b.Property(x => x.BodySurfaceArea).HasPrecision(5, 3);
        b.Property(x => x.PlateletsGiven).HasPrecision(7, 3);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<TransfusionEvent>().WithMany().HasForeignKey(x => x.TransfusionEventId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PatientLabValueConfiguration : IEntityTypeConfiguration<PatientLabValue>
{
    public void Configure(EntityTypeBuilder<PatientLabValue> b)
    {
        b.ToTable("PatientLabValues");
        ActorColumns.Map(b);
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Unit).HasMaxLength(50);
        b.Property(x => x.MessageControlId).HasMaxLength(100);
        b.Property(x => x.RecordedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.Value).HasPrecision(18, 4);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.PatientId, x.CollectedUtc });
    }
}

public sealed class TransfusionCarePlanConfiguration : IEntityTypeConfiguration<TransfusionCarePlan>
{
    public void Configure(EntityTypeBuilder<TransfusionCarePlan> b)
    {
        b.ToTable("TransfusionCarePlans");
        ActorColumns.Map(b);
        b.Property(x => x.Reason).HasMaxLength(200).IsRequired();
        b.Property(x => x.Instructions).HasMaxLength(1000);
        b.Property(x => x.SavedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.EndedBy).HasMaxLength(100);
        b.Property(x => x.EndReason).HasMaxLength(500);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProductType>().WithMany().HasForeignKey(x => x.ProductTypeId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.NextDue);
    }
}

public sealed class AdsorptionWorkupConfiguration : IEntityTypeConfiguration<AdsorptionWorkup>
{
    public void Configure(EntityTypeBuilder<AdsorptionWorkup> b)
    {
        b.ToTable("AdsorptionWorkups");
        ActorColumns.Map(b);
        b.Property(x => x.Cells).HasMaxLength(200).IsRequired();
        b.Property(x => x.CellTreatment).HasMaxLength(200);
        b.Property(x => x.AdsorbedPlasmaResult).HasMaxLength(1000);
        b.Property(x => x.RecordedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.CompletedBy).HasMaxLength(100);
        b.Property(x => x.VoidedBy).HasMaxLength(100);
        b.Property(x => x.VoidReason).HasMaxLength(500);
        b.Property(x => x.Comment).HasMaxLength(1000);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Specimen>().WithMany().HasForeignKey(x => x.SpecimenId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SpecimenRejectionConfiguration : IEntityTypeConfiguration<SpecimenRejection>
{
    public void Configure(EntityTypeBuilder<SpecimenRejection> b)
    {
        b.ToTable("SpecimenRejections");
        ActorColumns.Map(b);
        b.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        b.Property(x => x.RejectedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.NotifiedPerson).HasMaxLength(100);
        b.Property(x => x.NotifiedBy).HasMaxLength(100);
        b.Property(x => x.ClosedBy).HasMaxLength(100);
        b.Property(x => x.CloseReason).HasMaxLength(500);
        b.HasOne<Patient>().WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Specimen>().WithMany().HasForeignKey(x => x.SpecimenId).OnDelete(DeleteBehavior.Restrict);
    }
}
