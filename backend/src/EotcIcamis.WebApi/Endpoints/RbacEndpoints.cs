using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Identity.Domain;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.WebApi.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EotcIcamis.WebApi.Endpoints;

/// <summary>
/// Identity and dynamic RBAC endpoints (Blueprint sections 5 and 9.3). Every endpoint that changes
/// what somebody can do bumps the church's permission version stamp, so cached access sets are
/// discarded on the next request instead of lingering until they expire.
/// </summary>
public static class RbacEndpoints
{
    public sealed record CreateRoleRequest(string Code, string Name, string? Description);

    public sealed record SetRolePermissionsRequest(IReadOnlyList<string> Permissions);

    public sealed record CreatePersonRequest(
        string Code, string FirstName, string? FatherName, string? GrandfatherName, string FullName, string? Phone, string? Email);

    public sealed record CreateUserRequest(string UserName, string Password, string DisplayName, Guid? PersonId);

    public sealed record ScopeRequest(Guid OrganizationUnitId, bool IncludeDescendants);

    public sealed record AssignRoleRequest(Guid RoleId, IReadOnlyList<ScopeRequest> Scopes);

    public static IEndpointRouteBuilder MapRbacEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identity")
            .WithTags("Identity & RBAC")
            .RequireAuthorization();

        MapRoles(group);
        MapCatalogue(group);
        MapPeople(group);
        MapUsers(group);

