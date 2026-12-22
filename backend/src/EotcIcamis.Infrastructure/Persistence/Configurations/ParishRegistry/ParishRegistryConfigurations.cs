using EotcIcamis.ParishRegistry.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EotcIcamis.Infrastructure.Persistence.Configurations.ParishRegistry;

public sealed class HouseholdConfiguration : IEntityTypeConfiguration<Household>
{
    public void Configure(EntityTypeBuilder<Household> builder)
    {
        builder.ToTable("households", ParishRegistryDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.HouseholdNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(500);
        builder.Property(x => x.Phone).HasMaxLength(50);
        builder.HasIndex(x => new { x.ChurchId, x.HouseholdNumber }).IsUnique();
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });
    }
}

public sealed class ParishMembershipConfiguration : IEntityTypeConfiguration<ParishMembership>
{
    public void Configure(EntityTypeBuilder<ParishMembership> builder)
    {
        builder.ToTable("memberships", ParishRegistryDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MemberNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.HasIndex(x => new { x.ChurchId, x.MemberNumber }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.PersonId, x.Status });
        builder.HasIndex(x => new { x.ChurchId, x.PersonId }, "UX_active_parish_membership")
            .IsUnique().HasFilter("\"Status\" = 0");
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });
        builder.HasOne<Household>().WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.HouseholdId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MembershipStatusEntryConfiguration : IEntityTypeConfiguration<MembershipStatusEntry>
{
    public void Configure(EntityTypeBuilder<MembershipStatusEntry> builder)
    {
        builder.ToTable("membership_status_entries", ParishRegistryDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.ChurchId, x.MembershipId, x.EffectiveDate });
        builder.HasOne<ParishMembership>().WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.MembershipId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class HouseholdMemberConfiguration : IEntityTypeConfiguration<HouseholdMember>
{
    public void Configure(EntityTypeBuilder<HouseholdMember> builder)
    {
        builder.ToTable("household_members", ParishRegistryDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.ChurchId, x.HouseholdId, x.PersonId }).IsUnique();
        builder.HasOne<Household>().WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.HouseholdId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MembershipUnitTermConfiguration : IEntityTypeConfiguration<MembershipUnitTerm>
{
    public void Configure(EntityTypeBuilder<MembershipUnitTerm> builder)
    {
        builder.ToTable("membership_unit_terms", ParishRegistryDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.ChurchId, x.MembershipId, x.OrganizationUnitId }, "UX_open_membership_unit")
            .IsUnique().HasFilter("\"EndDate\" IS NULL");
        builder.HasOne<ParishMembership>().WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.MembershipId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SacramentRegisterEntryConfiguration : IEntityTypeConfiguration<SacramentRegisterEntry>
{
    public void Configure(EntityTypeBuilder<SacramentRegisterEntry> builder)
    {
        builder.ToTable("sacrament_register_entries", ParishRegistryDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EntryNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(300);
        builder.Property(x => x.Officiant).HasMaxLength(200);
        builder.Property(x => x.CorrectionReason).HasMaxLength(2000);
        builder.Property(x => x.Notes).HasMaxLength(4000);
        builder.HasIndex(x => new { x.ChurchId, x.EntryNumber }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.PersonId, x.EventDate });
        builder.HasOne<Household>().WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.HouseholdId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SacramentRegisterEntry>().WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.CorrectsEntryId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
