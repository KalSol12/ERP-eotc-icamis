using System.Collections.Frozen;

namespace EotcIcamis.Core.Access;

/// <summary>A role assignment as loaded from storage, before scope expansion.</summary>
public sealed record RoleGrantData(string RoleCode, IReadOnlyCollection<PermissionKey> Permissions);

/// <summary>A scope assignment as loaded from storage, before descendant expansion.</summary>
public sealed record ScopeGrantData(Guid OrganizationUnitId, bool IncludeDescendants, bool IsOrganizationWide = false);

/// <summary>
/// Computes effective access. This type is deliberately pure: it takes plain data and returns
/// plain data, with no database, no clock and no ambient state, so that the access rules can be
/// unit tested directly against Blueprint section 5.
/// </summary>
public static class AccessEvaluator
{
    /// <summary>
    /// Evaluates access for one user in one church.
    /// </summary>
    /// <param name="churchId">The church boundary of the request.</param>
    /// <param name="assignments">
    /// One entry per user-role assignment. The permissions of the role and the scope of that same
    /// assignment are kept paired. The caller is responsible for having already restricted these
    /// to active assignments that belong to <paramref name="churchId"/>; this method additionally
    /// refuses to trust malformed entries, but it does not re-check activity or ownership.
    /// </param>
    /// <param name="organizationParentById">
    /// The verified organization hierarchy of the church, mapping a unit to its parent, used to
    /// expand <see cref="ScopeGrantData.IncludeDescendants"/>. Only units present in this map are
    /// trusted: a scope unit that is absent (or <see cref="Guid.Empty"/>) is ignored, because it
    /// cannot be proven to belong to this church and accepting it would widen the user's scope.
    /// </param>
    /// <remarks>
    /// The church-wide read-only auditor carve-out (Blueprint section 5.3) is derived from the
    /// assignments themselves — the user must actually hold the Auditor role — rather than being
    /// supplied by the caller as a flag. A caller cannot fabricate auditor access for a user who
    /// does not hold the role.
    /// </remarks>
    public static EffectiveAccess Evaluate(
        Guid churchId,
        IReadOnlyCollection<RoleAssignmentData> assignments,
        IReadOnlyDictionary<Guid, Guid?> organizationParentById)
    {
        ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(organizationParentById);

        if (churchId == Guid.Empty)
        {
            // No church boundary resolved means no access, rather than unbounded access.
            return EffectiveAccess.None;
        }

        var grants = new List<AccessGrant>(assignments.Count);
        var isAuditor = false;

        foreach (var assignment in assignments)
        {
            // Malformed data must never broaden access, so an unusable assignment is dropped
            // rather than defaulted. The role code is the only thing that identifies the role,
            // so an empty code cannot be matched against anything.
            if (assignment?.Role is not { } role || string.IsNullOrWhiteSpace(role.RoleCode))
            {
                continue;
            }

            var permissions = role.Permissions is null
                ? FrozenSet<PermissionKey>.Empty
                : role.Permissions.Where(IsWellFormedPermission).ToFrozenSet();

            if (role.RoleCode == WellKnownRoles.Auditor)
            {
                isAuditor = true;
            }

            grants.Add(new AccessGrant(
                role.RoleCode,
                permissions,
                CoveredUnits(assignment.Scope, organizationParentById)));
        }

        return new EffectiveAccess(churchId, grants, isAuditor);
    }

    /// <summary>
    /// A permission key is usable only when it names a page and carries a defined action. An empty
    /// page code or an out-of-range action cannot correspond to a row in the permission catalogue
    /// and is therefore dropped instead of being carried into an authorization check.
    /// </summary>
    private static bool IsWellFormedPermission(PermissionKey key) =>
        !string.IsNullOrWhiteSpace(key.PageCode) && Enum.IsDefined(key.Action);

    /// <summary>
    /// Expands a set of scope assignments into the concrete set of organization units covered.
    /// Organization-wide scope covers every unit in the verified hierarchy. A specific unit covers
    /// itself and, when requested, its descendants. Unknown or empty unit ids are ignored so a
    /// unit from another church cannot widen the scope.
    /// </summary>
    public static FrozenSet<Guid> CoveredUnits(
        IReadOnlyCollection<ScopeGrantData> scope,
        IReadOnlyDictionary<Guid, Guid?> organizationParentById)
    {
        if (scope is null || scope.Count == 0)
        {
            return FrozenSet<Guid>.Empty;
        }

        // Children indexed by parent, built once per evaluation.
        var childrenByParent = new Dictionary<Guid, List<Guid>>();
        foreach (var (unitId, parentId) in organizationParentById)
        {
            if (parentId is null)
            {
                continue;
            }

            if (!childrenByParent.TryGetValue(parentId.Value, out var children))
            {
                children = new List<Guid>();
                childrenByParent[parentId.Value] = children;
            }

            children.Add(unitId);
        }

        var covered = new HashSet<Guid>();
        foreach (var entry in scope)
        {
            if (entry is null)
            {
                continue;
            }

            if (entry.IsOrganizationWide)
            {
                foreach (var unitId in organizationParentById.Keys)
                {
                    covered.Add(unitId);
                }

                continue;
            }

            // Reject anything the verified hierarchy does not vouch for: Guid.Empty, and units
            // that belong to another church (and so are absent from this church's map).
            if (entry.OrganizationUnitId == Guid.Empty
                || !organizationParentById.ContainsKey(entry.OrganizationUnitId))
            {
                continue;
            }

            covered.Add(entry.OrganizationUnitId);
            if (!entry.IncludeDescendants)
            {
                continue;
            }

            var pending = new Stack<Guid>();
            pending.Push(entry.OrganizationUnitId);
            while (pending.Count > 0)
            {
                var current = pending.Pop();
                if (!childrenByParent.TryGetValue(current, out var children))
                {
                    continue;
                }

                foreach (var child in children)
                {
                    // The set guards against a cycle in malformed hierarchy data.
                    if (covered.Add(child))
                    {
                        pending.Push(child);
                    }
                }
            }
        }

        return covered.ToFrozenSet();
    }
}

/// <summary>
/// One user-role assignment: the role with its permissions, and the organization scope attached
/// to that assignment.
/// </summary>
public sealed record RoleAssignmentData(
    RoleGrantData Role,
    IReadOnlyCollection<ScopeGrantData> Scope);
