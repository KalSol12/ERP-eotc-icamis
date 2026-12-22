using System.Text.Json;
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
    public sealed record AddMemberRequest(Guid PersonId, string RoleInCommittee, DateOnly StartDate);
    public sealed record AddAssignmentRequest(Guid PersonId, Guid PositionId, Guid OrganizationUnitId, DateOnly StartDate, bool IsPrimary);
    public sealed record EndTermRequest(DateOnly EndDate);

    private static IResult InvalidTerm(string detail) =>
        Results.Problem(title: "validation", detail: detail, statusCode: StatusCodes.Status400BadRequest);

    // Requests run inside the shared PostgreSQL transaction. Serialize competing
    // changes to the same business key until that transaction completes.
    private static Task LockOrganizationKey(OrganizationDbContext db, string key, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", ct);

    private static string MemberKey(Guid committee, Guid person) => $"org-member:{committee}:{person}";
    private static string AssignmentKey(Guid unit, Guid position, Guid person) => $"org-assignment:{unit}:{position}:{person}";

    private static Task WriteTermAudit(IAuditLog audit, string action, string entity, Guid id, object? before, object after, CancellationToken ct) =>
        audit.WriteAsync(new AuditRecord(action, entity, id.ToString(), null, null, null,
            before is null ? null : JsonSerializer.Serialize(before), JsonSerializer.Serialize(after)), ct);

    private static void MapOrganizationTerms(RouteGroupBuilder group)
    {
        group.MapGet("/memberships", async (OrganizationDbContext db, CancellationToken ct) =>
            Results.Ok(await db.CommitteeMemberships.OrderBy(x => x.StartDate)
                .Select(x => new { x.Id, x.CommitteeId, x.PersonId, x.RoleInCommittee, x.StartDate, x.EndDate, x.IsActive })
                .ToListAsync(ct)))
            .RequirePermission(WellKnownPages.Committees, PermissionAction.View);

        group.MapPost("/committees/{id:guid}/memberships", async (
            Guid id, AddMemberRequest request, OrganizationDbContext db, IdentityDbContext people, IAuditLog audit, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.RoleInCommittee) || request.RoleInCommittee.Trim().Length > 100 || request.StartDate == default)
                return InvalidTerm("A role of up to 100 characters and a start date are required.");
            await LockOrganizationKey(db, $"org-committee:{id}", ct);
            if (!await db.Committees.AnyAsync(x => x.Id == id && x.IsActive, ct))
                return InvalidTerm("The committee must be active.");
            if (!await people.People.AnyAsync(x => x.Id == request.PersonId && x.IsActive, ct))
                return InvalidTerm("Select an active person in this church.");
            await LockOrganizationKey(db, MemberKey(id, request.PersonId), ct);
            if (await db.CommitteeMemberships.AnyAsync(x => x.CommitteeId == id && x.PersonId == request.PersonId
                && (x.EndDate == null || x.EndDate >= request.StartDate), ct))
                return Results.Conflict("This person already has an overlapping committee term.");
            var item = new CommitteeMembership
            {
                CommitteeId = id, PersonId = request.PersonId,
                RoleInCommittee = request.RoleInCommittee.Trim(), StartDate = request.StartDate
            };
            db.CommitteeMemberships.Add(item);
            await db.SaveChangesAsync(ct);
            await WriteTermAudit(audit, "Created", nameof(CommitteeMembership), item.Id, null, item, ct);
            return Results.Created($"/api/organization/memberships/{item.Id}", new { item.Id });
        }).RequirePermission(WellKnownPages.Committees, PermissionAction.Create);

        group.MapPut("/memberships/{id:guid}/end", async (
            Guid id, EndTermRequest request, OrganizationDbContext db, IAuditLog audit, CancellationToken ct) =>
        {
            var item = await db.CommitteeMemberships.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            await LockOrganizationKey(db, MemberKey(item.CommitteeId, item.PersonId), ct);
            await db.Entry(item).ReloadAsync(ct);
            if (!item.IsActive) return Results.Conflict("This term has already ended.");
            if (request.EndDate < item.StartDate || request.EndDate > DateOnly.FromDateTime(DateTime.UtcNow))
                return InvalidTerm("The end date must be between the start date and today.");
            var before = new { item.EndDate, item.IsActive };
            item.EndDate = request.EndDate;
            item.IsActive = false;
            await db.SaveChangesAsync(ct);
            await WriteTermAudit(audit, "Ended", nameof(CommitteeMembership), id, before, item, ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.Committees, PermissionAction.Edit);

        group.MapPost("/assignments", async (
            AddAssignmentRequest request, OrganizationDbContext db, IdentityDbContext people, IAuditLog audit, CancellationToken ct) =>
        {
            if (request.StartDate == default) return InvalidTerm("A start date is required.");
            if (!await people.People.AnyAsync(x => x.Id == request.PersonId && x.IsActive, ct))
                return InvalidTerm("Select an active person in this church.");
            await LockOrganizationKey(db, "org-unit-hierarchy", ct);
            await LockOrganizationKey(db, $"org-position:{request.PositionId}", ct);
            var unit = await db.OrganizationUnits.FirstOrDefaultAsync(x => x.Id == request.OrganizationUnitId && x.IsActive, ct);
            var position = await db.Positions.FirstOrDefaultAsync(x => x.Id == request.PositionId && x.IsActive, ct);
            if (unit is null || position is null) return InvalidTerm("Select an active unit and position.");
            if (position.OrganizationTypeId is { } typeId && typeId != unit.OrganizationTypeId)
                return InvalidTerm("This position is restricted to a different unit type.");
            await LockOrganizationKey(db, AssignmentKey(request.OrganizationUnitId, request.PositionId, request.PersonId), ct);
            if (await db.PositionAssignments.AnyAsync(x => x.PersonId == request.PersonId
                && x.PositionId == request.PositionId && x.OrganizationUnitId == request.OrganizationUnitId
                && (x.EndDate == null || x.EndDate >= request.StartDate), ct))
                return Results.Conflict("This person already has an overlapping assignment.");
            var item = new PositionAssignment
            {
                PersonId = request.PersonId, PositionId = request.PositionId,
                OrganizationUnitId = request.OrganizationUnitId, StartDate = request.StartDate, IsPrimary = request.IsPrimary
            };
            db.PositionAssignments.Add(item);
            await db.SaveChangesAsync(ct);
            await WriteTermAudit(audit, "Created", nameof(PositionAssignment), item.Id, null, item, ct);
            return Results.Created($"/api/organization/assignments/{item.Id}", new { item.Id });
        }).RequirePermission(WellKnownPages.PositionAssignments, PermissionAction.Create);

        group.MapPut("/assignments/{id:guid}/end", async (
            Guid id, EndTermRequest request, OrganizationDbContext db, IAuditLog audit, CancellationToken ct) =>
        {
            var item = await db.PositionAssignments.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            await LockOrganizationKey(db, AssignmentKey(item.OrganizationUnitId, item.PositionId, item.PersonId), ct);
            await db.Entry(item).ReloadAsync(ct);
            if (!item.IsActive) return Results.Conflict("This assignment has already ended.");
            if (request.EndDate < item.StartDate || request.EndDate > DateOnly.FromDateTime(DateTime.UtcNow))
                return InvalidTerm("The end date must be between the start date and today.");
            var before = new { item.EndDate, item.IsActive };
            item.EndDate = request.EndDate;
            item.IsActive = false;
            await db.SaveChangesAsync(ct);
            await WriteTermAudit(audit, "Ended", nameof(PositionAssignment), id, before, item, ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.PositionAssignments, PermissionAction.Edit);
    }
}
