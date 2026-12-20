using EotcIcamis.Core.Access;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace EotcIcamis.WebApi.Authorization;

/// <summary>
/// Supplies a policy for every permission name used by <see cref="RequirePermissionAttribute"/>.
/// Permissions come from the database catalogue, which grows without a redeployment, so they cannot
/// be enumerated when authorization is configured; the policy is therefore built on first request
/// and cached by the base provider.
/// </summary>
public sealed class PermissionPolicyProvider : DefaultAuthorizationPolicyProvider
{
    public PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
        : base(options)
    {
    }

    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        var existing = await base.GetPolicyAsync(policyName);
        if (existing is not null)
        {
            return existing;
        }

        if (!policyName.StartsWith(RequirePermissionAttribute.PolicyPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var body = policyName[RequirePermissionAttribute.PolicyPrefix.Length..];
        var separator = body.LastIndexOf(':');
        if (separator <= 0
            || !Enum.TryParse<PermissionAction>(body[(separator + 1)..], ignoreCase: true, out var action))
        {
            return null;
        }

        var pageCode = body[..separator];
        return new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(pageCode, action))
            .Build();
    }
}
