using EotcIcamis.Core.Access;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.WebApi.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.WebApi.Endpoints;

/// <summary>Read-only access to the append-only audit trail (Blueprint sections 5.2 and 9.4).</summary>
public static class AuditEndpoints
{
    public static IEndpointRouteBuilder MapAuditEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/audit")
            .WithTags("Audit")
            .RequireAuthorization();

        group.MapGet("/entries", async (
                AuditDbContext db,
                string? entityName,
                string? entityId,
                DateTimeOffset? from,
                DateTimeOffset? to,
                int page,
                int pageSize,
                CancellationToken cancellationToken) =>
            {
                var currentPage = page < 1 ? 1 : page;
                var size = pageSize is < 1 or > 200 ? 50 : pageSize;

                var query = db.AuditEntries.AsQueryable();
                if (!string.IsNullOrWhiteSpace(entityName))
                {
                    query = query.Where(entry => entry.EntityName == entityName);
                }

                if (!string.IsNullOrWhiteSpace(entityId))
                {
                    query = query.Where(entry => entry.EntityId == entityId);
                }

                if (from is { } fromValue)
                {
                    query = query.Where(entry => entry.OccurredAtUtc >= fromValue);
                }

                if (to is { } toValue)
                {
                    query = query.Where(entry => entry.OccurredAtUtc <= toValue);
                }

                var total = await query.CountAsync(cancellationToken);
                var items = await query
                    .OrderByDescending(entry => entry.OccurredAtUtc)
                    .Skip((currentPage - 1) * size)
                    .Take(size)
                    .Select(entry => new
                    {
                        entry.Id,
                        entry.Action,
                        entry.EntityName,
                        entry.EntityId,
                        entry.ActorUserId,
                        entry.ActorUserName,
                        entry.IpAddress,
                        entry.OccurredAtUtc,
                    })
                    .ToListAsync(cancellationToken);

                return Results.Ok(new { total, page = currentPage, pageSize = size, items });
            })
            .RequirePermission(WellKnownPages.AuditLog, PermissionAction.View)
            .WithSummary("Query the audit trail, newest first.");

        return app;
    }
}
