using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Identity.Domain;

/// <summary>Whether a permission or scope binding was granted or revoked.</summary>
public static class AccessChangeKind
{
    public const string Granted = "Granted";

    public const string Revoked = "Revoked";
}

/// <summary>
/// Append-only history of a role's permission bindings. Current bindings live on
/// <see cref="RolePermission"/>; this record is never updated, so a later edit cannot erase who
/// granted or revoked a permission.
/// </summary>
public class RolePermissionChange : TenantEntity
{
    public Guid RoleId { get; set; }

    public Guid PermissionId { get; set; }

    public string ChangeKind { get; set; } = AccessChangeKind.Granted;
}

/// <summary>
/// Append-only history of the organization scope attached to a user-role assignment.
/// </summary>
public class ScopeAssignmentChange : TenantEntity
{
    public Guid UserRoleAssignmentId { get; set; }

    public Guid OrganizationUnitId { get; set; }

    public bool IncludeDescendants { get; set; }

    public bool IsOrganizationWide { get; set; }

    public string ChangeKind { get; set; } = AccessChangeKind.Granted;
}
