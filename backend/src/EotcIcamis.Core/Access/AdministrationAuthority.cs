namespace EotcIcamis.Core.Access;

/// <summary>
/// Rules for changing access. An administrator is not given every permission: they may grant only
/// permissions they already hold, and they may attach only organization scope that their own
/// administrative assignment already covers. Auditor read access is not a grantable permission.
/// </summary>
public static class AdministrationAuthority
{
    public static IReadOnlyList<PermissionKey> PermissionsBeyondAuthority(
        IReadOnlySet<PermissionKey> held,
        IEnumerable<PermissionKey> requested)
    {
        ArgumentNullException.ThrowIfNull(held);
        ArgumentNullException.ThrowIfNull(requested);
        return requested.Where(key => !held.Contains(key)).Distinct().ToList();
    }

    /// <summary>
    /// Organization units in which the caller may administer access. Only assignments that actually
    /// carry <paramref name="administrativePermission"/> contribute scope.
    /// </summary>
    public static IReadOnlySet<Guid> AdministrativeScope(
        EffectiveAccess access,
        PermissionKey administrativePermission)
    {
        ArgumentNullException.ThrowIfNull(access);
        var units = new HashSet<Guid>();
        foreach (var grant in access.Grants)
        {
            if (!grant.Permissions.Contains(administrativePermission))
            {
                continue;
            }

            foreach (var unitId in grant.OrganizationUnitIds)
            {
                units.Add(unitId);
            }
        }

        return units;
    }

    public static bool ScopeWithinAuthority(
        IReadOnlySet<Guid> administrativeUnits,
        IReadOnlyDictionary<Guid, Guid?> hierarchy,
        ScopeGrantData requested)
    {
        ArgumentNullException.ThrowIfNull(administrativeUnits);
        ArgumentNullException.ThrowIfNull(hierarchy);

        if (requested.IsOrganizationWide)
        {
            return hierarchy.Keys.All(administrativeUnits.Contains);
        }

        var covered = AccessEvaluator.CoveredUnits([requested], hierarchy);
        return covered.Count > 0 && covered.All(administrativeUnits.Contains);
    }
}

/// <summary>
/// Whether an assignment still grants access. Inactive accounts, memberships, roles and assignments
/// grant nothing, and so does an assignment whose expiry has passed.
/// </summary>
public static class AssignmentActivity
{
    public static bool IsEffective(
        bool userActive,
        bool membershipActive,
        bool roleActive,
        bool assignmentActive,
        DateTimeOffset? expiresAtUtc,
        DateTimeOffset utcNow) =>
        userActive
        && membershipActive
        && roleActive
        && assignmentActive
        && (expiresAtUtc is null || expiresAtUtc > utcNow);
}
