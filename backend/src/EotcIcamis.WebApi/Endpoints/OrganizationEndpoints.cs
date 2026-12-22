using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Organization.Domain;
using EotcIcamis.WebApi.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.WebApi.Endpoints;

/// <summary>
/// Organization module endpoints (Blueprint sections 4 and 9.2). Every query is automatically
/// constrained to the caller's church by the global query filter, so no endpoint has to remember to
/// add a church predicate.
/// </summary>
public static partial class OrganizationEndpoints
{
    public sealed record CreateUnitRequest(
        Guid OrganizationTypeId,
        Guid? ParentId,
        string Code,
        string Name,
        string? NameAm,
        int SortOrder,
        string? Description = null);

    public sealed record EnableModuleRequest(bool IsEnabled);

    public static IEndpointRouteBuilder MapOrganizationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/organization")
            .WithTags("Organization")
            .RequireAuthorization();

        group.MapGet("/types", async (OrganizationDbContext db, CancellationToken cancellationToken) =>
                Results.Ok(await db.OrganizationTypes
                    .OrderBy(type => type.SortOrder)
                    .Select(type => new { type.Id, type.Code, type.Name, type.NameAm, type.IsRoot, type.IsLeafOnly, type.SortOrder, type.IsActive })
                    .ToListAsync(cancellationToken)))
            .RequirePermission(WellKnownPages.OrganizationTypes, PermissionAction.View)
            .WithSummary("List organization types.");

        group.MapGet("/units", async (OrganizationDbContext db, CancellationToken cancellationToken) =>
                Results.Ok(await db.OrganizationUnits
                    .OrderBy(unit => unit.SortOrder)
                    .ThenBy(unit => unit.Code)
                    .Select(unit => new
                    {
                        unit.Id,
                        unit.Code,
                        unit.Name,
                        unit.NameAm,
                        unit.Description,
                        unit.ParentId,
                        unit.OrganizationTypeId,
                        unit.SortOrder,
                        unit.IsActive,
                    })
                    .ToListAsync(cancellationToken)))
            .RequirePermission(WellKnownPages.OrganizationUnits, PermissionAction.View)
            .WithSummary("List the church's organization units.");

