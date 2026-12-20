using EotcIcamis.Core.Abstractions;
using EotcIcamis.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Services;

/// <summary>
/// Reads the organization structure through the module's own context. Queries deliberately ignore
/// the ambient query filter and constrain by the supplied church id, so the directory is correct
/// when evaluated for a church other than the caller's current one.
/// </summary>
public sealed class OrganizationDirectory : IOrganizationDirectory
{
    private readonly OrganizationDbContext _db;

    public OrganizationDirectory(OrganizationDbContext db) => _db = db;

    public async Task<IReadOnlyDictionary<Guid, Guid?>> GetParentMapAsync(Guid churchId, CancellationToken cancellationToken = default)
    {
        var units = await _db.OrganizationUnits
            .IgnoreQueryFilters()
            .Where(unit => unit.ChurchId == churchId)
            .Select(unit => new { unit.Id, unit.ParentId })
            .ToListAsync(cancellationToken);

        return units.ToDictionary(unit => unit.Id, unit => unit.ParentId);
    }

    public Task<bool> UnitExistsAsync(Guid churchId, Guid organizationUnitId, CancellationToken cancellationToken = default) =>
        _db.OrganizationUnits
            .IgnoreQueryFilters()
            .AnyAsync(unit => unit.ChurchId == churchId && unit.Id == organizationUnitId, cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetDescendantIdsAsync(Guid churchId, Guid organizationUnitId, CancellationToken cancellationToken = default)
    {
        var parentMap = await GetParentMapAsync(churchId, cancellationToken);

        var childrenByParent = new Dictionary<Guid, List<Guid>>();
        foreach (var (unitId, parentId) in parentMap)
        {
            if (parentId is not { } parent)
            {
                continue;
            }

            if (!childrenByParent.TryGetValue(parent, out var children))
            {
                children = new List<Guid>();
                childrenByParent[parent] = children;
            }

            children.Add(unitId);
        }

        var descendants = new List<Guid>();
        var seen = new HashSet<Guid> { organizationUnitId };
        var pending = new Stack<Guid>();
        pending.Push(organizationUnitId);

        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (!childrenByParent.TryGetValue(current, out var children))
            {
                continue;
            }

            foreach (var child in children)
            {
                if (!seen.Add(child))
                {
                    continue;
                }

                descendants.Add(child);
                pending.Push(child);
            }
        }

        return descendants;
    }

    public Task<bool> IsModuleEnabledAsync(Guid churchId, string moduleCode, CancellationToken cancellationToken = default) =>
        _db.ChurchModuleEnablements
            .IgnoreQueryFilters()
            .AnyAsync(module => module.ChurchId == churchId
                                && module.ModuleCode == moduleCode
                                && module.IsEnabled, cancellationToken);

    public async Task<IReadOnlyList<string>> GetEnabledModulesAsync(Guid churchId, CancellationToken cancellationToken = default) =>
        await _db.ChurchModuleEnablements
            .IgnoreQueryFilters()
            .Where(module => module.ChurchId == churchId && module.IsEnabled)
            .Select(module => module.ModuleCode)
            .ToListAsync(cancellationToken);
}
