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
    public sealed record SaveTypeRequest(string Code, string Name, string? NameAm, bool IsRoot, bool IsLeafOnly, int SortOrder);
    public sealed record SavePositionRequest(string Code, string Name, string? NameAm, string? Description, Guid? OrganizationTypeId);
    public sealed record SaveCommitteeRequest(string Code, string Name, string? NameAm, string? Description, Guid? OrganizationUnitId, DateOnly? FormedDate);

    private static bool ValidNames(string? code, string? name, string? nameAm, string? description = null) =>
        !string.IsNullOrWhiteSpace(code) && code.Trim().Length <= 50 &&
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 200 &&
        nameAm?.Length is null or <= 200 && description?.Length is null or <= 1000;

    private static void MapOrganizationCatalogue(RouteGroupBuilder group)
    {
        async Task<IResult> SaveType(Guid? id, SaveTypeRequest request, OrganizationDbContext db, IAuditLog audit, CancellationToken ct)
        {
            if (!ValidNames(request.Code, request.Name, request.NameAm) || (request.IsRoot && request.IsLeafOnly))
                return InvalidTerm("Provide a valid code and name. A root type cannot be a leaf.");
            await LockOrganizationKey(db, "org-unit-hierarchy", ct);
            var item = id is { } key ? await db.OrganizationTypes.FirstOrDefaultAsync(x => x.Id == key, ct) : new OrganizationType();
            if (item is null) return Results.NotFound();
            if (await db.OrganizationTypes.AnyAsync(x => x.Id != item.Id && x.Code == request.Code.Trim(), ct))
                return Results.Conflict("An organization type with this code already exists.");
            if (request.IsRoot && await db.OrganizationTypes.AnyAsync(x => x.Id != item.Id && x.IsRoot, ct))
                return Results.Conflict("A root type already exists.");
            if (id.HasValue && (item.IsRoot != request.IsRoot || item.IsLeafOnly != request.IsLeafOnly)
                && await db.OrganizationUnits.AnyAsync(x => x.OrganizationTypeId == item.Id, ct))
                return InvalidTerm("Hierarchy rules cannot change while units use this type.");
            var before = id.HasValue ? new { item.Code, item.Name, item.NameAm, item.IsRoot, item.IsLeafOnly, item.SortOrder } : null;
            item.Code = request.Code.Trim(); item.Name = request.Name.Trim(); item.NameAm = request.NameAm?.Trim();
            item.IsRoot = request.IsRoot; item.IsLeafOnly = request.IsLeafOnly; item.SortOrder = request.SortOrder;
            if (!id.HasValue) db.OrganizationTypes.Add(item);
            await db.SaveChangesAsync(ct);
            await WriteTermAudit(audit, id.HasValue ? "Updated" : "Created", nameof(OrganizationType), item.Id, before, item, ct);
            return id.HasValue ? Results.NoContent() : Results.Created($"/api/organization/types/{item.Id}", new { item.Id });
        }

        async Task<IResult> SavePosition(Guid? id, SavePositionRequest request, OrganizationDbContext db, IAuditLog audit, CancellationToken ct)
        {
            if (!ValidNames(request.Code, request.Name, request.NameAm, request.Description)) return InvalidTerm("Invalid position details.");
            await LockOrganizationKey(db, "org-unit-hierarchy", ct);
            if (id.HasValue) await LockOrganizationKey(db, $"org-position:{id}", ct);
            var item = id is { } key ? await db.Positions.FirstOrDefaultAsync(x => x.Id == key, ct) : new Position();
            if (item is null) return Results.NotFound();
            if (request.OrganizationTypeId is { } type && !await db.OrganizationTypes.AnyAsync(x => x.Id == type && x.IsActive, ct))
                return InvalidTerm("Select an active organization type.");
            if (id.HasValue && item.OrganizationTypeId != request.OrganizationTypeId
                && await db.PositionAssignments.AnyAsync(x => x.PositionId == item.Id, ct))
                return InvalidTerm("A position with assignment history cannot change unit type.");
            if (await db.Positions.AnyAsync(x => x.Id != item.Id && x.Code == request.Code.Trim(), ct))
                return Results.Conflict("A position with this code already exists.");
            var before = id.HasValue ? new { item.Code, item.Name, item.NameAm, item.Description, item.OrganizationTypeId } : null;
            item.Code = request.Code.Trim(); item.Name = request.Name.Trim(); item.NameAm = request.NameAm?.Trim();
            item.Description = request.Description?.Trim(); item.OrganizationTypeId = request.OrganizationTypeId;
            if (!id.HasValue) db.Positions.Add(item);
            await db.SaveChangesAsync(ct);
            await WriteTermAudit(audit, id.HasValue ? "Updated" : "Created", nameof(Position), item.Id, before, item, ct);
            return id.HasValue ? Results.NoContent() : Results.Created($"/api/organization/positions/{item.Id}", new { item.Id });
        }

        async Task<IResult> SaveCommittee(Guid? id, SaveCommitteeRequest request, OrganizationDbContext db, IAuditLog audit, CancellationToken ct)
        {
            if (!ValidNames(request.Code, request.Name, request.NameAm, request.Description)) return InvalidTerm("Invalid committee details.");
            await LockOrganizationKey(db, "org-unit-hierarchy", ct);
            if (id.HasValue) await LockOrganizationKey(db, $"org-committee:{id}", ct);
            var item = id is { } key ? await db.Committees.FirstOrDefaultAsync(x => x.Id == key, ct) : new Committee();
            if (item is null) return Results.NotFound();
            if (request.OrganizationUnitId is { } unit && !await db.OrganizationUnits.AnyAsync(x => x.Id == unit && x.IsActive, ct))
                return InvalidTerm("Select an active organization unit.");
            if (await db.Committees.AnyAsync(x => x.Id != item.Id && x.Code == request.Code.Trim(), ct))
                return Results.Conflict("A committee with this code already exists.");
            var before = id.HasValue ? new { item.Code, item.Name, item.NameAm, item.Description, item.OrganizationUnitId, item.FormedDate } : null;
            item.Code = request.Code.Trim(); item.Name = request.Name.Trim(); item.NameAm = request.NameAm?.Trim();
            item.Description = request.Description?.Trim(); item.OrganizationUnitId = request.OrganizationUnitId; item.FormedDate = request.FormedDate;
            if (!id.HasValue) db.Committees.Add(item);
            await db.SaveChangesAsync(ct);
            await WriteTermAudit(audit, id.HasValue ? "Updated" : "Created", nameof(Committee), item.Id, before, item, ct);
            return id.HasValue ? Results.NoContent() : Results.Created($"/api/organization/committees/{item.Id}", new { item.Id });
        }

        group.MapPost("/types", (SaveTypeRequest r, OrganizationDbContext db, IAuditLog audit, CancellationToken ct) => SaveType(null, r, db, audit, ct))
            .RequirePermission(WellKnownPages.OrganizationTypes, PermissionAction.Create);
        group.MapPut("/types/{id:guid}", (Guid id, SaveTypeRequest r, OrganizationDbContext db, IAuditLog audit, CancellationToken ct) => SaveType(id, r, db, audit, ct))
            .RequirePermission(WellKnownPages.OrganizationTypes, PermissionAction.Edit);
        group.MapPost("/positions", (SavePositionRequest r, OrganizationDbContext db, IAuditLog audit, CancellationToken ct) => SavePosition(null, r, db, audit, ct))
            .RequirePermission(WellKnownPages.Positions, PermissionAction.Create);
        group.MapPut("/positions/{id:guid}", (Guid id, SavePositionRequest r, OrganizationDbContext db, IAuditLog audit, CancellationToken ct) => SavePosition(id, r, db, audit, ct))
            .RequirePermission(WellKnownPages.Positions, PermissionAction.Edit);
        group.MapPost("/committees", (SaveCommitteeRequest r, OrganizationDbContext db, IAuditLog audit, CancellationToken ct) => SaveCommittee(null, r, db, audit, ct))
            .RequirePermission(WellKnownPages.Committees, PermissionAction.Create);
        group.MapPut("/committees/{id:guid}", (Guid id, SaveCommitteeRequest r, OrganizationDbContext db, IAuditLog audit, CancellationToken ct) => SaveCommittee(id, r, db, audit, ct))
            .RequirePermission(WellKnownPages.Committees, PermissionAction.Edit);

        group.MapPut("/types/{id:guid}/status", async (Guid id, SetActiveRequest request, OrganizationDbContext db, IAuditLog audit, CancellationToken ct) =>
        {
            if (request.IsActive is not { } active) return InvalidTerm("The active status is required.");
            await LockOrganizationKey(db, "org-unit-hierarchy", ct);
            var item = await db.OrganizationTypes.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.IsActive == active) return Results.NoContent();
            var before = new { item.IsActive }; item.IsActive = active;
            await db.SaveChangesAsync(ct);
            await WriteTermAudit(audit, active ? "Reactivated" : "Deactivated", nameof(OrganizationType), id, before, new { item.IsActive }, ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.OrganizationTypes, PermissionAction.Edit);
        group.MapPut("/committees/{id:guid}/status", async (Guid id, SetActiveRequest request, OrganizationDbContext db, IAuditLog audit, CancellationToken ct) =>
        {
            if (request.IsActive is not { } active) return InvalidTerm("The active status is required.");
            await LockOrganizationKey(db, $"org-committee:{id}", ct);
            var item = await db.Committees.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.IsActive == active) return Results.NoContent();
            var before = new { item.IsActive }; item.IsActive = active;
            await db.SaveChangesAsync(ct);
            await WriteTermAudit(audit, active ? "Reactivated" : "Deactivated", nameof(Committee), id, before, new { item.IsActive }, ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.Committees, PermissionAction.Edit);
    }
}
