using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Primitives;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Workflow.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Services;

/// <summary>
/// Application service layer for workflow management. Provides higher-level operations
/// around the IWorkflowEngine for creating and managing workflow definitions, stages,
/// and approval matrix entries.
/// </summary>
public sealed class WorkflowApplicationService
{
    private readonly WorkflowDbContext _db;
    private readonly IWorkflowEngine _engine;
    private readonly IAuditLog _audit;
    private readonly ICurrentUser _currentUser;

    public WorkflowApplicationService(
        WorkflowDbContext db,
        IWorkflowEngine engine,
        IAuditLog audit,
        ICurrentUser currentUser)
    {
        _db = db;
        _engine = engine;
        _audit = audit;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Creates a new workflow definition with optional initial stages.
    /// </summary>
    public async Task<Result<WorkflowDefinition>> CreateDefinitionAsync(
        Guid churchId,
        string code,
        string name,
        string? nameAm,
        string domain,
        Guid? organizationUnitId,
        string? description,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result.Failure<WorkflowDefinition>(Error.Validation("Code is required."));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<WorkflowDefinition>(Error.Validation("Name is required."));
        }

        if (string.IsNullOrWhiteSpace(domain))
        {
            return Result.Failure<WorkflowDefinition>(Error.Validation("Domain is required."));
        }

        var existing = await _db.WorkflowDefinitions
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.ChurchId == churchId && d.Code == code, cancellationToken);

        if (existing is not null)
        {
            return Result.Failure<WorkflowDefinition>(
                Error.Conflict($"A workflow definition with code '{code}' already exists in this church."));
        }

        var definition = new WorkflowDefinition
        {
            ChurchId = churchId,
            Code = code,
            Name = name,
            NameAm = nameAm,
            Domain = domain,
            OrganizationUnitId = organizationUnitId,
            Description = description,
            IsActive = true,
        };

