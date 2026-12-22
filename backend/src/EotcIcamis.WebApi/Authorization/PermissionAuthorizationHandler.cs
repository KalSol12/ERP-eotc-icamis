using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using Microsoft.AspNetCore.Authorization;

namespace EotcIcamis.WebApi.Authorization;

/// <summary>
/// Decides a <see cref="PermissionRequirement"/> by asking the permission resolver for the caller's
/// effective access in the church carried on the token. Access is never read from token claims, so
/// revoking a role takes effect on the next request (Blueprint sections 5.1 and 5.4).
/// </summary>
public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly ICurrentUser _currentUser;
    private readonly IPermissionResolver _permissionResolver;
    private readonly IOrganizationDirectory _organization;

    public PermissionAuthorizationHandler(
        ICurrentUser currentUser,
        IPermissionResolver permissionResolver,
        IOrganizationDirectory organization)
    {
        _currentUser = currentUser;
        _permissionResolver = permissionResolver;
        _organization = organization;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        // A request without a resolved user or church boundary simply fails the requirement.
        if (_currentUser.UserId is not { } userId || _currentUser.ChurchId is not { } churchId)
        {
            return;
        }

        var access = await _permissionResolver.GetEffectiveAccessAsync(userId, churchId);
        if (!access.Can(requirement.PageCode, requirement.Action))
        {
            return;
        }

        // Permission and module availability stay separate. Holding a permission does not enable
        // the module, and enabling the module does not grant the permission.
        if (requirement.PageCode != WellKnownPages.ChurchModules)
        {
            var moduleCode = PageModules.ModuleFor(requirement.PageCode);
            if (moduleCode is null
                || !await _organization.IsModuleEnabledAsync(churchId, moduleCode, context.User is null ? default : CancellationToken.None))
            {
                return;
            }
        }

        context.Succeed(requirement);
    }
}
