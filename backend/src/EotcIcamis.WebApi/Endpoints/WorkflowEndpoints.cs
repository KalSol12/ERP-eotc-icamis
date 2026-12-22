using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Core.Primitives;
using EotcIcamis.Core.Workflow;
using EotcIcamis.Infrastructure.Services;
using EotcIcamis.WebApi.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.WebApi.Endpoints;

/// <summary>
/// Workflow management endpoints (Blueprint section 6). These endpoints provide
/// configuration for workflow definitions, stages, and approval matrix entries,
/// as well as runtime operations for raising and deciding on workflow instances.
/// </summary>
public static class WorkflowEndpoints
{
    public sealed record CreateDefinitionRequest(
        string Code,
        string Name,
        string? NameAm,
        string Domain,
        Guid? OrganizationUnitId,
        string? Description);

    public sealed record UpdateDefinitionRequest(
        string Name,
        string? NameAm,
        string? Description,
        bool IsActive);

    public sealed record AddStageRequest(
        int Sequence,
        string Code,
        string Name,
        string? NameAm,
        int ApprovalMode,
        bool IsFinal,
        bool AllowSelfApproval,
        bool RequireCommentOnReject,
        decimal? MinAmount,
        decimal? MaxAmount);

    public sealed record UpdateStageRequest(
        string Name,
        string? NameAm,
        int ApprovalMode,
        bool IsFinal,
        bool AllowSelfApproval,
        bool RequireCommentOnReject,
        decimal? MinAmount,
        decimal? MaxAmount,
        bool IsActive);

    public sealed record ConfigureApprovalMatrixRequest(
        string Domain,
        Guid? OrganizationUnitId,
        int StageSequence,
        decimal? MinAmount,
        decimal? MaxAmount,
        string? EligibleRoleCode,
        string? EligiblePositionCode,
        string? EligiblePermissionCode,
        int Priority);

    public static IEndpointRouteBuilder MapWorkflowEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/workflow")
            .WithTags("Workflow")
            .RequireAuthorization();

        MapDefinitions(group);
        MapStages(group);
        MapApprovalMatrix(group);
        MapInstances(group);

