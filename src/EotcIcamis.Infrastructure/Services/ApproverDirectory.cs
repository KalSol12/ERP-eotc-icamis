using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Primitives;
using EotcIcamis.Identity.Domain;
using EotcIcamis.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Services;

/// <summary>
/// Resolves the role, position and permission codes a user holds in a church, so the workflow engine
/// can decide stage eligibility without referencing the identity or organization module
/// (Blueprint section 6.2). Queries ignore the ambient query filter and constrain by the supplied
/// church id, so the answer is correct for a church other than the caller's current one.
/// </summary>
/// <remarks>
/// Because these queries deliberately bypass the ambient filter, the explicit checks here are what
/// keep the answer tenant-safe: the user must exist and be active, must be an active member of the
/// requested church, and the permissions must come only from roles that are still active.
/// </remarks>
public sealed class ApproverDirectory : IApproverDirectory
{
    private readonly IdentityDbContext _identity;
    private readonly OrganizationDbContext _organization;

    public ApproverDirectory(IdentityDbContext identity, OrganizationDbContext organization)
    {
        _identity = identity;
        _organization = organization;
    }

    public async Task<Result<ApproverCapabilities>> GetCapabilitiesAsync(Guid churchId, Guid userId, CancellationToken cancellationToken = default)
    {
        if (churchId == Guid.Empty || userId == Guid.Empty)
        {
            return Result.Failure<ApproverCapabilities>(
                Error.Validation("A church and a user are both required to resolve approver capabilities."));
        }

        var user = await _identity.Users
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        if (user is null || !user.IsActive)
        {
            return Result.Failure<ApproverCapabilities>(Error.Forbidden("The user is not active."));
        }

        var membership = await _identity.UserChurchMemberships
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                candidate => candidate.ChurchId == churchId
                             && candidate.UserId == userId
                             && candidate.IsActive,
                cancellationToken);

        if (membership is null)
        {
            return Result.Failure<ApproverCapabilities>(
                Error.NotFound("An active membership of the church for the user"));
        }

        var assignments = await _identity.UserRoleAssignments
            .IgnoreQueryFilters()
            .Where(assignment => assignment.ChurchId == churchId
                                 && assignment.UserId == userId
                                 && assignment.IsActive)
            .ToListAsync(cancellationToken);

        var assignedRoleIds = assignments.Select(assignment => assignment.RoleId).Distinct().ToList();

        // Only active roles are resolved, and their ids are the ones used to load permissions below:
        // deactivating a role has to revoke the permissions it granted, not merely hide its code.
        var activeRoles = assignedRoleIds.Count == 0
            ? new List<(Guid Id, string Code)>()
            : (await _identity.Roles
                .IgnoreQueryFilters()
                .Where(role => role.ChurchId == churchId
                               && role.IsActive
                               && assignedRoleIds.Contains(role.Id))
                .Select(role => new { role.Id, role.Code })
                .ToListAsync(cancellationToken))
                .Select(role => (role.Id, role.Code))
                .ToList();

        var activeRoleIds = activeRoles.Select(role => role.Id).ToList();
        var roleCodes = activeRoles.Select(role => role.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var rolePermissions = activeRoleIds.Count == 0
            ? new List<RolePermission>()
            : await _identity.RolePermissions
                .IgnoreQueryFilters()
                .Where(rolePermission => rolePermission.ChurchId == churchId
                                         && activeRoleIds.Contains(rolePermission.RoleId))
                .ToListAsync(cancellationToken);

        var permissionCodes = await ResolvePermissionCodesAsync(rolePermissions, cancellationToken);
        var positionCodes = await ResolvePositionCodesAsync(churchId, membership.PersonId, cancellationToken);

        return Result.Success(new ApproverCapabilities(roleCodes, positionCodes, permissionCodes));
    }

