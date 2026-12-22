using EotcIcamis.Core.Abstractions;
using EotcIcamis.Identity.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Persistence;

/// <summary>Owns the <c>identity</c> schema (Blueprint sections 10.1 and 11).</summary>
public class IdentityDbContext : AppDbContextBase
{
    public const string Schema = "identity";

    public IdentityDbContext(DbContextOptions<IdentityDbContext> options, ICurrentUser currentUser, IClock clock, UnitOfWork unitOfWork)
        : base(options, currentUser, clock, unitOfWork, "EotcIcamis.Infrastructure.Persistence.Configurations.Identity")
    {
    }

    public DbSet<Person> People => Set<Person>();

    public DbSet<User> Users => Set<User>();

    public DbSet<UserChurchMembership> UserChurchMemberships => Set<UserChurchMembership>();

    public DbSet<Module> Modules => Set<Module>();

    public DbSet<Page> Pages => Set<Page>();

    public DbSet<AppAction> Actions => Set<AppAction>();

    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<UserRoleAssignment> UserRoleAssignments => Set<UserRoleAssignment>();

    public DbSet<ScopeAssignment> ScopeAssignments => Set<ScopeAssignment>();

    public DbSet<RolePermissionChange> RolePermissionChanges => Set<RolePermissionChange>();

    public DbSet<ScopeAssignmentChange> ScopeAssignmentChanges => Set<ScopeAssignmentChange>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
}
