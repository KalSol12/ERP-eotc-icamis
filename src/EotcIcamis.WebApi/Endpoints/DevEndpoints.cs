using EotcIcamis.Infrastructure.Seeding;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EotcIcamis.WebApi.Endpoints;

/// <summary>
/// Development-only helper endpoints. Registered only in the Development environment, so they are
/// absent from any deployed build.
/// </summary>
public static class DevEndpoints
{
    public static IEndpointRouteBuilder MapDevEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/dev").WithTags("Development").AllowAnonymous();

        group.MapPost("/seed", async (PlatformSeeder seeder, CancellationToken cancellationToken) =>
            {
                var churchId = await seeder.ProvisionDemoChurchAsync(cancellationToken);
                return Results.Ok(new
                {
                    churchId,
                    churchCode = PlatformSeeder.DemoChurchCode,
                    userName = PlatformSeeder.DemoAdminUserName,
                    password = PlatformSeeder.DemoAdminPassword,
                    note = "Sign in with POST /api/auth/login, then paste the access token into Swagger's Authorize dialog.",
                });
            })
            .WithSummary("Seed the permission catalogue, the role catalogue and a demo parish (idempotent).");

        return app;
    }
}