        group.MapPost("/units", async (
                CreateUnitRequest request,
                OrganizationDbContext db,
                IAuditLog audit,
                CancellationToken cancellationToken) =>
            {
                if (string.IsNullOrWhiteSpace(request.Code) || request.Code.Trim().Length > 50
                    || string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 200
                    || request.NameAm?.Length > 200 || request.Description?.Length > 1000)
                {
                    return Results.Problem(
                        title: "validation",
                        detail: "A code of up to 50 characters and a name of up to 200 characters are required.",
                        statusCode: StatusCodes.Status400BadRequest);
                }
                await LockOrganizationKey(db, "org-unit-hierarchy", cancellationToken);
                await LockOrganizationKey(db, $"org-unit-code:{request.Code.Trim()}", cancellationToken);
                if (await db.OrganizationUnits.AnyAsync(item => item.Code == request.Code.Trim(), cancellationToken))
                    return Results.Conflict("An organization unit with this code already exists.");

                var type = await db.OrganizationTypes
                    .FirstOrDefaultAsync(item => item.Id == request.OrganizationTypeId, cancellationToken);
                if (type is null || !type.IsActive)
                {
                    return Results.Problem(
                        title: "validation",
                        detail: "The organization type does not exist or is inactive.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                if (type.IsRoot != (request.ParentId is null))
                {
                    return Results.Problem(
                        title: "validation",
                        detail: "Only the root unit may have no parent.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                if (type.IsRoot)
                    await LockOrganizationKey(db, "org-root", cancellationToken);

                if (type.IsRoot && await db.OrganizationUnits.AnyAsync(unit => unit.ParentId == null, cancellationToken))
                {
                    return Results.Problem(
                        title: "validation",
                        detail: "This church already has a root unit.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                if (request.ParentId is { } parentId)
                {
                    var parentType = await (
                        from parentUnit in db.OrganizationUnits
                        join unitType in db.OrganizationTypes on parentUnit.OrganizationTypeId equals unitType.Id
                        where parentUnit.Id == parentId && parentUnit.IsActive
                        select unitType
                    ).FirstOrDefaultAsync(cancellationToken);
                    if (parentType is null)
                    {
                        return Results.Problem(
                            title: "validation",
                            detail: "The parent unit does not exist or is inactive.",
                            statusCode: StatusCodes.Status400BadRequest);
                    }

                    // Older installations may have the department type marked as non-leaf.
                    if (parentType.IsLeafOnly || string.Equals(parentType.Code, "department", StringComparison.OrdinalIgnoreCase))
                    {
                        return Results.Problem(
                            title: "validation",
                            detail: "Departments and other leaf units cannot contain child units.",
                            statusCode: StatusCodes.Status400BadRequest);
                    }

                    // Rule 6: the parent chain must be acyclic. The query filter already confines
                    // this walk to the caller's church, so walking ParentId both proves the parent
                    // exists and guarantees the new unit cannot be attached under its own subtree.
                    var current = (Guid?)parentId;
                    var walked = new HashSet<Guid>();
                    while (current is { } ancestorId)
                    {
                        if (!walked.Add(ancestorId))
                        {
                            return Results.Problem(
                                title: "validation",
                                detail: "The parent unit hierarchy already contains a cycle.",
                                statusCode: StatusCodes.Status400BadRequest);
                        }

                        var parent = await db.OrganizationUnits
                            .Where(unit => unit.Id == ancestorId)
                            .Select(unit => new { unit.ParentId })
                            .FirstOrDefaultAsync(cancellationToken);

                        if (parent is null)
                        {
                            return Results.Problem(
                                title: "validation",
                                detail: "The parent unit does not exist in this church.",
                                statusCode: StatusCodes.Status400BadRequest);
                        }

                        current = parent.ParentId;
                    }
                }

                var unit = new OrganizationUnit
                {
                    OrganizationTypeId = request.OrganizationTypeId,
                    ParentId = request.ParentId,
                    Code = request.Code.Trim(),
                    Name = request.Name.Trim(),
                    NameAm = request.NameAm?.Trim(),
                    Description = request.Description?.Trim(),
                    SortOrder = request.SortOrder,
                };

                db.OrganizationUnits.Add(unit);
                await db.SaveChangesAsync(cancellationToken);

                await audit.WriteAsync(
                    new AuditRecord("Created", nameof(OrganizationUnit), unit.Id.ToString(), unit.ChurchId, null, null, null, $"{{\"code\":\"{unit.Code}\"}}"),
                    cancellationToken);

                return Results.Created($"/api/organization/units/{unit.Id}", new { unit.Id, unit.Code, unit.Name });
            })
            .RequirePermission(WellKnownPages.OrganizationUnits, PermissionAction.Create)
            .WithSummary("Create an organization unit.");

        group.MapGet("/positions", async (OrganizationDbContext db, CancellationToken cancellationToken) =>
                Results.Ok(await db.Positions
                    .OrderBy(position => position.Code)
                    .Select(position => new { position.Id, position.Code, position.Name, position.NameAm, position.Description, position.OrganizationTypeId, position.IsActive })
                    .ToListAsync(cancellationToken)))
            .RequirePermission(WellKnownPages.Positions, PermissionAction.View)
            .WithSummary("List positions.");

        group.MapGet("/committees", async (OrganizationDbContext db, CancellationToken cancellationToken) =>
                Results.Ok(await db.Committees
                    .OrderBy(committee => committee.Code)
                    .Select(committee => new { committee.Id, committee.Code, committee.Name, committee.NameAm, committee.Description, committee.OrganizationUnitId, committee.FormedDate, committee.IsActive })
                    .ToListAsync(cancellationToken)))
            .RequirePermission(WellKnownPages.Committees, PermissionAction.View)
            .WithSummary("List committees.");

        group.MapGet("/assignments", async (OrganizationDbContext db, CancellationToken cancellationToken) =>
                Results.Ok(await db.PositionAssignments
                    .OrderBy(assignment => assignment.StartDate)
                    .Select(assignment => new
                    {
                        assignment.Id,
                        assignment.PersonId,
                        assignment.PositionId,
                        assignment.OrganizationUnitId,
                        assignment.StartDate,
                        assignment.EndDate,
                        assignment.IsPrimary,
                        assignment.IsActive,
                    })
                    .ToListAsync(cancellationToken)))
            .RequirePermission(WellKnownPages.PositionAssignments, PermissionAction.View)
            .WithSummary("List position assignments.");

        group.MapGet("/modules", async (OrganizationDbContext db, CancellationToken cancellationToken) =>
                Results.Ok(await db.ChurchModuleEnablements
                    .OrderBy(module => module.ModuleCode)
                    .Select(module => new { module.ModuleCode, module.IsEnabled, module.EnabledAtUtc })
                    .ToListAsync(cancellationToken)))
            .RequirePermission(WellKnownPages.ChurchModules, PermissionAction.View)
            .WithSummary("List the modules enabled for the church.");

        group.MapPut("/modules/{moduleCode}", async (
                string moduleCode,
                EnableModuleRequest request,
                OrganizationDbContext db,
                CancellationToken cancellationToken) =>
            {
                var module = await db.ChurchModuleEnablements
                    .FirstOrDefaultAsync(entity => entity.ModuleCode == moduleCode, cancellationToken);
                if (module is null)
                {
                    return Results.NotFound();
                }

                module.IsEnabled = request.IsEnabled;
                module.EnabledAtUtc = request.IsEnabled ? DateTimeOffset.UtcNow : module.EnabledAtUtc;
                await db.SaveChangesAsync(cancellationToken);

                return Results.NoContent();
            })
            .RequirePermission(WellKnownPages.ChurchModules, PermissionAction.Edit)
            .WithSummary("Enable or disable a module for the church.");

        MapOrganizationUnitUpdates(group);
        MapOrganizationCatalogue(group);
        MapOrganizationTerms(group);
        return app;
    }
}
