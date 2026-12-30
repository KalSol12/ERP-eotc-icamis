using EotcIcamis.ParishRegistry.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EotcIcamis.Infrastructure.Persistence.Configurations.ParishRegistry;

public sealed class ParishPersonConfiguration : IEntityTypeConfiguration<ParishPerson>
{
    public void Configure(EntityTypeBuilder<ParishPerson> builder)
    {
        builder.ToTable("people", ParishRegistryDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.FirstName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.FatherName).HasMaxLength(200);
        builder.Property(x => x.GrandfatherName).HasMaxLength(200);
        builder.Property(x => x.FullName).HasMaxLength(400).IsRequired();
        builder.Property(x => x.FullNameAm).HasMaxLength(400);
        builder.Property(x => x.NationalId).HasMaxLength(50);
        builder.Property(x => x.Phone).HasMaxLength(256);
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.Gender).HasMaxLength(20);
        builder.HasIndex(x => new { x.ChurchId, x.Code }).IsUnique();
        // A national ID identifies a person uniquely within a church, so it prevents double registration.
        builder.HasIndex(x => new { x.ChurchId, x.NationalId }).IsUnique().HasFilter("\"NationalId\" IS NOT NULL");
        builder.HasIndex(x => new { x.ChurchId, x.FullName });
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });
    }
}

public sealed class HouseholdConfiguration : IEntityTypeConfiguration<Household>
{
    public void Configure(EntityTypeBuilder<Household> builder)
    {
        builder.ToTable("households", ParishRegistryDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.HouseholdNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(500);
        builder.Property(x => x.City).HasMaxLength(100);
        builder.Property(x => x.SubCity).HasMaxLength(100);
        builder.Property(x => x.Kebele).HasMaxLength(100);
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
        builder.Property(x => x.Reason).HasMaxLength(500);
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
        // A person belongs to one household only, so this also blocks the same person joining a second family.
        builder.HasIndex(x => new { x.ChurchId, x.PersonId }).IsUnique();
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
        builder.Property(x => x.ChristianName).HasMaxLength(200);
        builder.Property(x => x.ConfessorName).HasMaxLength(200);
        builder.Property(x => x.ContactPhone).HasMaxLength(50);
        builder.Property(x => x.LegacySerialNumber).HasMaxLength(50);
        builder.Property(x => x.CorrectionReason).HasMaxLength(2000);
        builder.Property(x => x.Notes).HasMaxLength(4000);
        builder.HasIndex(x => new { x.ChurchId, x.EntryNumber }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.PersonId, x.EventDate });
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });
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

public sealed class ParishMemberProfileConfiguration : IEntityTypeConfiguration<ParishMemberProfile>
{
    public void Configure(EntityTypeBuilder<ParishMemberProfile> builder)
    {
        builder.ToTable("member_profiles", ParishRegistryDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ChristianName).HasMaxLength(200);
        builder.Property(x => x.ConfessorName).HasMaxLength(200);
        builder.Property(x => x.EducationLevel).HasMaxLength(100);
        builder.Property(x => x.FieldOfStudy).HasMaxLength(200);
        builder.Property(x => x.Occupation).HasMaxLength(200);
        builder.Property(x => x.City).HasMaxLength(100);
        builder.Property(x => x.SubCity).HasMaxLength(100);
        builder.Property(x => x.Kebele).HasMaxLength(100);
        builder.Property(x => x.SecondaryPhone).HasMaxLength(50);
        builder.HasIndex(x => new { x.ChurchId, x.PersonId }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.ChristianName });
    }
}

public sealed class BaptismRegisterDetailConfiguration : IEntityTypeConfiguration<BaptismRegisterDetail>
{
    public void Configure(EntityTypeBuilder<BaptismRegisterDetail> builder)
    {
        builder.ToTable("baptism_register_details", ParishRegistryDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MotherName).HasMaxLength(200);
        builder.Property(x => x.BirthCertificateNumber).HasMaxLength(100);
        builder.HasIndex(x => new { x.ChurchId, x.SacramentEntryId }).IsUnique();
        builder.HasOne<SacramentRegisterEntry>().WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.SacramentEntryId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ConvertBaptismRegisterDetailConfiguration : IEntityTypeConfiguration<ConvertBaptismRegisterDetail>
{
    public void Configure(EntityTypeBuilder<ConvertBaptismRegisterDetail> builder)
    {
        builder.ToTable("convert_baptism_register_details", ParishRegistryDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PreviousDenomination).HasMaxLength(200);
        builder.Property(x => x.City).HasMaxLength(100);
        builder.Property(x => x.SubCity).HasMaxLength(100);
        builder.Property(x => x.Kebele).HasMaxLength(100);
        builder.HasIndex(x => new { x.ChurchId, x.SacramentEntryId }).IsUnique();
        builder.HasOne<SacramentRegisterEntry>().WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.SacramentEntryId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MarriageRegisterDetailConfiguration : IEntityTypeConfiguration<MarriageRegisterDetail>
{
    public void Configure(EntityTypeBuilder<MarriageRegisterDetail> builder)
    {
        builder.ToTable("marriage_register_details", ParishRegistryDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.GroomChristianName).HasMaxLength(200);
        builder.Property(x => x.BrideChristianName).HasMaxLength(200);
        builder.Property(x => x.MarriageCertificateNumber).HasMaxLength(100);
        builder.HasIndex(x => new { x.ChurchId, x.SacramentEntryId }).IsUnique();
        builder.HasOne<SacramentRegisterEntry>().WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.SacramentEntryId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DeathBurialRegisterDetailConfiguration : IEntityTypeConfiguration<DeathBurialRegisterDetail>
{
    public void Configure(EntityTypeBuilder<DeathBurialRegisterDetail> builder)
    {
        builder.ToTable("death_burial_register_details", ParishRegistryDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CauseOfDeath).HasMaxLength(500);
        builder.Property(x => x.NextOfKinName).HasMaxLength(200);
        builder.Property(x => x.NextOfKinRelationship).HasMaxLength(100);
        builder.Property(x => x.NextOfKinPhone).HasMaxLength(50);
        builder.HasIndex(x => new { x.ChurchId, x.SacramentEntryId }).IsUnique();
        builder.HasOne<SacramentRegisterEntry>().WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.SacramentEntryId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