        return app;
    }

    private static void MapRoles(RouteGroupBuilder group)
    {
        group.MapGet("/roles", async (IdentityDbContext db, CancellationToken cancellationToken) =>
                Results.Ok(await db.Roles
                    .OrderBy(role => role.Code)
                    .Select(role => new
                    {
                        role.Id,
                        role.Code,
                        role.Name,
                        role.Description,
                        role.IsSystem,
                        role.IsActive,
                        permissionCount = db.RolePermissions.Count(binding => binding.RoleId == role.Id),
                    })
                    .ToListAsync(cancellationToken)))
            .RequirePermission(WellKnownPages.Roles, PermissionAction.View)
            .WithSummary("List the church's roles.");

        group.MapPost("/roles", async (
                CreateRoleRequest request,
                IdentityDbContext db,
                CancellationToken cancellationToken) =>
            {
                var exists = await db.Roles.AnyAsync(role => role.Code == request.Code, cancellationToken);
                if (exists)
                {
                    return Results.Problem(
                        title: "conflict",
                        detail: $"A role with code '{request.Code}' already exists in this church.",
                        statusCode: StatusCodes.Status409Conflict);
                }

                var role = new Role { Code = request.Code, Name = request.Name, Description = request.Description };
                db.Roles.Add(role);
                await db.SaveChangesAsync(cancellationToken);

                return Results.Created($"/api/identity/roles/{role.Id}", new { role.Id, role.Code, role.Name });
            })
            .RequirePermission(WellKnownPages.Roles, PermissionAction.Create)
            .WithSummary("Create a role. A role grants nothing until permissions are bound to it.");

        group.MapGet("/roles/{roleId:guid}", async (
                Guid roleId,
                IdentityDbContext db,
                CancellationToken cancellationToken) =>
            {
                var role = await db.Roles.FirstOrDefaultAsync(entity => entity.Id == roleId, cancellationToken);
                if (role is null)
                {
                    return Results.NotFound();
                }

                var permissionIds = await db.RolePermissions
                    .Where(binding => binding.RoleId == roleId)
                    .Select(binding => binding.PermissionId)
                    .ToListAsync(cancellationToken);

                var pages = await db.Pages.ToListAsync(cancellationToken);
                var actions = await db.Actions.ToListAsync(cancellationToken);
                var permissions = await db.Permissions.ToListAsync(cancellationToken);

                var pageCodeById = pages.ToDictionary(page => page.Id, page => page.Code);
                var actionCodeById = actions.ToDictionary(action => action.Id, action => action.Code);

                var keys = permissions
                    .Where(permission => permissionIds.Contains(permission.Id))
                    .Select(permission =>
                        pageCodeById.TryGetValue(permission.PageId, out var pageCode)
                        && actionCodeById.TryGetValue(permission.ActionId, out var actionCode)
                            ? $"{pageCode}:{actionCode}"
                            : null)
                    .Where(key => key is not null)
                    .OrderBy(key => key, StringComparer.Ordinal)
                    .ToList();

                return Results.Ok(new
                {
                    role.Id,
                    role.Code,
                    role.Name,
                    role.Description,
                    role.IsSystem,
                    role.IsActive,
                    permissions = keys,
                });
            })
            .RequirePermission(WellKnownPages.Roles, PermissionAction.View)
            .WithSummary("A role with its bound permissions.");

        group.MapPut("/roles/{roleId:guid}/permissions", async (
                Guid roleId,
                SetRolePermissionsRequest request,
                IdentityDbContext db,
                IPermissionResolver permissionResolver,
                ICurrentUser currentUser,
                CancellationToken cancellationToken) =>
            {
                var role = await db.Roles.FirstOrDefaultAsync(entity => entity.Id == roleId, cancellationToken);
                if (role is null)
                {
                    return Results.NotFound();
                }

                var permissionIdByKey = await BuildPermissionKeyMapAsync(db, cancellationToken);

                var requested = new List<Guid>();
                var unknown = new List<string>();
                foreach (var key in request.Permissions.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (permissionIdByKey.TryGetValue(key, out var permissionId))
                    {
                        requested.Add(permissionId);
                    }
                    else
                    {
                        unknown.Add(key);
                    }
                }

                if (unknown.Count > 0)
                {
                    return Results.Problem(
                        title: "validation",
                        detail: $"Unknown permission keys: {string.Join(", ", unknown)}.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                var existing = await db.RolePermissions
                    .Where(binding => binding.RoleId == roleId)
                    .ToListAsync(cancellationToken);

                db.RolePermissions.RemoveRange(existing);
                foreach (var permissionId in requested.Distinct())
                {
                    db.RolePermissions.Add(new RolePermission { RoleId = roleId, PermissionId = permissionId });
                }

                await db.SaveChangesAsync(cancellationToken);

                InvalidateCurrentChurch(permissionResolver, currentUser);
                return Results.NoContent();
            })
            .RequirePermission(WellKnownPages.Roles, PermissionAction.Edit)
            .WithSummary("Replace the permissions bound to a role.")
            .WithDescription("Permissions are given as \"pageCode:Action\" keys, for example \"identity.roles:View\".");
    }

    private static void MapCatalogue(RouteGroupBuilder group)
    {
        group.MapGet("/permissions", async (IdentityDbContext db, CancellationToken cancellationToken) =>
            {
                var modules = await db.Modules
                    .OrderBy(module => module.SortOrder)
                    .Select(module => new { module.Id, module.Code, module.Name, module.SortOrder, module.IsEnabledByDefault })
                    .ToListAsync(cancellationToken);
                var pages = await db.Pages
                    .OrderBy(page => page.SortOrder)
                    .Select(page => new { page.Id, page.Code, page.Name, page.ModuleCode, page.SortOrder })
                    .ToListAsync(cancellationToken);
                var actions = await db.Actions
                    .OrderBy(action => action.SortOrder)
                    .Select(action => new { action.Id, action.Code, action.Name, action.SortOrder })
                    .ToListAsync(cancellationToken);
                var permissions = await db.Permissions
                    .Select(permission => new { permission.Id, permission.PageId, permission.ActionId })
                    .ToListAsync(cancellationToken);

                return Results.Ok(new { modules, pages, actions, permissions });
            })
            .RequirePermission(WellKnownPages.Permissions, PermissionAction.View)
            .WithSummary("The global module, page and action catalogue with every permission pair.");
    }

    private static void MapPeople(RouteGroupBuilder group)
    {
        group.MapGet("/people", async (IdentityDbContext db, CancellationToken cancellationToken) =>
                Results.Ok(await db.People
                    .OrderBy(person => person.FullName)
                    .Select(person => new { person.Id, person.Code, person.FullName, person.FullNameAm, person.Phone, person.Email, person.IsActive })
                    .ToListAsync(cancellationToken)))
            .RequirePermission(WellKnownPages.People, PermissionAction.View)
            .WithSummary("List people in the church.");

        group.MapPost("/people", async (
                CreatePersonRequest request,
                IdentityDbContext db,
                CancellationToken cancellationToken) =>
            {
                if (string.IsNullOrWhiteSpace(request.Code) || request.Code.Length > 50
                    || string.IsNullOrWhiteSpace(request.FirstName) || request.FirstName.Length > 200
                    || string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Length > 400
                    || request.FatherName?.Length > 200 || request.GrandfatherName?.Length > 200
                    || request.Phone?.Length > 50 || request.Email?.Length > 256)
                {
                    return Results.Problem(title: "validation", detail: "Person fields are missing or exceed their maximum lengths.",
                        statusCode: StatusCodes.Status400BadRequest);
                }
                if (await db.People.AnyAsync(item => item.Code == request.Code, cancellationToken))
                {
                    return Results.Problem(title: "conflict", detail: "A person with this code already exists.",
                        statusCode: StatusCodes.Status409Conflict);
                }
                var person = new Person
                {
                    Code = request.Code,
                    FirstName = request.FirstName,
                    FatherName = request.FatherName,
                    GrandfatherName = request.GrandfatherName,
                    FullName = request.FullName,
                    Phone = request.Phone,
                    Email = request.Email,
                };

                db.People.Add(person);
                try
                {
                    await db.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
                {
                    return Results.Problem(title: "conflict", detail: "A person with this code already exists.",
                        statusCode: StatusCodes.Status409Conflict);
                }

                return Results.Created($"/api/identity/people/{person.Id}", new { person.Id, person.Code, person.FullName });
            })
            .RequirePermission(WellKnownPages.People, PermissionAction.Create)
            .WithSummary("Create a person.");

        group.MapDelete("/people/{id:guid}", async (
                Guid id,
                IdentityDbContext identityDb,
                ParishRegistryDbContext registryDb,
                OrganizationDbContext organizationDb,
                WorkforceDbContext workforceDb,
                GovernanceDbContext governanceDb,
                CancellationToken cancellationToken) =>
            {
                var person = await identityDb.People.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
                if (person is null)
                {
                    return Results.NotFound();
                }

                // The Person record is the shared single record of a human, so it may be referenced
                // by HR, Parish Registry, committees, positions and governance without a database
                // foreign key. Deletion is refused while any of those references still exist.
                var referenced =
                    await registryDb.Households.AnyAsync(x => x.HeadOfHouseholdPersonId == id, cancellationToken)
                    || await registryDb.MemberProfiles.AnyAsync(x => x.PersonId == id || x.ConfessorPersonId == id, cancellationToken)
                    || await registryDb.Memberships.AnyAsync(x => x.PersonId == id, cancellationToken)
                    || await registryDb.HouseholdMembers.AnyAsync(x => x.PersonId == id, cancellationToken)
                    || await registryDb.SacramentEntries.AnyAsync(x => x.PersonId == id || x.RelatedPersonId == id || x.ConfessorPersonId == id, cancellationToken)
                    || await registryDb.BaptismDetails.AnyAsync(x => x.MotherPersonId == id, cancellationToken)
                    || await organizationDb.CommitteeMemberships.AnyAsync(x => x.PersonId == id, cancellationToken)
                    || await organizationDb.PositionAssignments.AnyAsync(x => x.PersonId == id, cancellationToken)
                    || await workforceDb.Employees.AnyAsync(x => x.PersonId == id, cancellationToken)
                    || await governanceDb.BoardMeetings.AnyAsync(x => x.CalledByPersonId == id, cancellationToken)
                    || await governanceDb.MeetingDecisions.AnyAsync(x => x.ProposedByPersonId == id || x.SecondedByPersonId == id || x.ActionAssignedToPersonId == id, cancellationToken)
                    || await governanceDb.ComplianceRecords.AnyAsync(x => x.ResponsiblePersonId == id || x.VerifiedByPersonId == id, cancellationToken)
                    || await governanceDb.Correspondence.AnyAsync(x => x.AssignedToPersonId == id, cancellationToken)
                    || await identityDb.UserChurchMemberships.AnyAsync(x => x.PersonId == id, cancellationToken);
                if (referenced)
                {
                    return Results.Problem(title: "conflict", detail: "This person is referenced by other records and cannot be deleted.",
                        statusCode: StatusCodes.Status409Conflict);
                }

                identityDb.People.Remove(person);
                await identityDb.SaveChangesAsync(cancellationToken);
                return Results.NoContent();
            })
            .RequirePermission(WellKnownPages.People, PermissionAction.Delete)
            .WithSummary("Delete a person who is not referenced by any record.");
    }

    private static void MapUsers(RouteGroupBuilder group)
    {
        group.MapGet("/users", async (IdentityDbContext db, CancellationToken cancellationToken) =>
            {
                var memberUserIds = await db.UserChurchMemberships
                    .Select(membership => membership.UserId)
                    .ToListAsync(cancellationToken);

                return Results.Ok(await db.Users
                    .Where(user => memberUserIds.Contains(user.Id))
                    .OrderBy(user => user.UserName)
                    .Select(user => new { user.Id, user.UserName, user.DisplayName, user.IsActive })
                    .ToListAsync(cancellationToken));
            })
            .RequirePermission(WellKnownPages.Users, PermissionAction.View)
            .WithSummary("List the users who are members of the church.");

        group.MapPost("/users", async (
                CreateUserRequest request,
                IdentityDbContext db,
                IPasswordHasher passwordHasher,
                CancellationToken cancellationToken) =>
            {
                var normalized = request.UserName.Trim().ToUpperInvariant();
                var exists = await db.Users.AnyAsync(user => user.NormalizedUserName == normalized, cancellationToken);
                if (exists)
                {
                    return Results.Problem(
                        title: "conflict",
                        detail: $"User '{request.UserName}' already exists.",
                        statusCode: StatusCodes.Status409Conflict);
                }

                if (request.PersonId is { } personId
                    && !await db.People.AnyAsync(person => person.Id == personId, cancellationToken))
                {
                    return Results.Problem(
                        title: "validation",
                        detail: "The person does not exist in this church.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                var user = new User
                {
                    UserName = request.UserName.Trim(),
                    NormalizedUserName = normalized,
                    DisplayName = request.DisplayName,
                    PasswordHash = passwordHasher.Hash(request.Password),
                };
                db.Users.Add(user);
                await db.SaveChangesAsync(cancellationToken);

                db.UserChurchMemberships.Add(new UserChurchMembership
                {
                    UserId = user.Id,
                    PersonId = request.PersonId,
                });
                await db.SaveChangesAsync(cancellationToken);

                return Results.Created($"/api/identity/users/{user.Id}", new { user.Id, user.UserName, user.DisplayName });
            })
            .RequirePermission(WellKnownPages.Users, PermissionAction.Create)
            .WithSummary("Create a user and make them a member of the current church.");

        group.MapGet("/users/{userId:guid}/roles", async (
                Guid userId,
                IdentityDbContext db,
                CancellationToken cancellationToken) =>
            {
                var assignments = await db.UserRoleAssignments
                    .Where(assignment => assignment.UserId == userId)
                    .ToListAsync(cancellationToken);

                var assignmentIds = assignments.Select(assignment => assignment.Id).ToList();
                var scopes = await db.ScopeAssignments
                    .Where(scope => assignmentIds.Contains(scope.UserRoleAssignmentId))
                    .ToListAsync(cancellationToken);

                var roleIds = assignments.Select(assignment => assignment.RoleId).ToList();
                var roles = await db.Roles
                    .Where(role => roleIds.Contains(role.Id))
                    .Select(role => new { role.Id, role.Code, role.Name })
                    .ToListAsync(cancellationToken);
                var roleById = roles.ToDictionary(role => role.Id, role => role);

                return Results.Ok(assignments.Select(assignment => new
                {
                    assignment.Id,
                    assignment.RoleId,
                    role = roleById.TryGetValue(assignment.RoleId, out var role) ? role : null,
                    assignment.AssignedAtUtc,
                    assignment.IsActive,
                    scopes = scopes
                        .Where(scope => scope.UserRoleAssignmentId == assignment.Id)
                        .Select(scope => new { scope.OrganizationUnitId, scope.IncludeDescendants }),
                }));
            })
            .RequirePermission(WellKnownPages.RoleAssignments, PermissionAction.View)
            .WithSummary("A user's role assignments and the organization scope attached to each.");

        group.MapPost("/users/{userId:guid}/roles", async (
                Guid userId,
                AssignRoleRequest request,
                IdentityDbContext db,
                IPermissionResolver permissionResolver,
                ICurrentUser currentUser,
                IOrganizationDirectory organization,
                IClock clock,
                CancellationToken cancellationToken) =>
            {
                if (currentUser.ChurchId is not { } churchId)
                {
                    return Results.Unauthorized();
                }

                var isMember = await db.UserChurchMemberships.AnyAsync(membership => membership.UserId == userId, cancellationToken);
                if (!isMember)
                {
                    return Results.Problem(
                        title: "validation",
                        detail: "The user is not a member of this church.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                var role = await db.Roles.FirstOrDefaultAsync(entity => entity.Id == request.RoleId, cancellationToken);
                if (role is null)
                {
                    return Results.Problem(
                        title: "validation",
                        detail: "The role does not exist in this church.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                if (!role.IsActive)
                {
                    return Results.Problem(
                        title: "validation",
                        detail: "The role is not active.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                // A scope is unique per assignment, so a repeated organization unit in the request
                // is collapsed to one row.
                var scopes = request.Scopes
                    .GroupBy(scope => scope.OrganizationUnitId)
                    .Select(group => group.First())
                    .ToList();

                foreach (var scope in scopes)
                {
                    if (!await organization.UnitExistsAsync(churchId, scope.OrganizationUnitId, cancellationToken))
                    {
                        return Results.Problem(
                            title: "validation",
                            detail: $"Organization unit {scope.OrganizationUnitId} does not exist in this church.",
                            statusCode: StatusCodes.Status400BadRequest);
                    }
                }

                var existing = await db.UserRoleAssignments
                    .FirstOrDefaultAsync(assignment => assignment.UserId == userId && assignment.RoleId == request.RoleId, cancellationToken);

                var assignment = existing ?? new UserRoleAssignment
                {
                    UserId = userId,
                    RoleId = request.RoleId,
                    AssignedAtUtc = clock.UtcNow,
                    AssignedByUserId = currentUser.UserId,
                };

                if (existing is null)
                {
                    db.UserRoleAssignments.Add(assignment);
                }
                else
                {
                    assignment.IsActive = true;
                }

                await db.SaveChangesAsync(cancellationToken);

                var existingScopes = await db.ScopeAssignments
                    .Where(scope => scope.UserRoleAssignmentId == assignment.Id)
                    .ToListAsync(cancellationToken);
                db.ScopeAssignments.RemoveRange(existingScopes);

                foreach (var scope in scopes)
                {
                    db.ScopeAssignments.Add(new ScopeAssignment
                    {
                        UserRoleAssignmentId = assignment.Id,
                        OrganizationUnitId = scope.OrganizationUnitId,
                        IncludeDescendants = scope.IncludeDescendants,
                    });
                }

                await db.SaveChangesAsync(cancellationToken);

                InvalidateCurrentChurch(permissionResolver, currentUser);
                return Results.Ok(new { assignmentId = assignment.Id });
            })
            .RequirePermission(WellKnownPages.RoleAssignments, PermissionAction.Edit)
            .WithSummary("Assign a role to a user with one or more organization scopes.")
            .WithDescription("Each scope is paired with this assignment, so the role's permissions are only exercisable inside it.");

        group.MapDelete("/users/{userId:guid}/roles/{assignmentId:guid}", async (
                Guid userId,
                Guid assignmentId,
                IdentityDbContext db,
                IPermissionResolver permissionResolver,
                ICurrentUser currentUser,
                CancellationToken cancellationToken) =>
            {
                var assignment = await db.UserRoleAssignments
                    .FirstOrDefaultAsync(entity => entity.Id == assignmentId && entity.UserId == userId, cancellationToken);
                if (assignment is null)
                {
                    return Results.NotFound();
                }

                assignment.IsActive = false;
                await db.SaveChangesAsync(cancellationToken);

                InvalidateCurrentChurch(permissionResolver, currentUser);
                return Results.NoContent();
            })
            .RequirePermission(WellKnownPages.RoleAssignments, PermissionAction.Delete)
            .WithSummary("Deactivate a role assignment.");

        group.MapGet("/users/{userId:guid}/access", async (
                Guid userId,
                IPermissionResolver permissionResolver,
                ICurrentUser currentUser,
                CancellationToken cancellationToken) =>
            {
                if (currentUser.ChurchId is not { } churchId)
                {
                    return Results.Unauthorized();
                }

                var access = await permissionResolver.GetEffectiveAccessAsync(userId, churchId, cancellationToken);

                return Results.Ok(new
                {
                    userId,
                    churchId,
                    isChurchWideReader = access.IsChurchWideReader,
                    permissions = access.Permissions
                        .Select(permission => permission.ToString())
                        .OrderBy(key => key, StringComparer.Ordinal),
                    grants = access.Grants.Select(grant => new
                    {
                        grant.RoleCode,
                        permissions = grant.Permissions
                            .Select(permission => permission.ToString())
                            .OrderBy(key => key, StringComparer.Ordinal),
                        organizationUnitIds = grant.OrganizationUnitIds,
                    }),
                });
            })
            .RequirePermission(WellKnownPages.RoleAssignments, PermissionAction.View)
            .WithSummary("The effective access resolved for a user, including the per-assignment scope expansion.");
    }

    private static async Task<Dictionary<string, Guid>> BuildPermissionKeyMapAsync(
        IdentityDbContext db,
        CancellationToken cancellationToken)
    {
        var pages = await db.Pages.ToListAsync(cancellationToken);
        var actions = await db.Actions.ToListAsync(cancellationToken);
        var permissions = await db.Permissions.ToListAsync(cancellationToken);

        var pageCodeById = pages.ToDictionary(page => page.Id, page => page.Code);
        var actionCodeById = actions.ToDictionary(action => action.Id, action => action.Code);

        var map = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var permission in permissions)
        {
            if (pageCodeById.TryGetValue(permission.PageId, out var pageCode)
                && actionCodeById.TryGetValue(permission.ActionId, out var actionCode))
            {
                map[$"{pageCode}:{actionCode}"] = permission.Id;
            }
        }

        return map;
    }

    private static void InvalidateCurrentChurch(IPermissionResolver permissionResolver, ICurrentUser currentUser)
    {
        if (currentUser.ChurchId is { } churchId)
        {
            permissionResolver.InvalidateChurch(churchId);
        }
    }
}
