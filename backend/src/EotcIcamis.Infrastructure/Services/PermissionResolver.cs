using System.Collections.Concurrent;
using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace EotcIcamis.Infrastructure.Services;

/// <summary>
/// Per-church permission version stamp (Blueprint section 5.4). Any write to roles, permissions,
/// role-permission mappings or scope assignments calls <see cref="Bump"/>, and the next request for
/// an affected user reads a different value and therefore misses the cache.
/// </summary>
/// <remarks>
/// The stamp is held in process memory. That is correct for the single-instance pilot deployment;
/// a multi-instance deployment must back it with the database so that a write on one instance
/// invalidates the cache on the others.
/// </remarks>
public sealed class InMemoryPermissionCacheVersion : IPermissionCacheVersion
{
    private readonly ConcurrentDictionary<Guid, long> _versions = new();

    public long Current(Guid churchId) => _versions.TryGetValue(churchId, out var version) ? version : 0;

    public void Bump(Guid churchId) => _versions.AddOrUpdate(churchId, 1, (_, current) => current + 1);
}

/// <summary>
/// Resolves effective access by reading the identity catalogue and the organization hierarchy, and
/// applying the corrected formula in Blueprint section 5.1. The result is cached per user, per
/// church, under the current version stamp.
/// </summary>
public sealed class PermissionResolver : IPermissionResolver
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(30);

    private readonly IdentityDbContext _db;
    private readonly IOrganizationDirectory _organization;
    private readonly IMemoryCache _cache;
    private readonly IPermissionCacheVersion _version;
    private readonly IClock _clock;

    public PermissionResolver(
        IdentityDbContext db,
        IOrganizationDirectory organization,
        IMemoryCache cache,
        IPermissionCacheVersion version,
        IClock clock)
    {
        _db = db;
        _organization = organization;
        _cache = cache;
        _version = version;
        _clock = clock;
    }

    public async Task<EffectiveAccess> GetEffectiveAccessAsync(Guid userId, Guid churchId, CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || churchId == Guid.Empty)
        {
            return EffectiveAccess.None;
        }

        if (!await IsAccountEffectiveAsync(userId, churchId, cancellationToken))
        {
            return EffectiveAccess.None;
        }

        var cacheKey = $"perm:{userId:N}:{churchId:N}:{_version.Current(churchId)}";
        if (_cache.TryGetValue(cacheKey, out EffectiveAccess? cached) && cached is not null)
        {
            return cached;
        }

        var (access, cacheFor) = await ComputeAsync(userId, churchId, cancellationToken);
        _cache.Set(cacheKey, access, cacheFor);
        return access;
    }

    private async Task<bool> IsAccountEffectiveAsync(Guid userId, Guid churchId, CancellationToken cancellationToken)
    {
        var userActive = await _db.Users.AnyAsync(user => user.Id == userId && user.IsActive, cancellationToken);
        if (!userActive)
        {
            return false;
        }

        var membership = await _db.UserChurchMemberships
            .IgnoreQueryFilters()
            .Where(item => item.UserId == userId && item.ChurchId == churchId && item.IsActive)
            .Select(item => new { item.PersonId })
            .FirstOrDefaultAsync(cancellationToken);
        if (membership is null)
        {
            return false;
        }

        if (membership.PersonId is not { } personId)
        {
            return true;
        }

        return await _db.People
            .IgnoreQueryFilters()
            .AnyAsync(person => person.Id == personId && person.ChurchId == churchId && person.IsActive, cancellationToken);
    }

    public void InvalidateChurch(Guid churchId) => _version.Bump(churchId);

    private async Task<(EffectiveAccess Access, TimeSpan CacheFor)> ComputeAsync(Guid userId, Guid churchId, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var assignments = await _db.UserRoleAssignments
            .IgnoreQueryFilters()
            .Where(assignment => assignment.ChurchId == churchId
                                 && assignment.UserId == userId
                                 && assignment.IsActive
                                 && (assignment.ExpiresAtUtc == null || assignment.ExpiresAtUtc > now))
            .ToListAsync(cancellationToken);

        var cacheFor = CacheLifetime;
        var soonestExpiry = assignments
            .Where(assignment => assignment.ExpiresAtUtc is not null)
            .Select(assignment => assignment.ExpiresAtUtc!.Value)
            .DefaultIfEmpty()
            .Min();
        if (soonestExpiry != default && soonestExpiry > now)
        {
            var untilExpiry = soonestExpiry - now;
            if (untilExpiry < cacheFor)
            {
                cacheFor = untilExpiry;
            }
        }

        var parentMap = await _organization.GetParentMapAsync(churchId, cancellationToken);

        if (assignments.Count == 0)
        {
            return (AccessEvaluator.Evaluate(churchId, Array.Empty<RoleAssignmentData>(), parentMap), cacheFor);
        }

        var assignmentIds = assignments.Select(a => a.Id).ToList();
        var roleIds = assignments.Select(a => a.RoleId).Distinct().ToList();

        var roles = await _db.Roles
            .IgnoreQueryFilters()
            .Where(role => role.ChurchId == churchId && roleIds.Contains(role.Id))
            .ToListAsync(cancellationToken);

        // A deactivated role grants nothing, so drop it here and, below, drop every binding that
        // points at it (Blueprint sections 5.2 and 9.3).
        var activeRoles = roles.Where(role => role.IsActive).ToList();
        var roleCodeById = activeRoles.ToDictionary(role => role.Id, role => role.Code);
        var activeRoleIds = activeRoles.Select(role => role.Id).ToList();

        var rolePermissions = await _db.RolePermissions
            .IgnoreQueryFilters()
            .Where(rp => rp.ChurchId == churchId && activeRoleIds.Contains(rp.RoleId))
            .ToListAsync(cancellationToken);

        var permissionIds = rolePermissions.Select(rp => rp.PermissionId).Distinct().ToList();

        var permissions = await _db.Permissions
            .IgnoreQueryFilters()
            .Where(permission => permissionIds.Contains(permission.Id))
            .ToListAsync(cancellationToken);

        var pages = await _db.Pages.IgnoreQueryFilters().ToListAsync(cancellationToken);
        var actions = await _db.Actions.IgnoreQueryFilters().ToListAsync(cancellationToken);

        var pageCodeById = pages.ToDictionary(page => page.Id, page => page.Code);
        var actionCodeById = actions.ToDictionary(action => action.Id, action => action.Code);

        var keyById = new Dictionary<Guid, PermissionKey>();
        foreach (var permission in permissions)
        {
            if (!pageCodeById.TryGetValue(permission.PageId, out var pageCode)
                || !actionCodeById.TryGetValue(permission.ActionId, out var actionCode)
                || !Enum.TryParse<PermissionAction>(actionCode, ignoreCase: true, out var action))
            {
                continue;
            }

            keyById[permission.Id] = new PermissionKey(pageCode, action);
        }

        var keysByRole = rolePermissions
            .GroupBy(rp => rp.RoleId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyCollection<PermissionKey>)group
                    .Select(rp => keyById.TryGetValue(rp.PermissionId, out var key) ? key : default)
                    .Where(key => key != default)
                    .Distinct()
                    .ToList());

        var scopes = await _db.ScopeAssignments
            .IgnoreQueryFilters()
            .Where(scope => scope.ChurchId == churchId && assignmentIds.Contains(scope.UserRoleAssignmentId))
            .ToListAsync(cancellationToken);

        var scopesByAssignment = scopes
            .Where(scope => scope.IsOrganizationWide || scope.OrganizationUnitId != Guid.Empty)
            .GroupBy(scope => scope.UserRoleAssignmentId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyCollection<ScopeGrantData>)group
                    .Select(scope => new ScopeGrantData(scope.OrganizationUnitId, scope.IncludeDescendants, scope.IsOrganizationWide))
                    .ToList());

        var data = assignments
            .Where(assignment => roleCodeById.ContainsKey(assignment.RoleId))
            .Select(assignment =>
            {
                var roleCode = roleCodeById[assignment.RoleId];
                var permissionsForRole = keysByRole.TryGetValue(assignment.RoleId, out var keys)
                    ? keys
                    : Array.Empty<PermissionKey>();
                var scopeForAssignment = scopesByAssignment.TryGetValue(assignment.Id, out var scopeData)
                    ? scopeData
                    : Array.Empty<ScopeGrantData>();

                return new RoleAssignmentData(new RoleGrantData(roleCode, permissionsForRole), scopeForAssignment);
            })
            .ToList();

        // The auditor carve-out is derived inside the evaluator from the role codes, so no flag is
        // passed here: a user without the Auditor role cannot be treated as a church-wide reader.
        return (AccessEvaluator.Evaluate(churchId, data, parentMap), cacheFor);
    }
}
