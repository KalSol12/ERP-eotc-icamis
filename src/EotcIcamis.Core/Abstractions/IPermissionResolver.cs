using EotcIcamis.Core.Access;

namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// Resolves the effective access of a user in a church, applying the corrected formula in
/// Blueprint section 5.1 and the caching mechanism in section 5.4.
/// </summary>
public interface IPermissionResolver
{
    Task<EffectiveAccess> GetEffectiveAccessAsync(Guid userId, Guid churchId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Invalidates cached access for every user of a church after a role, permission or scope change.
    /// The version stamp is per church, so this is the unit of invalidation described in Blueprint
    /// section 5.4.
    /// </summary>
    void InvalidateChurch(Guid churchId);
}

/// <summary>
/// The per-church permission version stamp described in Blueprint section 5.4. Any write to roles,
/// permissions, role-permission mappings or scope assignments bumps the stamp, which is part of the
/// cache key and therefore invalidates the affected users' cached sets on their next request.
/// </summary>
public interface IPermissionCacheVersion
{
    long Current(Guid churchId);

    void Bump(Guid churchId);
}
