using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Organization.Domain;
using EotcIcamis.WebApi.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.WebApi.Endpoints;

public static partial class OrganizationEndpoints
{
    public sealed record UpdateUnitRequest(string Name, string? NameAm, Guid? ParentId, int SortOrder, string? Code = null, string? Description = null);
    public sealed record SetActiveRequest(bool? IsActive);

    private static void MapOrganizationUnitUpdates(RouteGroupBuilder group)
    {
        group.MapPut("/units/{id:guid}/status", async (
            Guid id, SetActiveRequest request, OrganizationDbContext db, IAuditLog audit, CancellationToken ct) =>
        {
            if (request.IsActive is not { } active) return InvalidTerm("The active status is required.");
            await LockOrganizationKey(db, "org-unit-hierarchy", ct);
            var item = await db.OrganizationUnits.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.IsActive == active) return Results.NoContent();
            if (!active && await db.OrganizationUnits.AnyAsync(x => x.ParentId == id && x.IsActive, ct))
                return InvalidTerm("Deactivate child units before deactivating their parent.");
            if (active && item.ParentId is { } parent &&
                !await db.OrganizationUnits.AnyAsync(x => x.Id == parent && x.IsActive, ct))
                return InvalidTerm("The parent unit must be active.");
            var before = new { item.IsActive };
            item.IsActive = active;
            await db.SaveChangesAsync(ct);
            await WriteTermAudit(audit, active ? "Reactivated" : "Deactivated", nameof(OrganizationUnit), id, before, new { item.IsActive }, ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.OrganizationUnits, PermissionAction.Edit);

        group.MapPut("/positions/{id:guid}/status", async (
            Guid id, SetActiveRequest request, OrganizationDbContext db, IAuditLog audit, CancellationToken ct) =>
        {
            if (request.IsActive is not { } active) return InvalidTerm("The active status is required.");
            await LockOrganizationKey(db, $"org-position:{id}", ct);
            var item = await db.Positions.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.IsActive == active) return Results.NoContent();
            var before = new { item.IsActive };
            item.IsActive = active;
            await db.SaveChangesAsync(ct);
            await WriteTermAudit(audit, active ? "Reactivated" : "Deactivated", nameof(Position), id, before, new { item.IsActive }, ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.Positions, PermissionAction.Edit);

        group.MapPut("/units/{id:guid}", async (
            Guid id, UpdateUnitRequest request, OrganizationDbContext db, IAuditLog audit, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 200 || request.NameAm?.Length > 200
                || request.Description?.Length > 1000 || (request.Code is not null && (string.IsNullOrWhiteSpace(request.Code) || request.Code.Trim().Length > 50)))
                return InvalidTerm("A name of up to 200 characters is required.");

            await LockOrganizationKey(db, "org-unit-hierarchy", ct);
            var item = await db.OrganizationUnits.FirstOrDefaultAsync(x => x.Id == id && x.IsActive, ct);
            if (item is null) return Results.NotFound();
            if (request.Code is { } code && await db.OrganizationUnits.AnyAsync(x => x.Id != id && x.Code == code.Trim(), ct))
                return Results.Conflict("An organization unit with this code already exists.");
            var type = await db.OrganizationTypes.FirstOrDefaultAsync(x => x.Id == item.OrganizationTypeId, ct);
            if (type is null) return InvalidTerm("The unit type does not exist.");
            if (type.IsRoot != (request.ParentId is null))
                return InvalidTerm("Only the root unit may have no parent.");

            var current = request.ParentId;
            var visited = new HashSet<Guid> { id };
            while (current is { } parentId)
            {
                if (!visited.Add(parentId)) return InvalidTerm("A unit cannot be moved beneath itself or its descendants.");
                var parent = await db.OrganizationUnits.FirstOrDefaultAsync(x => x.Id == parentId && x.IsActive, ct);
                if (parent is null) return InvalidTerm("The parent unit does not exist or is inactive.");
                if (parentId == request.ParentId)
                {
                    var parentType = await db.OrganizationTypes.FirstOrDefaultAsync(x => x.Id == parent.OrganizationTypeId, ct);
                    if (parentType is null || parentType.IsLeafOnly || string.Equals(parentType.Code, "department", StringComparison.OrdinalIgnoreCase))
                        return InvalidTerm("Departments and other leaf units cannot contain child units.");
                }
                current = parent.ParentId;
            }

            var before = new { item.Code, item.Name, item.NameAm, item.Description, item.ParentId, item.SortOrder };
            if (request.Code is not null) item.Code = request.Code.Trim();
            item.Name = request.Name.Trim();
            item.NameAm = request.NameAm?.Trim();
            if (request.Description is not null) item.Description = request.Description.Trim();
            item.ParentId = request.ParentId;
            item.SortOrder = request.SortOrder;
            await db.SaveChangesAsync(ct);
            await WriteTermAudit(audit, "Updated", nameof(OrganizationUnit), id, before,
                new { item.Code, item.Name, item.NameAm, item.Description, item.ParentId, item.SortOrder }, ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.OrganizationUnits, PermissionAction.Edit);
    }
}
