using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.WebApi.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.WebApi.Endpoints;

/// <summary>
/// Platform endpoints: gap-free document numbering and fiscal periods (Blueprint section 13).
/// Numbering exists in Phase 1 because every later module depends on it.
/// </summary>
public static class PlatformEndpoints
{
    public sealed record ConfigureSequenceRequest(Guid FiscalPeriodId, string Prefix, int Padding, int StartValue = 1);

    public static IEndpointRouteBuilder MapPlatformEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/platform")
            .WithTags("Platform")
            .RequireAuthorization();

        group.MapGet("/number-sequences", async (PlatformDbContext db, CancellationToken cancellationToken) =>
                Results.Ok(await db.NumberSequences
                    .OrderBy(sequence => sequence.DocumentType)
                    .Select(sequence => new
                    {
                        sequence.Id,
                        sequence.DocumentType,
                        sequence.FiscalPeriodId,
                        sequence.Prefix,
                        sequence.NextValue,
                        sequence.Padding,
                    })
                    .ToListAsync(cancellationToken)))
            .RequirePermission(WellKnownPages.NumberSequences, PermissionAction.View)
            .WithSummary("List the document number sequences of the church.");

        group.MapPut("/number-sequences/{documentType}", async (
                string documentType,
                ConfigureSequenceRequest request,
                INumberSequenceService sequences,
                ICurrentUser currentUser,
                CancellationToken cancellationToken) =>
            {
                if (currentUser.ChurchId is not { } churchId)
                {
                    return Results.Unauthorized();
                }

                await sequences.ConfigureAsync(
                    churchId, documentType, request.FiscalPeriodId, request.Prefix, request.Padding, request.StartValue, cancellationToken);
                return Results.NoContent();
            })
            .RequirePermission(WellKnownPages.NumberSequences, PermissionAction.Edit)
            .WithSummary("Create or update a document number sequence.");

        group.MapPost("/number-sequences/{documentType}/next", async (
                string documentType,
                Guid fiscalPeriodId,
                INumberSequenceService sequences,
                ICurrentUser currentUser,
                CancellationToken cancellationToken) =>
            {
                if (currentUser.ChurchId is not { } churchId)
                {
                    return Results.Unauthorized();
                }

                var number = await sequences.NextAsync(churchId, documentType, fiscalPeriodId, cancellationToken);
                return Results.Ok(new { documentType, fiscalPeriodId, number });
            })
            .RequirePermission(WellKnownPages.NumberSequences, PermissionAction.Edit)
            .WithSummary("Reserve the next document number.")
            .WithDescription("The number is issued inside its own transaction, so it is gap-free per church, document type and fiscal period.");

        group.MapGet("/fiscal-periods", async (PlatformDbContext db, CancellationToken cancellationToken) =>
                Results.Ok(await db.FiscalPeriods
                    .OrderByDescending(period => period.StartDate)
                    .Select(period => new
                    {
                        period.Id,
                        period.Name,
                        period.FiscalYear,
                        period.StartDate,
                        period.EndDate,
                        state = period.State.ToString(),
                    })
                    .ToListAsync(cancellationToken)))
            .RequirePermission(WellKnownPages.NumberSequences, PermissionAction.View)
            .WithSummary("List fiscal periods.");

        return app;
    }
}
