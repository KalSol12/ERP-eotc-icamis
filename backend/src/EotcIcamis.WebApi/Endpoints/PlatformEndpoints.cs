using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Platform.Domain;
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
    /// <summary>Mirrors the column length configured for <c>NumberSequence.Prefix</c>.</summary>
    private const int MaxPrefixLength = 50;

    /// <summary>Mirrors the column length configured for <c>NumberSequence.DocumentType</c>.</summary>
    private const int MaxDocumentTypeLength = 100;

    /// <summary>Mirrors the column length configured for <c>FiscalPeriod.Name</c>.</summary>
    private const int MaxPeriodNameLength = 100;

    /// <summary>Mirrors the column length configured for <c>FiscalPeriod.FiscalYear</c>.</summary>
    private const int MaxFiscalYearLength = 20;

    public sealed record ConfigureSequenceRequest(Guid FiscalPeriodId, string Prefix, int Padding, int StartValue = 1);

    public sealed record CreateFiscalPeriodRequest(string Name, string FiscalYear, DateOnly StartDate, DateOnly EndDate);

    public sealed record TransitionFiscalPeriodRequest(string State);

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
                PlatformDbContext db,
                INumberSequenceService sequences,
                ICurrentUser currentUser,
                CancellationToken cancellationToken) =>
            {
                if (currentUser.ChurchId is not { } churchId)
                {
                    return Results.Unauthorized();
                }

                // The service also guards these, but a request that cannot be stored is a validation
                // problem, not a server fault, so it is rejected here with a 400.
                if (string.IsNullOrWhiteSpace(documentType) || documentType.Length > MaxDocumentTypeLength)
                {
                    return Validation($"The document type must be 1 to {MaxDocumentTypeLength} characters.");
                }

                if (string.IsNullOrWhiteSpace(request.Prefix) || request.Prefix.Length > MaxPrefixLength)
                {
                    return Validation($"The prefix must be 1 to {MaxPrefixLength} characters.");
                }

                if (request.Padding < 1)
                {
                    return Validation("The padding must be at least 1.");
                }

                if (request.StartValue < 1)
                {
                    return Validation("The start value must be at least 1.");
                }

                if (await db.FiscalPeriods.AllAsync(period => period.Id != request.FiscalPeriodId, cancellationToken))
                {
                    return Validation("The fiscal period does not exist in this church.");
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
                PlatformDbContext db,
                INumberSequenceService sequences,
                ICurrentUser currentUser,
                CancellationToken cancellationToken) =>
            {
                if (currentUser.ChurchId is not { } churchId)
                {
                    return Results.Unauthorized();
                }

                var period = await db.FiscalPeriods.FirstOrDefaultAsync(period => period.Id == fiscalPeriodId, cancellationToken);
                if (period is null)
                {
                    return Results.NotFound();
                }

                if (!period.IsOpenForPosting)
                {
                    return Results.Problem(
                        title: "conflict",
                        detail: $"Fiscal period '{period.Name}' is {period.State} and is not open for posting.",
                        statusCode: StatusCodes.Status409Conflict);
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
                        period.ClosedAtUtc,
                    })
                    .ToListAsync(cancellationToken)))
            .RequirePermission(WellKnownPages.FiscalPeriods, PermissionAction.View)
            .WithSummary("List fiscal periods.");

        group.MapPost("/fiscal-periods", async (
                CreateFiscalPeriodRequest request,
                PlatformDbContext db,
                IAuditLog audit,
                CancellationToken cancellationToken) =>
            {
                if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > MaxPeriodNameLength)
                {
                    return Validation($"The name must be 1 to {MaxPeriodNameLength} characters.");
                }

                if (string.IsNullOrWhiteSpace(request.FiscalYear) || request.FiscalYear.Length > MaxFiscalYearLength)
                {
                    return Validation($"The fiscal year must be 1 to {MaxFiscalYearLength} characters.");
                }

                if (request.EndDate <= request.StartDate)
                {
                    return Validation("The end date must be after the start date.");
                }

                // A date may belong to only one period, otherwise a posting has no unambiguous period.
                // The query filter already confines this to the caller's church.
                var overlaps = await db.FiscalPeriods.AnyAsync(
                    period => period.StartDate <= request.EndDate && request.StartDate <= period.EndDate,
                    cancellationToken);
                if (overlaps)
                {
                    return Results.Problem(
                        title: "conflict",
                        detail: "The fiscal period overlaps an existing period of this church.",
                        statusCode: StatusCodes.Status409Conflict);
                }

                var period = new FiscalPeriod
                {
                    Name = request.Name,
                    FiscalYear = request.FiscalYear,
                    StartDate = request.StartDate,
                    EndDate = request.EndDate,
                    State = FiscalPeriodState.Open,
                };

                db.FiscalPeriods.Add(period);
                await db.SaveChangesAsync(cancellationToken);

                await audit.WriteAsync(
                    new AuditRecord(
                        "Created",
                        nameof(FiscalPeriod),
                        period.Id.ToString(),
                        period.ChurchId,
                        null,
                        null,
                        null,
                        $"{{\"fiscalYear\":\"{period.FiscalYear}\",\"state\":\"{period.State}\"}}"),
                    cancellationToken);

                return Results.Created($"/api/platform/fiscal-periods/{period.Id}", new { period.Id, state = period.State.ToString() });
            })
            .RequirePermission(WellKnownPages.FiscalPeriods, PermissionAction.Create)
            .WithSummary("Create a fiscal period.")
            .WithDescription("Periods of one church may not overlap in date range.");

        group.MapPost("/fiscal-periods/{id}/state", async (
                Guid id,
                TransitionFiscalPeriodRequest request,
                PlatformDbContext db,
                IAuditLog audit,
                IClock clock,
                ICurrentUser currentUser,
                CancellationToken cancellationToken) =>
            {
                if (!Enum.TryParse<FiscalPeriodState>(request.State, ignoreCase: true, out var target))
                {
                    return Validation("The target state is not a known fiscal period state.");
                }

                var period = await db.FiscalPeriods.FirstOrDefaultAsync(period => period.Id == id, cancellationToken);
                if (period is null)
                {
                    return Results.NotFound();
                }

                if (!FiscalPeriod.CanAdvance(period.State, target))
                {
                    // Reopening is a distinct, separately gated action; it is deliberately not part of
                    // this set (Blueprint section 13.2).
                    return Validation($"A fiscal period cannot move from {period.State} to {target} here.");
                }

                var previous = period.State;
                period.MoveTo(target, clock.UtcNow, currentUser.UserId);
                await db.SaveChangesAsync(cancellationToken);

                await audit.WriteAsync(
                    new AuditRecord(
                        "FiscalPeriodStateChanged",
                        nameof(FiscalPeriod),
                        period.Id.ToString(),
                        period.ChurchId,
                        null,
                        null,
                        $"{{\"state\":\"{previous}\"}}",
                        $"{{\"state\":\"{target}\"}}"),
                    cancellationToken);

                return Results.Ok(new { period.Id, state = period.State.ToString() });
            })
            .RequirePermission(WellKnownPages.FiscalPeriods, PermissionAction.Edit)
            .WithSummary("Advance a fiscal period through the year-end close.")
            .WithDescription("Open to Closing, Closing to Locked, Closing back to Open, or Locked to Closed.");

        group.MapPost("/fiscal-periods/{id}/reopen", async (
                Guid id,
                PlatformDbContext db,
                IAuditLog audit,
                IClock clock,
                ICurrentUser currentUser,
                CancellationToken cancellationToken) =>
            {
                var period = await db.FiscalPeriods.FirstOrDefaultAsync(period => period.Id == id, cancellationToken);
                if (period is null)
                {
                    return Results.NotFound();
                }

                if (!FiscalPeriod.CanReopen(period.State, FiscalPeriodState.Open))
                {
                    return Validation($"A fiscal period in state {period.State} cannot be reopened.");
                }

                var previous = period.State;
                period.MoveTo(FiscalPeriodState.Open, clock.UtcNow, currentUser.UserId);
                await db.SaveChangesAsync(cancellationToken);

                await audit.WriteAsync(
                    new AuditRecord(
                        "FiscalPeriodReopened",
                        nameof(FiscalPeriod),
                        period.Id.ToString(),
                        period.ChurchId,
                        null,
                        null,
                        $"{{\"state\":\"{previous}\"}}",
                        $"{{\"state\":\"{FiscalPeriodState.Open}\"}}"),
                    cancellationToken);

                return Results.Ok(new { period.Id, state = period.State.ToString() });
            })
            .RequirePermission(WellKnownPages.FiscalPeriods, PermissionAction.Approve)
            .WithSummary("Reopen a locked or closed fiscal period.")
            .WithDescription("Reopening is an explicit, separately permissioned and fully audited action (Blueprint section 13.2).");

        return app;
    }

    private static IResult Validation(string detail) =>
        Results.Problem(title: "validation", detail: detail, statusCode: StatusCodes.Status400BadRequest);
}
