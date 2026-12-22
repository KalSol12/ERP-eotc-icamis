using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Identity.Domain;

/// <summary>
/// A role and the permissions it grants (Blueprint sections 5.2 and 9.3). Role names do not
/// automatically grant access; only the RolePermission bindings do.
/// </summary>
public class Role : TenantEntity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Seeded catalogue roles cannot be deleted, only adjusted.</summary>
    public bool IsSystem { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>A permission granted by a role (Blueprint section 9.3).</summary>
public class RolePermission : TenantEntity
{
    public Guid RoleId { get; set; }

    public Guid PermissionId { get; set; }
}

/// <summary>
/// A user's role in a church (Blueprint section 9.3). Multiple roles per user are supported and
/// the effective permissions are the union of the roles' permissions.
/// </summary>
public class UserRoleAssignment : TenantEntity
{
    public Guid UserId { get; set; }

    public Guid RoleId { get; set; }

    public DateTimeOffset AssignedAtUtc { get; set; }

    public Guid? AssignedByUserId { get; set; }

    /// <summary>When set, the assignment stops granting access at this instant. Null means no expiry.</summary>
    public DateTimeOffset? ExpiresAtUtc { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// The organization and department scope attached to a user-role assignment (Blueprint sections
/// 5.1 and 9.3). The scope is paired with its assignment rather than pooled for the user, so that
/// permissions from one role are never exercised in another role's scope.
/// </summary>
public class ScopeAssignment : TenantEntity
{
    public Guid UserRoleAssignmentId { get; set; }

    public Guid OrganizationUnitId { get; set; }

    /// <summary>When true the scope covers the unit and all of its descendants.</summary>
    public bool IncludeDescendants { get; set; } = true;

    /// <summary>
    /// When true the assignment covers every organization unit in the church. The unit id is then
    /// empty; a specific unit is never combined with church-wide scope on the same row.
    /// </summary>
    public bool IsOrganizationWide { get; set; }
}

/// <summary>
/// A server-side, revocable refresh token (Blueprint section 5.4). Only the hash of the token is
/// stored. Rotation on use and revocation on deactivation are what make the access tokens safe to
/// keep short-lived and permission-free.
/// </summary>
public class RefreshToken : Entity
{
    public Guid UserId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public string? CreatedByIp { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }

    public string? RevokedReason { get; set; }

    /// <summary>Hash of the token that replaced this one during rotation.</summary>
    public string? ReplacedByTokenHash { get; set; }

    public bool IsActive => RevokedAtUtc is null && ExpiresAtUtc > DateTimeOffset.UtcNow;
}
