using EotcIcamis.Organization.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EotcIcamis.Infrastructure.Persistence.Configurations.Organization;

/// <summary>
/// Fluent mappings for the organization module. Every unique key on a tenant-scoped table is
/// composite with ChurchId (Blueprint sections 2 and 9.5).
/// </summary>
public class ChurchConfiguration : IEntityTypeConfiguration<Church>
{
    public void Configure(EntityTypeBuilder<Church> builder)
    {
        builder.ToTable("churches", OrganizationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameAm).HasMaxLength(200);
        builder.HasIndex(x => x.Code).IsUnique();
    }
}

public class OrganizationTypeConfiguration : IEntityTypeConfiguration<OrganizationType>
{
    public void Configure(EntityTypeBuilder<OrganizationType> builder)
    {
        builder.ToTable("organization_types", OrganizationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameAm).HasMaxLength(200);
        builder.HasIndex(x => new { x.ChurchId, x.Code }).IsUnique();
    }
}

public class OrganizationTypeModuleConfiguration : IEntityTypeConfiguration<OrganizationTypeModule>
{
    public void Configure(EntityTypeBuilder<OrganizationTypeModule> builder)
    {
        builder.ToTable("organization_type_modules", OrganizationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ModuleCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => new { x.ChurchId, x.OrganizationTypeId, x.ModuleCode }).IsUnique();
        builder.HasOne<OrganizationType>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationTypeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class OrganizationUnitConfiguration : IEntityTypeConfiguration<OrganizationUnit>
{
    public void Configure(EntityTypeBuilder<OrganizationUnit> builder)
    {
        builder.ToTable("organization_units", OrganizationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameAm).HasMaxLength(200);
        builder.HasIndex(x => new { x.ChurchId, x.Code }).IsUnique();
        builder.HasIndex(x => x.ParentId);

        builder.HasOne<OrganizationType>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<OrganizationUnit>()
            .WithMany()
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PositionConfiguration : IEntityTypeConfiguration<Position>
{
    public void Configure(EntityTypeBuilder<Position> builder)
    {
        builder.ToTable("positions", OrganizationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameAm).HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.HasIndex(x => new { x.ChurchId, x.Code }).IsUnique();
    }
}

public class CommitteeConfiguration : IEntityTypeConfiguration<Committee>
{
    public void Configure(EntityTypeBuilder<Committee> builder)
    {
        builder.ToTable("committees", OrganizationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameAm).HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.HasIndex(x => new { x.ChurchId, x.Code }).IsUnique();
        builder.HasOne<OrganizationUnit>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class CommitteeMembershipConfiguration : IEntityTypeConfiguration<CommitteeMembership>
{
    public void Configure(EntityTypeBuilder<CommitteeMembership> builder)
    {
        builder.ToTable("committee_memberships", OrganizationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RoleInCommittee).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => new { x.ChurchId, x.CommitteeId, x.PersonId });
        builder.HasOne<Committee>()
            .WithMany()
            .HasForeignKey(x => x.CommitteeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PositionAssignmentConfiguration : IEntityTypeConfiguration<PositionAssignment>
{
    public void Configure(EntityTypeBuilder<PositionAssignment> builder)
    {
        builder.ToTable("position_assignments", OrganizationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.ChurchId, x.OrganizationUnitId, x.PersonId });
        builder.HasOne<Position>()
            .WithMany()
            .HasForeignKey(x => x.PositionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationUnit>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ChurchModuleEnablementConfiguration : IEntityTypeConfiguration<ChurchModuleEnablement>
{
    public void Configure(EntityTypeBuilder<ChurchModuleEnablement> builder)
    {
        builder.ToTable("church_module_enablements", OrganizationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ModuleCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => new { x.ChurchId, x.ModuleCode }).IsUnique();
    }
}
