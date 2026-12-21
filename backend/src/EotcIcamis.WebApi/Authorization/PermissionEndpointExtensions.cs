using EotcIcamis.Core.Access;
using Microsoft.AspNetCore.Builder;

namespace EotcIcamis.WebApi.Authorization;

/// <summary>Minimal-API counterpart of <see cref="RequirePermissionAttribute"/>.</summary>
public static class PermissionEndpointExtensions
{
    /// <summary>Requires the caller to hold the given page/action permission.</summary>
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string pageCode, PermissionAction action)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(RequirePermissionAttribute.PolicyName(pageCode, action));
}
