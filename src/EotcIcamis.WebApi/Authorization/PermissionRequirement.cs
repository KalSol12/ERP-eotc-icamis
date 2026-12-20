using EotcIcamis.Core.Access;
using Microsoft.AspNetCore.Authorization;

namespace EotcIcamis.WebApi.Authorization;

/// <summary>
/// A single page/action permission check, produced on demand by
/// <see cref="PermissionPolicyProvider"/> for every <c>perm:page:action</c> policy name.
/// </summary>
public sealed class PermissionRequirement : IAuthorizationRequirement
{
    public PermissionRequirement(string pageCode, PermissionAction action)
    {
        PageCode = pageCode;
        Action = action;
    }

    public string PageCode { get; }

    public PermissionAction Action { get; }
}
