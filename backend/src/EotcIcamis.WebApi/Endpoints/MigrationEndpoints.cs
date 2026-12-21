using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Core.Primitives;
using EotcIcamis.Infrastructure.DataMigration;
using EotcIcamis.WebApi.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace EotcIcamis.WebApi.Endpoints;

/// <summary>
/// Data migration endpoints for migrating data from a legacy database.
/// Restricted to administrators only.
/// </summary>
public static class MigrationEndpoints
{
    public sealed record ValidateRequest;
    public sealed record MigrateRequest(string Module, bool DryRun = false);

    public static IEndpointRouteBuilder MapMigrationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/migration")
            .WithTags("Migration")
            .RequireAuthorization();

        group.MapPost("/validate", async (
                LegacyDatabaseOptions options,
                CancellationToken cancellationToken) =>
            {
                // Placeholder for validation logic
                await Task.CompletedTask;
                return Results.Ok(new { valid = true, message = "Migration validation not yet implemented" });
            })
            .RequirePermission(WellKnownPages.SystemMigration, PermissionAction.View)
            .WithSummary("Validate legacy database connection and schema.");

        group.MapPost("/execute", async (
                MigrateRequest request,
                CancellationToken cancellationToken) =>
            {
                // Placeholder for migration logic
                await Task.CompletedTask;
                return Results.Ok(new { message = $"Migration for {request.Module} not yet implemented" });
            })
            .RequirePermission(WellKnownPages.SystemMigration, PermissionAction.Create)
            .WithSummary("Execute data migration for a specific module.");

        return app;
    }
}
