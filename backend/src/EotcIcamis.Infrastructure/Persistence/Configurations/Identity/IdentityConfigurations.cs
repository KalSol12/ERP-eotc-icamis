using EotcIcamis.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EotcIcamis.Infrastructure.Persistence.Configurations.Identity;

/// <summary>Fluent mappings for the identity module (Blueprint sections 9.1, 9.3 and 9.5).</summary>
public class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("people", IdentityDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.FirstName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.FatherName).HasMaxLength(200);
        builder.Property(x => x.GrandfatherName).HasMaxLength(200);
        builder.Property(x => x.FullName).HasMaxLength(400).IsRequired();
        builder.Property(x => x.FullNameAm).HasMaxLength(400);
        builder.Property(x => x.Phone).HasMaxLength(50);
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.NationalId).HasMaxLength(50);
        builder.Property(x => x.Gender).HasMaxLength(20);
        builder.HasIndex(x => new { x.ChurchId, x.Code }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.FullName });
        builder.HasIndex(x => new { x.ChurchId, x.NationalId }).IsUnique().HasFilter("\"NationalId\" IS NOT NULL");
        // Principal key so that a reference to a person can be tenant-consistent.
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });
    }
}

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", IdentityDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.UserName).HasMaxLength(256).IsRequired();
        builder.Property(x => x.NormalizedUserName).HasMaxLength(256).IsRequired();
        builder.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
        builder.Property(x => x.DisplayName).HasMaxLength(300).IsRequired();
        builder.Property(x => x.SecurityStamp).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => x.NormalizedUserName).IsUnique();
    }
}

public class UserChurchMembershipConfiguration : IEntityTypeConfiguration<UserChurchMembership>
{
    public void Configure(EntityTypeBuilder<UserChurchMembership> builder)
    {
        builder.ToTable("user_church_memberships", IdentityDbContext.Schema);
        builder.HasKey(x => x.Id);

        // One church per account: a login account has at most one membership.
        builder.HasIndex(x => x.UserId).IsUnique();

        // Principal key that user_role_assignments references, so an assignment can be tied to the
        // account's church membership and therefore to the right church.
        builder.HasAlternateKey(x => new { x.ChurchId, x.UserId });

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // The optional person link must point at a person of the same church.
        builder.HasOne<Person>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.PersonId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ModuleConfiguration : IEntityTypeConfiguration<Module>
{
    public void Configure(EntityTypeBuilder<Module> builder)
    {
        builder.ToTable("modules", IdentityDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
    }
}

public class PageConfiguration : IEntityTypeConfiguration<Page>
{
    public void Configure(EntityTypeBuilder<Page> builder)
    {
        builder.ToTable("pages", IdentityDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ModuleCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.ModuleCode);
    }
}

public class AppActionConfiguration : IEntityTypeConfiguration<AppAction>
{
    public void Configure(EntityTypeBuilder<AppAction> builder)
    {
        builder.ToTable("actions", IdentityDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
    }
}

public class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("permissions", IdentityDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.PageId, x.ActionId }).IsUnique();
        // The shared catalogue must not be deleted out from under a role binding, so the catalogue
        // side is restrictive: a page or action in use cannot be removed.
        builder.HasOne<Page>().WithMany().HasForeignKey(x => x.PageId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppAction>().WithMany().HasForeignKey(x => x.ActionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles", IdentityDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.HasIndex(x => new { x.ChurchId, x.Code }).IsUnique();
        // Principal key so that a reference to a role can be tenant-consistent.
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });
    }
}

public class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("role_permissions", IdentityDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.RoleId, x.PermissionId }).IsUnique();

        // The role binding belongs to a role of the same church.
        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.RoleId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Permission>().WithMany().HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class UserRoleAssignmentConfiguration : IEntityTypeConfiguration<UserRoleAssignment>
{
    public void Configure(EntityTypeBuilder<UserRoleAssignment> builder)
    {
        builder.ToTable("user_role_assignments", IdentityDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.ChurchId, x.UserId });
        builder.HasIndex(x => new { x.ChurchId, x.UserId, x.RoleId }).IsUnique();

        // Referenced by scope_assignments, so the tenant-consistent principal key is declared here.
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        // The membership key folds UserId and ChurchId together, so an assignment can only exist for
        // an account that is a member of that same church.
        builder.HasOne<UserChurchMembership>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.UserId })
            .HasPrincipalKey(x => new { x.ChurchId, x.UserId })
            .OnDelete(DeleteBehavior.Cascade);

        // The role must belong to the same church.
        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.RoleId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ScopeAssignmentConfiguration : IEntityTypeConfiguration<ScopeAssignment>
{
    public void Configure(EntityTypeBuilder<ScopeAssignment> builder)
    {
        builder.ToTable("scope_assignments", IdentityDbContext.Schema, table =>
        {
            table.HasCheckConstraint(
                "CK_scope_assignments_scope_shape",
                "(\"IsOrganizationWide\" = TRUE AND \"OrganizationUnitId\" = '00000000-0000-0000-0000-000000000000') OR (\"IsOrganizationWide\" = FALSE AND \"OrganizationUnitId\" <> '00000000-0000-0000-0000-000000000000')");
        });
        builder.HasKey(x => x.Id);
        // A scope is unique per assignment: the same organization unit cannot be attached twice.
        builder.HasIndex(x => new { x.ChurchId, x.UserRoleAssignmentId, x.OrganizationUnitId }).IsUnique();

        // The scope belongs to an assignment of the same church.
        builder.HasOne<UserRoleAssignment>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.UserRoleAssignmentId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RolePermissionChangeConfiguration : IEntityTypeConfiguration<RolePermissionChange>
{
    public void Configure(EntityTypeBuilder<RolePermissionChange> builder)
    {
        builder.ToTable("role_permission_changes", IdentityDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ChangeKind).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.ChurchId, x.RoleId, x.CreatedAtUtc });
        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.RoleId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Permission>().WithMany().HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ScopeAssignmentChangeConfiguration : IEntityTypeConfiguration<ScopeAssignmentChange>
{
    public void Configure(EntityTypeBuilder<ScopeAssignmentChange> builder)
    {
        builder.ToTable("scope_assignment_changes", IdentityDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ChangeKind).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.ChurchId, x.UserRoleAssignmentId, x.CreatedAtUtc });
        builder.HasOne<UserRoleAssignment>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.UserRoleAssignmentId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens", IdentityDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TokenHash).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CreatedByIp).HasMaxLength(64);
        builder.Property(x => x.RevokedReason).HasMaxLength(200);
        builder.Property(x => x.ReplacedByTokenHash).HasMaxLength(200);
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.UserId);
        builder.Ignore(x => x.IsActive);
    }
}
