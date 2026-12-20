namespace EotcIcamis.Core.Access;

/// <summary>A role assignment as loaded from storage, before scope expansion.</summary>
public sealed record RoleGrantData(string RoleCode, IReadOnlyCollection<PermissionKey> Permissions);

/// <summary>A scope assignment as loaded from storage, before descendant expansion.</summary>
public sealed record ScopeGrantData(Guid OrganizationUnitId, bool IncludeDescendants);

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
    /// assignment are kept paired.
    /// </param>
    /// <param name="organizationParentById">
    /// The organization hierarchy of the church, mapping a unit to its parent, used to expand
    /// <see cref="ScopeGrantData.IncludeDescendants"/>. A unit absent from this map is treated as
    /// a root and still included.
    /// </param>
    /// <param name="isAuditor">
    /// True when the user holds the Auditor role, which enables the read-only church-wide
    /// carve-out in Blueprint section 5.3.
    /// </param>
    public static EffectiveAccess Evaluate(
        Guid churchId,
        IReadOnlyCollection<RoleAssignmentData> assignments,
        IReadOnlyDictionary<Guid, Guid?> organizationParentById,
        bool isAuditor)
    {
        ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(organizationParentById);

        if (churchId == Guid.Empty)
        {
            // No church boundary resolved means no access, rather than unbounded access.
            return EffectiveAccess.None;
        }

        var grants = new List<AccessGrant>(assignments.Count);
        foreach (var assignment in assignments)
        {
            var units = ExpandScope(assignment.Scope, organizationParentById);
            grants.Add(new AccessGrant(
                assignment.Role.RoleCode,
                assignment.Role.Permissions.ToHashSet(),
                units));
        }

        return new EffectiveAccess(churchId, grants, isAuditor);
    }

    /// <summary>
    /// Expands a set of scope assignments into the concrete set of organization units covered,
    /// walking descendants where requested.
    /// </summary>
    private static HashSet<Guid> ExpandScope(
        IReadOnlyCollection<ScopeGrantData> scope,
        IReadOnlyDictionary<Guid, Guid?> organizationParentById)
    {
        var covered = new HashSet<Guid>();
        if (scope.Count == 0)
        {
            return covered;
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

        foreach (var entry in scope)
        {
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

        return covered;
    }
}

/// <summary>
/// One user-role assignment: the role with its permissions, and the organization scope attached
/// to that assignment.
/// </summary>
public sealed record RoleAssignmentData(
    RoleGrantData Role,
    IReadOnlyCollection<ScopeGrantData> Scope);
