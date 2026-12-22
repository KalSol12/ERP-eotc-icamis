using EotcIcamis.Organization.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EotcIcamis.Infrastructure.Persistence.Configurations.Organization;

/// <summary>
/// Fluent mappings for the organization module. Every unique key and every reference between
/// tenant-scoped tables is composite with ChurchId (Blueprint sections 2 and 9.5), which is what
/// keeps the module tenant-consistent: a unit, position, committee or module binding can only point
/// at a row belonging to the same church. Because each church defines its own organization types,
/// agreement on ChurchId is the only thing that stops one church's unit from using another church's
/// type.
/// </summary>
/// <remarks>
/// Delete behavior follows the module rule that registers are deactivated rather than deleted: a
/// church, type, unit, position or committee that is still referenced cannot be deleted at all, so
/// history is never silently removed. References to entities outside the module (identity People,
/// for example) are identifier-only and deliberately carry no foreign key, because a module may not
/// depend on another module's tables.
/// </remarks>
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

        // The principal key of the composite references below. It makes the church part of the
        // reference itself, so a child row can only name a type that belongs to its own church.
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);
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

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<OrganizationType>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.OrganizationTypeId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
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
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.HasIndex(x => new { x.ChurchId, x.Code }).IsUnique();

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<OrganizationType>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.OrganizationTypeId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        // A child unit can only hang from a parent in the same church, so the hierarchy can never
        // cross a tenant boundary. The database cannot detect a cycle here; that check belongs to
        // the service that moves units.
        builder.HasOne<OrganizationUnit>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.ParentId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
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

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        // A position may be restricted to a type of unit; when it is, that type has to be the
        // church's own.
        builder.HasOne<OrganizationType>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.OrganizationTypeId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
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

        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<OrganizationUnit>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.OrganizationUnitId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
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
        builder.HasIndex(x => new { x.ChurchId, x.CommitteeId, x.PersonId }, "UX_active_committee_membership")
            .IsUnique().HasFilter("\"IsActive\" = TRUE");

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        // PersonId has no foreign key: People belongs to the identity module.
        builder.HasOne<Committee>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.CommitteeId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PositionAssignmentConfiguration : IEntityTypeConfiguration<PositionAssignment>
{
    public void Configure(EntityTypeBuilder<PositionAssignment> builder)
    {
        builder.ToTable("position_assignments", OrganizationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.ChurchId, x.OrganizationUnitId, x.PersonId });
        builder.HasIndex(x => new { x.ChurchId, x.OrganizationUnitId, x.PositionId, x.PersonId }, "UX_active_position_assignment")
            .IsUnique().HasFilter("\"IsActive\" = TRUE");

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);

        // PersonId has no foreign key: People belongs to the identity module.
        builder.HasOne<Position>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.PositionId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<OrganizationUnit>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.OrganizationUnitId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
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

        builder.HasOne<Church>()
            .WithMany()
            .HasForeignKey(x => x.ChurchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
