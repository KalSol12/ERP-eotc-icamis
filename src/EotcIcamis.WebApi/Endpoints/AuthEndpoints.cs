using EotcIcamis.Core.Abstractions;
using EotcIcamis.Infrastructure.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EotcIcamis.WebApi.Endpoints;

/// <summary>Authentication endpoints: login, refresh, logout and the caller's own access summary.</summary>
public static class AuthEndpoints
{
    public sealed record LoginRequest(string UserName, string Password, Guid? ChurchId);

    public sealed record RefreshTokenRequest(string RefreshToken);

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Authentication");

        group.MapPost("/login", async (
                LoginRequest request,
                AuthService auth,
                HttpContext http,
                CancellationToken cancellationToken) =>
            {
                var result = await auth.LoginAsync(
                    request.UserName,
                    request.Password,
                    request.ChurchId,
                    http.Connection.RemoteIpAddress?.ToString(),
                    cancellationToken);
                return ApiResults.FromResult(result, Results.Ok);
            })
            .AllowAnonymous()
            .WithSummary("Authenticate and receive an access token and a refresh token.")
            .WithDescription(
                "The access token carries identity and the church boundary only. Permissions are " +
                "resolved per request, so a role change takes effect without a new token.");

        group.MapPost("/refresh", async (
                RefreshTokenRequest request,
                AuthService auth,
                HttpContext http,
                CancellationToken cancellationToken) =>
            {
                var result = await auth.RefreshAsync(
                    request.RefreshToken,
                    http.Connection.RemoteIpAddress?.ToString(),
                    cancellationToken);
                return ApiResults.FromResult(result, Results.Ok);
            })
            .AllowAnonymous()
            .WithSummary("Exchange a refresh token for a new access token.")
            .WithDescription("The presented refresh token is revoked and replaced (rotation).");

        group.MapPost("/logout", async (
                RefreshTokenRequest request,
                AuthService auth,
                CancellationToken cancellationToken) =>
            {
                var result = await auth.LogoutAsync(request.RefreshToken, cancellationToken);
                return ApiResults.FromResult(result);
            })
            .AllowAnonymous()
            .WithSummary("Revoke a refresh token.");

        group.MapGet("/me", async (
                ICurrentUser currentUser,
                IPermissionResolver permissionResolver,
                IOrganizationDirectory organization,
                CancellationToken cancellationToken) =>
            {
                if (currentUser.UserId is not { } userId || currentUser.ChurchId is not { } churchId)
                {
                    return Results.Unauthorized();
                }

                var access = await permissionResolver.GetEffectiveAccessAsync(userId, churchId, cancellationToken);
                var modules = await organization.GetEnabledModulesAsync(churchId, cancellationToken);

                return Results.Ok(new
                {
                    userId,
                    userName = currentUser.UserName,
                    churchId,
                    isChurchWideReader = access.IsChurchWideReader,
                    permissions = access.Permissions
                        .Select(permission => permission.ToString())
                        .OrderBy(key => key, StringComparer.Ordinal),
                    enabledModules = modules,
                });
            })
            .RequireAuthorization()
            .WithSummary("The caller's identity, effective permissions and enabled modules.");

        return app;
    }
}
