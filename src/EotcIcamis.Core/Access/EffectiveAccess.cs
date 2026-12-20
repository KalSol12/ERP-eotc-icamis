namespace EotcIcamis.Core.Access;

/// <summary>
/// One role held by a user in one church, together with the organization scope attached to that
/// specific assignment.
/// </summary>
/// <remarks>
/// The scope is deliberately kept paired with the role rather than pooled for the whole user.
/// If permissions and scopes were pooled, a user whose Finance role is scoped to the Accounting
/// Department and whose Clerk role is scoped to the Sunday School Department would be able to
/// exercise the Finance permissions against Sunday School records. Keeping the pair intact is
/// what makes "organization scope is independent from role permission" true in practice
/// (Blueprint sections 5.1 and 5.2).
/// </remarks>
public sealed class AccessGrant
{
    public AccessGrant(string roleCode, IReadOnlySet<PermissionKey> permissions, IReadOnlySet<Guid> organizationUnitIds)
    {
        RoleCode = roleCode;
        Permissions = permissions;
        OrganizationUnitIds = organizationUnitIds;
    }

    public string RoleCode { get; }

    public IReadOnlySet<PermissionKey> Permissions { get; }

    /// <summary>Organization units this role's permission may be exercised on, descendants included.</summary>
    public IReadOnlySet<Guid> OrganizationUnitIds { get; }
}

/// <summary>
/// The outcome of evaluating a user's roles, scopes and approval eligibility.
/// This is the data shape of the corrected formula in Blueprint section 5.1:
/// <c>Access = (Union of role permissions) AND Church boundary AND Organization/Department scope</c>.
/// Approval eligibility is deliberately not represented here; it is evaluated per workflow stage
/// by the workflow engine (Blueprint section 6), because approval is not part of the access set.
/// </summary>
public sealed class EffectiveAccess
{
    public static readonly EffectiveAccess None = new(Guid.Empty, Array.Empty<AccessGrant>(), false);

    public EffectiveAccess(Guid churchId, IReadOnlyList<AccessGrant> grants, bool isChurchWideReader)
    {
        ChurchId = churchId;
        Grants = grants;
        IsChurchWideReader = isChurchWideReader;
        Permissions = grants.SelectMany(g => g.Permissions).ToHashSet();
    }

    public Guid ChurchId { get; }

    public IReadOnlyList<AccessGrant> Grants { get; }

    /// <summary>Every permission the user holds in any scope. Used to compose the navigation menu.</summary>
    public IReadOnlySet<PermissionKey> Permissions { get; }

    /// <summary>
    /// True when the user holds the Auditor role. Grants read-only access across all departments
    /// within the church, without granting any write action (Blueprint section 5.3).
    /// </summary>
    public bool IsChurchWideReader { get; }

    /// <summary>Does the user hold this permission in any organization scope?</summary>
    public bool Can(string pageCode, PermissionAction action)
    {
        if (IsReadAction(action) && IsChurchWideReader)
        {
            return true;
        }

        var key = new PermissionKey(pageCode, action);
        return Grants.Any(g => g.Permissions.Contains(key));
    }

    /// <summary>
    /// Does the user hold this permission on a record belonging to the given organization unit?
    /// This is the record-level check required by Blueprint section 5.2.
    /// </summary>
    public bool CanOnRecord(string pageCode, PermissionAction action, Guid organizationUnitId)
    {
        if (IsReadAction(action) && IsChurchWideReader)
        {
            return true;
        }

        var key = new PermissionKey(pageCode, action);
        return Grants.Any(g => g.Permissions.Contains(key) && g.OrganizationUnitIds.Contains(organizationUnitId));
    }

    /// <summary>
    /// The read actions the auditor carve-out covers. Export is deliberately excluded: an export
    /// of a parish register is the most consequential data leak in the system (Blueprint
    /// section 12.3), so it must always be granted explicitly rather than inherited.
    /// </summary>
    private static bool IsReadAction(PermissionAction action) =>
        action is PermissionAction.View or PermissionAction.Print;
}
