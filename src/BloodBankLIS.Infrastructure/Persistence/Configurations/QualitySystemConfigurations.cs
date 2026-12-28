using BloodBankLIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BloodBankLIS.Infrastructure.Persistence.Configurations;

public sealed class ProcedureConfiguration : IEntityTypeConfiguration<Procedure>
{
    public void Configure(EntityTypeBuilder<Procedure> b)
    {
        b.ToTable("Procedures");
        ActorColumns.Map(b);
        b.Property(x => x.Number).HasMaxLength(40).IsRequired();
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Category).HasMaxLength(100);
        b.HasIndex(x => x.Number).IsUnique();
    }
}

public sealed class ProcedureVersionConfiguration : IEntityTypeConfiguration<ProcedureVersion>
{
    public void Configure(EntityTypeBuilder<ProcedureVersion> b)
    {
        b.ToTable("ProcedureVersions");
        ActorColumns.Map(b);
        b.Property(x => x.Label).HasMaxLength(40).IsRequired();
        b.Property(x => x.ChangeSummary).HasMaxLength(1000).IsRequired();
        b.Property(x => x.AddedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.ApprovedBy).HasMaxLength(100);
        b.Property(x => x.ReviewedBy).HasMaxLength(100);
        b.Property(x => x.WithdrawnBy).HasMaxLength(100);
        b.Property(x => x.WithdrawReason).HasMaxLength(500);
        b.HasOne(x => x.Procedure).WithMany().HasForeignKey(x => x.ProcedureId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.File).WithMany().HasForeignKey(x => x.RecordFileId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ProcedureId, x.Label }).IsUnique();
    }
}

public sealed class ProcedureReaderConfiguration : IEntityTypeConfiguration<ProcedureReader>
{
    public void Configure(EntityTypeBuilder<ProcedureReader> b)
    {
        b.ToTable("ProcedureReaders");
        ActorColumns.Map(b);
        b.Property(x => x.UserName).HasMaxLength(100).IsRequired();
        b.HasOne(x => x.Procedure).WithMany().HasForeignKey(x => x.ProcedureId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ProcedureId, x.UserName }).IsUnique();
    }
}

public sealed class ProcedureReceiptConfiguration : IEntityTypeConfiguration<ProcedureReceipt>
{
    public void Configure(EntityTypeBuilder<ProcedureReceipt> b)
    {
        b.ToTable("ProcedureReceipts");
        ActorColumns.Map(b);
        b.Property(x => x.UserName).HasMaxLength(100).IsRequired();
        b.HasOne(x => x.Version).WithMany().HasForeignKey(x => x.ProcedureVersionId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ProcedureVersionId, x.UserName }).IsUnique();
    }
}

public sealed class ProficiencySurveyConfiguration : IEntityTypeConfiguration<ProficiencySurvey>
{
    public void Configure(EntityTypeBuilder<ProficiencySurvey> b)
    {
        b.ToTable("ProficiencySurveys");
        ActorColumns.Map(b);
        b.Property(x => x.Provider).HasMaxLength(120).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.Property(x => x.SubmittedBy).HasMaxLength(100);
        b.Property(x => x.EvaluatedBy).HasMaxLength(100);
    }
}

public sealed class ProficiencyResultConfiguration : IEntityTypeConfiguration<ProficiencyResult>
{
    public void Configure(EntityTypeBuilder<ProficiencyResult> b)
    {
        b.ToTable("ProficiencyResults");
        ActorColumns.Map(b);
        b.Property(x => x.Sample).HasMaxLength(60).IsRequired();
        b.Property(x => x.TestName).HasMaxLength(120).IsRequired();
        b.Property(x => x.TestedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.Result).HasMaxLength(200);
        b.Property(x => x.Expected).HasMaxLength(200);
        b.Property(x => x.EvaluationNote).HasMaxLength(500);
        b.HasOne(x => x.Survey).WithMany().HasForeignKey(x => x.ProficiencySurveyId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ProficiencySurveyId, x.Sample, x.TestName }).IsUnique();
    }
}

public sealed class InspectionFormConfiguration : IEntityTypeConfiguration<InspectionForm>
{
    public void Configure(EntityTypeBuilder<InspectionForm> b)
    {
        b.ToTable("InspectionForms");
        ActorColumns.Map(b);
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.HasIndex(x => x.Name).IsUnique();
    }
}

public sealed class InspectionQuestionConfiguration : IEntityTypeConfiguration<InspectionQuestion>
{
    public void Configure(EntityTypeBuilder<InspectionQuestion> b)
    {
        b.ToTable("InspectionQuestions");
        ActorColumns.Map(b);
        b.Property(x => x.Text).HasMaxLength(500).IsRequired();
        b.HasOne(x => x.Form).WithMany().HasForeignKey(x => x.InspectionFormId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InspectionConfiguration : IEntityTypeConfiguration<Inspection>
{
    public void Configure(EntityTypeBuilder<Inspection> b)
    {
        b.ToTable("Inspections");
        ActorColumns.Map(b);
        b.Property(x => x.Area).HasMaxLength(120);
        b.Property(x => x.StartedBy).HasMaxLength(100).IsRequired();
        b.Property(x => x.FinishedBy).HasMaxLength(100);
        b.Property(x => x.CancelReason).HasMaxLength(500);
        b.HasOne(x => x.Form).WithMany().HasForeignKey(x => x.InspectionFormId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InspectionAnswerConfiguration : IEntityTypeConfiguration<InspectionAnswer>
{
    public void Configure(EntityTypeBuilder<InspectionAnswer> b)
    {
        b.ToTable("InspectionAnswers");
        ActorColumns.Map(b);
        b.Property(x => x.Question).HasMaxLength(500).IsRequired();
        b.Property(x => x.Note).HasMaxLength(1000);
        b.HasOne(x => x.Inspection).WithMany().HasForeignKey(x => x.InspectionId).OnDelete(DeleteBehavior.Restrict);
    }
}
