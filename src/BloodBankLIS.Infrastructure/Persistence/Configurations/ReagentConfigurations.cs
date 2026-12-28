using BloodBankLIS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BloodBankLIS.Infrastructure.Persistence.Configurations;

public sealed class ReagentConfiguration : IEntityTypeConfiguration<Reagent>
{
    public void Configure(EntityTypeBuilder<Reagent> b) => b.Property(x => x.QcControls).HasMaxLength(300);
}

public sealed class ReagentDailyQcConfiguration : IEntityTypeConfiguration<ReagentDailyQc>
{
    public void Configure(EntityTypeBuilder<ReagentDailyQc> b) => b.Property(x => x.Control).HasMaxLength(100);
}