        return app;
    }

    private static void MapDefinitions(RouteGroupBuilder group)
    {
        group.MapGet("/definitions", async (
                ICurrentUser currentUser,
                WorkflowApplicationService service,
                CancellationToken cancellationToken) =>
            {
                if (currentUser.ChurchId is not { } churchId)
                {
                    return Results.Unauthorized();
                }

                var definitions = await service.ListDefinitionsAsync(churchId, cancellationToken);
                return Results.Ok(definitions.Select(d => new
                {
                    d.Id,
                    d.Code,
                    d.Name,
                    d.NameAm,
                    d.Domain,
                    d.OrganizationUnitId,
                    d.Description,
                    d.IsActive,
                }));
            })
            .RequirePermission(WellKnownPages.WorkflowDefinitions, PermissionAction.View)
            .WithSummary("List workflow definitions.");

        group.MapPost("/definitions", async (
                CreateDefinitionRequest request,
                ICurrentUser currentUser,
                WorkflowApplicationService service,
                CancellationToken cancellationToken) =>
            {
                if (currentUser.ChurchId is not { } churchId)
                {
                    return Results.Unauthorized();
                }

                var result = await service.CreateDefinitionAsync(
                    churchId,
                    request.Code,
                    request.Name,
                    request.NameAm,
                    request.Domain,
                    request.OrganizationUnitId,
                    request.Description,
                    cancellationToken);

                if (result.IsFailure)
                {
                    var error = result.Error;
                    return Results.Problem(
                        title: error?.Code ?? "error",
                        detail: error?.Message ?? "An error occurred",
                        statusCode: error?.Code switch
                        {
                            "validation" => StatusCodes.Status400BadRequest,
                            "conflict" => StatusCodes.Status409Conflict,
                            _ => StatusCodes.Status500InternalServerError
                        });
                }

                var definition = result.Value!;
                return Results.Created($"/api/workflow/definitions/{definition.Id}", new
                {
                    definition.Id,
                    definition.Code,
                    definition.Name,
                });
            })
            .RequirePermission(WellKnownPages.WorkflowDefinitions, PermissionAction.Create)
            .WithSummary("Create a workflow definition.");

        group.MapPut("/definitions/{id:guid}", async (
                Guid id,
                UpdateDefinitionRequest request,
                WorkflowApplicationService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service.UpdateDefinitionAsync(
                    id,
                    request.Name,
                    request.NameAm,
                    request.Description,
                    request.IsActive,
                    cancellationToken);

                if (result.IsFailure)
                {
                    var error = result.Error;
                    return Results.Problem(
                        title: error?.Code ?? "error",
                        detail: error?.Message ?? "An error occurred",
                        statusCode: error?.Code == "not_found" ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest);
                }

                return Results.NoContent();
            })
            .RequirePermission(WellKnownPages.WorkflowDefinitions, PermissionAction.Edit)
            .WithSummary("Update a workflow definition.");
    }

    private static void MapStages(RouteGroupBuilder group)
    {
        group.MapGet("/definitions/{definitionId:guid}/stages", async (
                Guid definitionId,
                WorkflowApplicationService service,
                CancellationToken cancellationToken) =>
            {
                var stages = await service.ListStagesAsync(definitionId, cancellationToken);
                return Results.Ok(stages.Select(s => new
                {
                    s.Id,
                    s.Sequence,
                    s.Code,
                    s.Name,
                    s.NameAm,
                    s.ApprovalMode,
                    s.IsFinal,
                    s.AllowSelfApproval,
                    s.RequireCommentOnReject,
                    s.MinAmount,
                    s.MaxAmount,
                    s.IsActive,
                }));
            })
            .RequirePermission(WellKnownPages.WorkflowStages, PermissionAction.View)
            .WithSummary("List stages for a workflow definition.");

        group.MapPost("/definitions/{definitionId:guid}/stages", async (
                Guid definitionId,
                AddStageRequest request,
                WorkflowApplicationService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service.AddStageAsync(
                    definitionId,
                    request.Sequence,
                    request.Code,
                    request.Name,
                    request.NameAm,
                    (Workflow.Domain.ApprovalMode)request.ApprovalMode,
                    request.IsFinal,
                    request.AllowSelfApproval,
                    request.RequireCommentOnReject,
                    request.MinAmount,
                    request.MaxAmount,
                    cancellationToken);

                if (result.IsFailure)
                {
                    var error = result.Error;
                    var code = error?.Code ?? "error";
                    var message = error?.Message ?? "An error occurred";
                    return Results.Problem(
                        title: code,
                        detail: message,
                        statusCode: code switch
                        {
                            "validation" => StatusCodes.Status400BadRequest,
                            "conflict" => StatusCodes.Status409Conflict,
                            "not_found" => StatusCodes.Status404NotFound,
                            _ => StatusCodes.Status500InternalServerError
                        });
                }

                var stage = result.Value!;
                return Results.Created($"/api/workflow/stages/{stage.Id}", new
                {
                    stage.Id,
                    stage.Code,
                    stage.Sequence,
                });
            })
            .RequirePermission(WellKnownPages.WorkflowStages, PermissionAction.Create)
            .WithSummary("Add a stage to a workflow definition.");

        group.MapPut("/stages/{id:guid}", async (
                Guid id,
                UpdateStageRequest request,
                WorkflowApplicationService service,
                CancellationToken cancellationToken) =>
            {
                var result = await service.UpdateStageAsync(
                    id,
                    request.Name,
                    request.NameAm,
                    (Workflow.Domain.ApprovalMode)request.ApprovalMode,
                    request.IsFinal,
                    request.AllowSelfApproval,
                    request.RequireCommentOnReject,
                    request.MinAmount,
                    request.MaxAmount,
                    request.IsActive,
                    cancellationToken);

                if (result.IsFailure)
                {
                    var error = result.Error;
                    return Results.Problem(
                        title: error?.Code ?? "error",
                        detail: error?.Message ?? "An error occurred",
                        statusCode: error?.Code == "not_found" ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest);
                }

                return Results.NoContent();
            })
            .RequirePermission(WellKnownPages.WorkflowStages, PermissionAction.Edit)
            .WithSummary("Update a workflow stage.");
    }

    private static void MapApprovalMatrix(RouteGroupBuilder group)
    {
        group.MapGet("/approval-matrix", async (
                ICurrentUser currentUser,
                WorkflowApplicationService service,
                CancellationToken cancellationToken) =>
            {
                if (currentUser.ChurchId is not { } churchId)
                {
                    return Results.Unauthorized();
                }

                var entries = await service.ListApprovalMatrixAsync(churchId, cancellationToken);
                return Results.Ok(entries.Select(e => new
                {
                    e.Id,
                    e.Domain,
                    e.OrganizationUnitId,
                    e.StageSequence,
                    e.MinAmount,
                    e.MaxAmount,
                    e.EligibleRoleCode,
                    e.EligiblePositionCode,
                    e.EligiblePermissionCode,
                    e.Priority,
                    e.IsActive,
                }));
            })
            .RequirePermission(WellKnownPages.ApprovalMatrix, PermissionAction.View)
            .WithSummary("List approval matrix entries.");

        group.MapPost("/approval-matrix", async (
                ConfigureApprovalMatrixRequest request,
                ICurrentUser currentUser,
                WorkflowApplicationService service,
                CancellationToken cancellationToken) =>
            {
                if (currentUser.ChurchId is not { } churchId)
                {
                    return Results.Unauthorized();
                }

                var result = await service.ConfigureApprovalMatrixAsync(
                    churchId,
                    request.Domain,
                    request.OrganizationUnitId,
                    request.StageSequence,
                    request.MinAmount,
                    request.MaxAmount,
                    request.EligibleRoleCode,
                    request.EligiblePositionCode,
                    request.EligiblePermissionCode,
                    request.Priority,
                    cancellationToken);

                if (result.IsFailure)
                {
                    var error = result.Error;
                    return Results.Problem(
                        title: error?.Code ?? "error",
                        detail: error?.Message ?? "An error occurred",
                        statusCode: error?.Code == "validation" ? StatusCodes.Status400BadRequest : StatusCodes.Status500InternalServerError);
                }

                var entry = result.Value!;
                return Results.Created($"/api/workflow/approval-matrix/{entry.Id}", new
                {
                    entry.Id,
                    entry.Domain,
                    entry.StageSequence,
                });
            })
            .RequirePermission(WellKnownPages.ApprovalMatrix, PermissionAction.Create)
            .WithSummary("Configure an approval matrix entry.");
    }

    private static void MapInstances(RouteGroupBuilder group)
    {
        group.MapPost("/instances", async (
                WorkflowRaiseRequest request,
                IWorkflowEngine engine,
                CancellationToken cancellationToken) =>
            {
                var result = await engine.RaiseAsync(request, cancellationToken);

                if (result.IsFailure)
                {
                    var failure = result.Error!.Value;
                    return Results.Problem(
                        title: failure.Code,
                        detail: failure.Message,
                        statusCode: failure.Code switch
                        {
                            "validation" => StatusCodes.Status400BadRequest,
                            "not_found" => StatusCodes.Status404NotFound,
                            _ => StatusCodes.Status500InternalServerError
                        });
                }

                var raised = result.Value!;
                return Results.Created($"/api/workflow/instances/{raised.WorkflowInstanceId}", new
                {
                    raised.WorkflowInstanceId,
                    raised.StageSequence,
                });
            })
            .RequirePermission(WellKnownPages.WorkflowInstances, PermissionAction.Create)
            .WithSummary("Raise a workflow instance.");

        group.MapGet("/instances/{id:guid}/eligibility", async (
                Guid id,
                ICurrentUser currentUser,
                IWorkflowEngine engine,
                CancellationToken cancellationToken) =>
            {
                if (currentUser.UserId is not { } userId)
                {
                    return Results.Unauthorized();
                }

                var result = await engine.EvaluateEligibilityAsync(id, userId, cancellationToken);

                if (result.IsFailure)
                {
                    var failure = result.Error!.Value;
                    return Results.Problem(
                        title: failure.Code,
                        detail: failure.Message,
                        statusCode: StatusCodes.Status404NotFound);
                }

                var eligibility = result.Value!;
                return Results.Ok(new
                {
                    isEligible = eligibility.IsEligible,
                    reason = eligibility.Reason.ToString(),
                    actingForUserId = eligibility.ActingForUserId,
                });
            })
            .RequirePermission(WellKnownPages.WorkflowInstances, PermissionAction.View)
            .WithSummary("Check eligibility for a workflow instance.");

        group.MapPost("/instances/{id:guid}/decide", async (
                Guid id,
                WorkflowDecisionRequest request,
                IWorkflowEngine engine,
                CancellationToken cancellationToken) =>
            {
                var requestWithId = request with { WorkflowInstanceId = id };
                var result = await engine.DecideAsync(requestWithId, cancellationToken);

                if (result.IsFailure)
                {
                    var failure = result.Error!.Value;
                    return Results.Problem(
                        title: failure.Code,
                        detail: failure.Message,
                        statusCode: failure.Code switch
                        {
                            "validation" => StatusCodes.Status400BadRequest,
                            "forbidden" => StatusCodes.Status403Forbidden,
                            "conflict" => StatusCodes.Status409Conflict,
                            "not_found" => StatusCodes.Status404NotFound,
                            _ => StatusCodes.Status500InternalServerError
                        });
                }

                var decision = result.Value!;
                return Results.Ok(new
                {
                    decision.WorkflowInstanceId,
                    decision.StageSequence,
                    decision.IsCompleted,
                    decision.IsApproved,
                    decision.ApprovalsRecorded,
                    decision.ApprovalsRequired,
                });
            })
            .RequirePermission(WellKnownPages.WorkflowInstances, PermissionAction.Approve)
            .WithSummary("Approve or reject a workflow instance.");
    }
}
