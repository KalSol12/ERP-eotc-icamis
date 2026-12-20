using EotcIcamis.Core.Access;
using Microsoft.AspNetCore.Authorization;

namespace EotcIcamis.WebApi.Authorization;

/// <summary>
/// Declares that an endpoint can only be called by a user whose effective access includes the given
/// page/action permission (Blueprint section 5.2). The permission is evaluated at request time
/// against the database, so a role change takes effect without reissuing tokens.
/// </summary>
/// <example>
/// <code>[RequirePermission(WellKnownPages.Roles, PermissionAction.Create)]</code>
/// </example>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class RequirePermissionAttribute : AuthorizeAttribute
{
    /// <summary>Prefix that marks a policy name as a permission check.</summary>
    public const string PolicyPrefix = "perm:";

    public RequirePermissionAttribute(string pageCode, PermissionAction action)
    {
        Policy = PolicyName(pageCode, action);
    }

    public static string PolicyName(string pageCode, PermissionAction action) =>
        $"{PolicyPrefix}{pageCode}:{action}";
}
