using EotcIcamis.Platform.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EotcIcamis.Infrastructure.Persistence.Configurations.Platform;

public class NumberSequenceConfiguration : IEntityTypeConfiguration<NumberSequence>
{
    public void Configure(EntityTypeBuilder<NumberSequence> builder)
    {
        builder.ToTable("number_sequences", PlatformDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DocumentType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.FiscalYear).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Prefix).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => new { x.ChurchId, x.DocumentType, x.FiscalYear }).IsUnique();
    }
}

public class FiscalPeriodConfiguration : IEntityTypeConfiguration<FiscalPeriod>
{
    public void Configure(EntityTypeBuilder<FiscalPeriod> builder)
    {
        builder.ToTable("fiscal_periods", PlatformDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.FiscalYear).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.ChurchId, x.FiscalYear }).IsUnique();
        builder.Ignore(x => x.IsOpenForPosting);
    }
}
