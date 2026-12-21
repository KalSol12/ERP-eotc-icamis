namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// Read-only view of the organization structure. This is the shared-kernel API through which the
/// identity and access-control code consults the organization module without referencing it
/// directly (Blueprint section 10.1: modules communicate through in-process module APIs).
/// Implemented in Infrastructure, which is the only project allowed to see every module.
/// </summary>
public interface IOrganizationDirectory
{
    /// <summary>
    /// The organization hierarchy of a church, mapping each unit id to its parent id. Roots map to
    /// null. Used to expand <c>IncludeDescendants</c> scopes (Blueprint section 5.1).
    /// </summary>
    Task<IReadOnlyDictionary<Guid, Guid?>> GetParentMapAsync(Guid churchId, CancellationToken cancellationToken = default);

    /// <summary>True when the unit exists and belongs to the church.</summary>
    Task<bool> UnitExistsAsync(Guid churchId, Guid organizationUnitId, CancellationToken cancellationToken = default);

    /// <summary>All descendant unit ids of a unit, excluding the unit itself.</summary>
    Task<IReadOnlyList<Guid>> GetDescendantIdsAsync(Guid churchId, Guid organizationUnitId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether a module is enabled for the church. Consulted together with View permission by the
    /// sidebar rule (Blueprint section 5.2).
    /// </summary>
    Task<bool> IsModuleEnabledAsync(Guid churchId, string moduleCode, CancellationToken cancellationToken = default);

    /// <summary>The module codes enabled for a church.</summary>
    Task<IReadOnlyList<string>> GetEnabledModulesAsync(Guid churchId, CancellationToken cancellationToken = default);
}