        _db.WorkflowDefinitions.Add(definition);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            new AuditRecord("Created", nameof(WorkflowDefinition), definition.Id.ToString(), churchId, null, null, null, $"{{\"code\":\"{code}\"}}"),
            cancellationToken);

        return Result.Success(definition);
    }

    /// <summary>
    /// Updates an existing workflow definition.
    /// </summary>
    public async Task<Result<WorkflowDefinition>> UpdateDefinitionAsync(
        Guid definitionId,
        string name,
        string? nameAm,
        string? description,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<WorkflowDefinition>(Error.Validation("Name is required."));
        }

        var definition = await _db.WorkflowDefinitions
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.Id == definitionId, cancellationToken);

        if (definition is null)
        {
            return Result.Failure<WorkflowDefinition>(Error.NotFound("Workflow definition"));
        }

        definition.Name = name;
        definition.NameAm = nameAm;
        definition.Description = description;
        definition.IsActive = isActive;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            new AuditRecord("Updated", nameof(WorkflowDefinition), definition.Id.ToString(), definition.ChurchId, null, null, null, $"{{\"name\":\"{name}\"}}"),
            cancellationToken);

        return Result.Success(definition);
    }

    /// <summary>
    /// Adds a stage to a workflow definition.
    /// </summary>
    public async Task<Result<WorkflowStage>> AddStageAsync(
        Guid definitionId,
        int sequence,
        string code,
        string name,
        string? nameAm,
        ApprovalMode approvalMode,
        bool isFinal,
        bool allowSelfApproval,
        bool requireCommentOnReject,
        decimal? minAmount,
        decimal? maxAmount,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result.Failure<WorkflowStage>(Error.Validation("Stage code is required."));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<WorkflowStage>(Error.Validation("Stage name is required."));
        }

        if (sequence < 1)
        {
            return Result.Failure<WorkflowStage>(Error.Validation("Sequence must be at least 1."));
        }

        var definition = await _db.WorkflowDefinitions
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.Id == definitionId, cancellationToken);

        if (definition is null)
        {
            return Result.Failure<WorkflowStage>(Error.NotFound("Workflow definition"));
        }

        var existing = await _db.WorkflowStages
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.WorkflowDefinitionId == definitionId && s.Sequence == sequence, cancellationToken);

        if (existing is not null)
        {
            return Result.Failure<WorkflowStage>(
                Error.Conflict($"A stage with sequence {sequence} already exists in this definition."));
        }

        var stage = new WorkflowStage
        {
            ChurchId = definition.ChurchId,
            WorkflowDefinitionId = definitionId,
            Sequence = sequence,
            Code = code,
            Name = name,
            NameAm = nameAm,
            ApprovalMode = approvalMode,
            IsFinal = isFinal,
            AllowSelfApproval = allowSelfApproval,
            RequireCommentOnReject = requireCommentOnReject,
            MinAmount = minAmount,
            MaxAmount = maxAmount,
            IsActive = true,
        };

        _db.WorkflowStages.Add(stage);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            new AuditRecord("Created", nameof(WorkflowStage), stage.Id.ToString(), definition.ChurchId, null, null, null, $"{{\"code\":\"{code}\",\"sequence\":{sequence}}}"),
            cancellationToken);

        return Result.Success(stage);
    }

    /// <summary>
    /// Updates an existing workflow stage.
    /// </summary>
    public async Task<Result<WorkflowStage>> UpdateStageAsync(
        Guid stageId,
        string name,
        string? nameAm,
        ApprovalMode approvalMode,
        bool isFinal,
        bool allowSelfApproval,
        bool requireCommentOnReject,
        decimal? minAmount,
        decimal? maxAmount,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<WorkflowStage>(Error.Validation("Stage name is required."));
        }

        var stage = await _db.WorkflowStages
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == stageId, cancellationToken);

        if (stage is null)
        {
            return Result.Failure<WorkflowStage>(Error.NotFound("Workflow stage"));
        }

        stage.Name = name;
        stage.NameAm = nameAm;
        stage.ApprovalMode = approvalMode;
        stage.IsFinal = isFinal;
        stage.AllowSelfApproval = allowSelfApproval;
        stage.RequireCommentOnReject = requireCommentOnReject;
        stage.MinAmount = minAmount;
        stage.MaxAmount = maxAmount;
        stage.IsActive = isActive;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            new AuditRecord("Updated", nameof(WorkflowStage), stage.Id.ToString(), stage.ChurchId, null, null, null, $"{{\"name\":\"{name}\"}}"),
            cancellationToken);

        return Result.Success(stage);
    }

    /// <summary>
    /// Configures an approval matrix entry for a stage.
    /// </summary>
    public async Task<Result<ApprovalMatrix>> ConfigureApprovalMatrixAsync(
        Guid churchId,
        string domain,
        Guid? organizationUnitId,
        int stageSequence,
        decimal? minAmount,
        decimal? maxAmount,
        string? eligibleRoleCode,
        string? eligiblePositionCode,
        string? eligiblePermissionCode,
        int priority,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(domain))
        {
            return Result.Failure<ApprovalMatrix>(Error.Validation("Domain is required."));
        }

        if (string.IsNullOrWhiteSpace(eligibleRoleCode)
            && string.IsNullOrWhiteSpace(eligiblePositionCode)
            && string.IsNullOrWhiteSpace(eligiblePermissionCode))
        {
            return Result.Failure<ApprovalMatrix>(
                Error.Validation("At least one of eligible role, position, or permission must be specified."));
        }

        var entry = new ApprovalMatrix
        {
            ChurchId = churchId,
            Domain = domain,
            OrganizationUnitId = organizationUnitId,
            StageSequence = stageSequence,
            MinAmount = minAmount,
            MaxAmount = maxAmount,
            EligibleRoleCode = eligibleRoleCode,
            EligiblePositionCode = eligiblePositionCode,
            EligiblePermissionCode = eligiblePermissionCode,
            Priority = priority,
            IsActive = true,
        };

        _db.ApprovalMatrix.Add(entry);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(
            new AuditRecord("Created", nameof(ApprovalMatrix), entry.Id.ToString(), churchId, null, null, null,
                $"{{\"domain\":\"{domain}\",\"stageSequence\":{stageSequence}}}"),
            cancellationToken);

        return Result.Success(entry);
    }

    /// <summary>
    /// Lists workflow definitions for the current church.
    /// </summary>
    public async Task<IReadOnlyList<WorkflowDefinition>> ListDefinitionsAsync(
        Guid churchId,
        CancellationToken cancellationToken = default)
    {
        return await _db.WorkflowDefinitions
            .IgnoreQueryFilters()
            .Where(d => d.ChurchId == churchId)
            .OrderBy(d => d.Domain)
            .ThenBy(d => d.Code)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Lists stages for a workflow definition.
    /// </summary>
    public async Task<IReadOnlyList<WorkflowStage>> ListStagesAsync(
        Guid definitionId,
        CancellationToken cancellationToken = default)
    {
        return await _db.WorkflowStages
            .IgnoreQueryFilters()
            .Where(s => s.WorkflowDefinitionId == definitionId)
            .OrderBy(s => s.Sequence)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Lists approval matrix entries for a church.
    /// </summary>
    public async Task<IReadOnlyList<ApprovalMatrix>> ListApprovalMatrixAsync(
        Guid churchId,
        CancellationToken cancellationToken = default)
    {
        return await _db.ApprovalMatrix
            .IgnoreQueryFilters()
            .Where(m => m.ChurchId == churchId)
            .OrderBy(m => m.Domain)
            .ThenBy(m => m.StageSequence)
            .ThenByDescending(m => m.Priority)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Lists running and completed workflow instances for a church, newest first, so that an approver
    /// can find the work awaiting them. The subject is returned by type and identifier, keeping the
    /// workflow module free of cross-module references (Blueprint section 10.1).
    /// </summary>
    public async Task<IReadOnlyList<WorkflowInstance>> ListInstancesAsync(
        Guid churchId,
        string? domain,
        WorkflowInstanceStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _db.WorkflowInstances
            .IgnoreQueryFilters()
            .Where(instance => instance.ChurchId == churchId);

        if (!string.IsNullOrWhiteSpace(domain))
        {
            query = query.Where(instance => instance.Domain == domain);
        }

        if (status is { } filter)
        {
            query = query.Where(instance => instance.Status == filter);
        }

        return await query
            .OrderByDescending(instance => instance.RequestedAtUtc)
            .Take(200)
            .ToListAsync(cancellationToken);
    }
}