    public async Task<int> CountEligibleApproversAsync(
        Guid churchId,
        string? eligibleRoleCode,
        string? eligiblePositionCode,
        CancellationToken cancellationToken = default)
    {
        if (churchId == Guid.Empty)
        {
            return 0;
        }

        var userIds = new HashSet<Guid>();

        if (!string.IsNullOrWhiteSpace(eligibleRoleCode))
        {
            var roleIds = await _identity.Roles
                .IgnoreQueryFilters()
                .Where(role => role.ChurchId == churchId && role.IsActive && role.Code == eligibleRoleCode)
                .Select(role => role.Id)
                .ToListAsync(cancellationToken);

            if (roleIds.Count > 0)
            {
                var holders = await _identity.UserRoleAssignments
                    .IgnoreQueryFilters()
                    .Where(assignment => assignment.ChurchId == churchId
                                         && assignment.IsActive
                                         && roleIds.Contains(assignment.RoleId))
                    .Select(assignment => assignment.UserId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                userIds.UnionWith(holders);
            }
        }

        if (!string.IsNullOrWhiteSpace(eligiblePositionCode))
        {
            var positionIds = await _organization.Positions
                .IgnoreQueryFilters()
                .Where(position => position.ChurchId == churchId && position.IsActive && position.Code == eligiblePositionCode)
                .Select(position => position.Id)
                .ToListAsync(cancellationToken);

            if (positionIds.Count > 0)
            {
                var personIds = await _organization.PositionAssignments
                    .IgnoreQueryFilters()
                    .Where(assignment => assignment.ChurchId == churchId
                                         && assignment.IsActive
                                         && positionIds.Contains(assignment.PositionId))
                    .Select(assignment => assignment.PersonId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                if (personIds.Count > 0)
                {
                    var holders = await _identity.UserChurchMemberships
                        .IgnoreQueryFilters()
                        .Where(membership => membership.ChurchId == churchId
                                             && membership.IsActive
                                             && membership.PersonId != null
                                             && personIds.Contains(membership.PersonId.Value))
                        .Select(membership => membership.UserId)
                        .Distinct()
                        .ToListAsync(cancellationToken);

                    userIds.UnionWith(holders);
                }
            }
        }

        if (userIds.Count == 0)
        {
            return 0;
        }

        // A deactivated account must not be counted, however recently it held the role or position.
        var activeUserIds = await _identity.Users
            .Where(user => user.IsActive && userIds.Contains(user.Id))
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);

        return activeUserIds.Count;
    }

    /// <summary>
    /// Permission codes are page/action pairs rendered the same way as
    /// <see cref="EotcIcamis.Core.Access.PermissionKey"/>, for example "finance.vouchers:Approve".
    /// Only the pages and actions the user's own permissions reference are read, rather than the
    /// whole catalogue.
    /// </summary>
    private async Task<IReadOnlySet<string>> ResolvePermissionCodesAsync(
        IReadOnlyCollection<RolePermission> rolePermissions,
        CancellationToken cancellationToken)
    {
        var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (rolePermissions.Count == 0)
        {
            return codes;
        }

        var permissionIds = rolePermissions
            .Select(rolePermission => rolePermission.PermissionId)
            .Distinct()
            .ToList();

        var permissions = await _identity.Permissions
            .IgnoreQueryFilters()
            .Where(permission => permissionIds.Contains(permission.Id))
            .Select(permission => new { permission.PageId, permission.ActionId })
            .ToListAsync(cancellationToken);

        if (permissions.Count == 0)
        {
            return codes;
        }

        var pageIds = permissions.Select(permission => permission.PageId).Distinct().ToList();
        var actionIds = permissions.Select(permission => permission.ActionId).Distinct().ToList();

        var pageCodeById = await _identity.Pages
            .IgnoreQueryFilters()
            .Where(page => pageIds.Contains(page.Id))
            .ToDictionaryAsync(page => page.Id, page => page.Code, cancellationToken);

        var actionCodeById = await _identity.Actions
            .IgnoreQueryFilters()
            .Where(action => actionIds.Contains(action.Id))
            .ToDictionaryAsync(action => action.Id, action => action.Code, cancellationToken);

        foreach (var permission in permissions)
        {
            if (pageCodeById.TryGetValue(permission.PageId, out var pageCode)
                && actionCodeById.TryGetValue(permission.ActionId, out var actionCode))
            {
                codes.Add($"{pageCode}:{actionCode}");
            }
        }

        return codes;
    }

    /// <summary>
    /// Positions belong to a Person rather than to a login, so they are resolved from the person the
    /// membership links the user to (Blueprint section 9.2).
    /// </summary>
    private async Task<IReadOnlySet<string>> ResolvePositionCodesAsync(Guid churchId, Guid? personId, CancellationToken cancellationToken)
    {
        var positionCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (personId is not { } person)
        {
            return positionCodes;
        }

        var positionIds = await _organization.PositionAssignments
            .IgnoreQueryFilters()
            .Where(assignment => assignment.ChurchId == churchId
                                 && assignment.PersonId == person
                                 && assignment.IsActive)
            .Select(assignment => assignment.PositionId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (positionIds.Count == 0)
        {
            return positionCodes;
        }

        var codes = await _organization.Positions
            .IgnoreQueryFilters()
            .Where(position => position.ChurchId == churchId && position.IsActive && positionIds.Contains(position.Id))
            .Select(position => position.Code)
            .ToListAsync(cancellationToken);

        positionCodes.UnionWith(codes);
        return positionCodes;
    }
}
