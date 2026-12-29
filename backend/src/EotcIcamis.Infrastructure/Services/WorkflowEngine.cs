using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Core.Primitives;
using EotcIcamis.Core.Workflow;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Workflow.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Services;

/// <summary>
/// The shared approval engine (Blueprint section 6.1). Definitions, stages and approval-matrix
/// entries are configuration; every department uses this one engine and differs only by its
/// configuration.
/// </summary>
/// <remarks>
/// Two requirements constrain every decision. Approval is an additional gate on top of effective
/// access, not part of the access set, so an eligible approver does not need a broad grant but does
/// need the transaction to fall inside their own scope (sections 5 and 6.3). And because the same
/// few people hold several roles in one parish, self-approval is prohibited unless the stage says
/// otherwise, while delegation and acting approvers keep the workflow from stalling in a single
/// absence (section 6.4).
/// </remarks>
public sealed class WorkflowEngine : IWorkflowEngine
{
    private readonly WorkflowDbContext _db;
    private readonly IApproverDirectory _approvers;
    private readonly IPermissionResolver _permissions;
    private readonly IWorkflowSubjectDispatcher _subjects;
    private readonly IClock _clock;

    public WorkflowEngine(
        WorkflowDbContext db,
        IApproverDirectory approvers,
        IPermissionResolver permissions,
        IWorkflowSubjectDispatcher subjects,
        IClock clock)
    {
        _db = db;
        _approvers = approvers;
        _permissions = permissions;
        _subjects = subjects;
        _clock = clock;
    }

    public async Task<Result<WorkflowStart>> RaiseAsync(WorkflowRaiseRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.ChurchId == Guid.Empty)
        {
            return Result.Failure<WorkflowStart>(Error.Validation("A church is required to raise a workflow."));
        }

        if (string.IsNullOrWhiteSpace(request.Domain))
        {
            return Result.Failure<WorkflowStart>(Error.Validation("A domain is required to raise a workflow."));
        }

        if (string.IsNullOrWhiteSpace(request.SubjectType) || string.IsNullOrWhiteSpace(request.SubjectId))
        {
            return Result.Failure<WorkflowStart>(Error.Validation("The subject type and identifier are required."));
        }

        if (request.RequestedByUserId == Guid.Empty)
        {
            return Result.Failure<WorkflowStart>(Error.Validation("The requesting user is required."));
        }

        var definition = await ResolveDefinitionAsync(request, cancellationToken);
        if (definition is null)
        {
            return Result.Failure<WorkflowStart>(
                Error.NotFound($"An active workflow definition for domain '{request.Domain}'"));
        }

        var stages = await _db.WorkflowStages
            .IgnoreQueryFilters()
            .Where(stage => stage.WorkflowDefinitionId == definition.Id && stage.IsActive)
            .OrderBy(stage => stage.Sequence)
            .ToListAsync(cancellationToken);

        // The amount band decides which stage the transaction starts at.
        var amount = request.Amount ?? 0m;
        var firstStage = stages.FirstOrDefault(stage => stage.AppliesTo(amount));
        if (firstStage is null)
        {
            return Result.Failure<WorkflowStart>(Error.Validation("No workflow stage covers the transaction amount."));
        }

        var now = _clock.UtcNow;
        var instance = new WorkflowInstance
        {
            ChurchId = request.ChurchId,
            WorkflowDefinitionId = definition.Id,
            Domain = request.Domain,
            SubjectType = request.SubjectType,
            SubjectId = request.SubjectId,
            OrganizationUnitId = request.OrganizationUnitId,
            Amount = request.Amount,
            CurrentStageSequence = firstStage.Sequence,
            Status = WorkflowInstanceStatus.Running,
            RequestedByUserId = request.RequestedByUserId,
            RequestedAtUtc = now,
        };

        _db.WorkflowInstances.Add(instance);
        _db.WorkflowStageActions.Add(new WorkflowStageAction
        {
            ChurchId = request.ChurchId,
            WorkflowInstanceId = instance.Id,
            StageSequence = firstStage.Sequence,
            Action = WorkflowStageActionType.Submitted,
            ActorUserId = request.RequestedByUserId,
            ActedAtUtc = now,
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(new WorkflowStart(instance.Id, firstStage.Sequence));
    }

    public Task<bool> HasActiveDefinitionAsync(
        Guid churchId,
        string domain,
        Guid? organizationUnitId,
        CancellationToken cancellationToken = default)
    {
        if (churchId == Guid.Empty || string.IsNullOrWhiteSpace(domain))
        {
            return Task.FromResult(false);
        }

        return _db.WorkflowDefinitions
            .IgnoreQueryFilters()
            .AnyAsync(
                definition => definition.ChurchId == churchId
                              && definition.Domain == domain
                              && definition.IsActive
                              && (definition.OrganizationUnitId == null
                                  || definition.OrganizationUnitId == organizationUnitId),
                cancellationToken);
    }

    public async Task<Result<ApprovalEligibility>> EvaluateEligibilityAsync(
        Guid workflowInstanceId,
        Guid actingUserId,
        CancellationToken cancellationToken = default)
    {
        var resolved = await ResolveInstanceAsync(workflowInstanceId, cancellationToken);
        if (resolved is null)
        {
            return Result.Failure<ApprovalEligibility>(Error.NotFound("Workflow instance"));
        }

        if (resolved.Instance.Status != WorkflowInstanceStatus.Running)
        {
            return Result.Success(ApprovalEligibility.Denied(ApprovalDenialReason.WorkflowNotRunning));
        }

        if (resolved.Stage is null || resolved.Entry is null)
        {
            return Result.Success(ApprovalEligibility.Denied(ApprovalDenialReason.StageNotConfigured));
        }

        var eligibility = await EvaluateAsync(resolved, actingUserId, cancellationToken);
        return Result.Success(eligibility);
    }

    public async Task<Result<WorkflowDecisionOutcome>> DecideAsync(
        WorkflowDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.WorkflowInstanceId == Guid.Empty)
        {
            return Result.Failure<WorkflowDecisionOutcome>(Error.Validation("The workflow instance is required."));
        }

        if (request.ActingUserId == Guid.Empty)
        {
            return Result.Failure<WorkflowDecisionOutcome>(Error.Validation("The acting user is required."));
        }

        if (!Enum.IsDefined(request.Decision))
        {
            return Result.Failure<WorkflowDecisionOutcome>(Error.Validation("The decision is not a recognised approval decision."));
        }

        var resolved = await ResolveInstanceAsync(request.WorkflowInstanceId, cancellationToken);
        if (resolved is null)
        {
            return Result.Failure<WorkflowDecisionOutcome>(Error.NotFound("Workflow instance"));
        }

        if (resolved.Instance.Status != WorkflowInstanceStatus.Running)
        {
            return Result.Failure<WorkflowDecisionOutcome>(Error.Conflict("The workflow instance is not awaiting a decision."));
        }

        if (resolved.Stage is null || resolved.Entry is null)
        {
            return Result.Failure<WorkflowDecisionOutcome>(Error.Validation("No workflow stage or approval rule matches the instance."));
        }

        var eligibility = await EvaluateAsync(resolved, request.ActingUserId, cancellationToken);
        if (!eligibility.IsEligible)
        {
            return Result.Failure<WorkflowDecisionOutcome>(Error.Forbidden(Describe(eligibility.Reason)));
        }

        var instance = resolved.Instance;
        var stage = resolved.Stage;

        // Section 6.2: a rejection reason can be demanded by the stage rather than globally. The
        // requirement is checked after eligibility so that an unauthorized caller is not told how
        // the stage is configured.
        if (request.Decision == WorkflowDecision.Reject
            && stage.RequireCommentOnReject
            && string.IsNullOrWhiteSpace(request.Comment))
        {
            return Result.Failure<WorkflowDecisionOutcome>(
                Error.Validation("A rejection reason is required at this stage."));
        }

        var now = _clock.UtcNow;

        _db.WorkflowStageActions.Add(new WorkflowStageAction
        {
            ChurchId = instance.ChurchId,
            WorkflowInstanceId = instance.Id,
            StageSequence = stage.Sequence,
            Action = request.Decision == WorkflowDecision.Approve ? WorkflowStageActionType.Approved : WorkflowStageActionType.Rejected,
            ActorUserId = request.ActingUserId,
            OnBehalfOfUserId = eligibility.ActingForUserId,
            Comment = request.Comment,
            ActedAtUtc = now,
        });

        if (request.Decision == WorkflowDecision.Reject)
        {
            instance.Status = WorkflowInstanceStatus.Rejected;
            instance.CompletedAtUtc = now;
            await _db.SaveChangesAsync(cancellationToken);
            await DispatchAsync(instance, isApproved: false, cancellationToken);
            return Result.Success(new WorkflowDecisionOutcome(instance.Id, stage.Sequence, true, false, 0, 0));
        }

        // Distinct principals, not distinct logins: a delegate's approval counts for the person who
        // delegated, so a delegation cannot be used twice (Blueprint section 6.4).
        var approvers = await _db.WorkflowStageActions
            .IgnoreQueryFilters()
            .Where(action => action.WorkflowInstanceId == instance.Id
                             && action.StageSequence == stage.Sequence
                             && action.Action == WorkflowStageActionType.Approved)
            .Select(action => action.OnBehalfOfUserId ?? action.ActorUserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        // The action recorded above is not yet saved and therefore not yet visible to the query.
        var principal = eligibility.ActingForUserId ?? request.ActingUserId;
        if (!approvers.Contains(principal))
        {
            approvers.Add(principal);
        }

        var required = await RequiredApprovalsAsync(instance, stage, resolved.Entry, cancellationToken);
        if (approvers.Count < required)
        {
            await _db.SaveChangesAsync(cancellationToken);
            return Result.Success(new WorkflowDecisionOutcome(instance.Id, stage.Sequence, false, false, approvers.Count, required));
        }

        var nextStage = await NextStageAsync(instance, stage, cancellationToken);
        if (stage.IsFinal || nextStage is null)
        {
            instance.Status = WorkflowInstanceStatus.Approved;
            instance.CompletedAtUtc = now;
        }
        else
        {
            instance.CurrentStageSequence = nextStage.Sequence;
        }

        await _db.SaveChangesAsync(cancellationToken);

        // Only a completed instance is handed to the subject's module; an instance that merely
        // advanced to the next stage is still in flight.
        if (instance.Status != WorkflowInstanceStatus.Running)
        {
            await DispatchAsync(instance, instance.Status == WorkflowInstanceStatus.Approved, cancellationToken);
        }

        return Result.Success(new WorkflowDecisionOutcome(
            instance.Id,
            instance.CurrentStageSequence,
            instance.Status != WorkflowInstanceStatus.Running,
            instance.Status == WorkflowInstanceStatus.Approved,
            approvers.Count,
            required));
    }

    /// <summary>
    /// Hands a completed instance to the module that owns its subject. The instance is already
    /// committed, so a module that cannot apply the outcome leaves the workflow correct and the
    /// subject untouched rather than rolling the decision back (Blueprint section 10.1).
    /// </summary>
    private Task DispatchAsync(WorkflowInstance instance, bool isApproved, CancellationToken cancellationToken) =>
        _subjects.DispatchAsync(
            new WorkflowSubjectOutcome(
                instance.ChurchId,
                instance.Domain,
                instance.SubjectType,
                instance.SubjectId,
                isApproved),
            cancellationToken);

    /// <summary>
    /// Evaluates eligibility for the instance's current stage, resolving any delegation first so
    /// that the codes matched against the rule are those of the person the actor stands in for.
    /// </summary>
    private async Task<ApprovalEligibility> EvaluateAsync(ResolvedInstance resolved, Guid actingUserId, CancellationToken cancellationToken)
    {
        var instance = resolved.Instance;
        var stage = resolved.Stage!;
        var entry = resolved.Entry!;

        var delegatorUserId = await ResolveDelegatorAsync(instance, actingUserId, cancellationToken);
        var principalUserId = delegatorUserId ?? actingUserId;

        var capabilities = await _approvers.GetCapabilitiesAsync(instance.ChurchId, principalUserId, cancellationToken);
        if (capabilities.IsFailure)
        {
            // An unknown or deactivated principal, or one with no active membership of this church,
            // is denied as such rather than being treated as a valid user who simply holds nothing.
            var failure = capabilities.Error!.Value;
            return ApprovalEligibility.Denied(failure.Code switch
            {
                "not_found" => ApprovalDenialReason.CrossChurchAccess,
                "forbidden" => ApprovalDenialReason.UserInactive,
                _ => ApprovalDenialReason.InvalidContext,
            });
        }

        var access = await _permissions.GetEffectiveAccessAsync(principalUserId, instance.ChurchId, cancellationToken);

        var context = new ApprovalContext(
            instance.ChurchId,
            instance.Id,
            instance.RequestedByUserId,
            actingUserId,
            principalUserId,
            stage.AllowSelfApproval,
            IsWithinScope(access, instance.OrganizationUnitId),
            capabilities.Value!.RoleCodes,
            capabilities.Value.PositionCodes,
            capabilities.Value.PermissionCodes);

        var rule = new StageEligibilityRule(entry.EligibleRoleCode, entry.EligiblePositionCode, entry.EligiblePermissionCode);
        return ApprovalEvaluator.Evaluate(rule, context);
    }

    /// <summary>
    /// "Belongs to the user's authorized organization scope" from Blueprint section 6.3, expressed
    /// with the same scope sets the access formula uses.
    /// </summary>
    private static bool IsWithinScope(EffectiveAccess access, Guid? organizationUnitId)
    {
        if (access.IsChurchWideReader)
        {
            return true;
        }

        return organizationUnitId is { } unit
            ? access.Grants.Any(grant => grant.OrganizationUnitIds.Contains(unit))
            : access.Grants.Count > 0;
    }

    private async Task<int> RequiredApprovalsAsync(
        WorkflowInstance instance,
        WorkflowStage stage,
        ApprovalMatrix entry,
        CancellationToken cancellationToken)
    {
        if (stage.ApprovalMode == ApprovalMode.AnyOne)
        {
            return 1;
        }

        var population = await _approvers.CountEligibleApproversAsync(
            instance.ChurchId,
            entry.EligibleRoleCode,
            entry.EligiblePositionCode,
            cancellationToken);

        // A misconfigured stage must not deadlock silently, but it must not clear itself either:
        // at least one approval is always required.
        population = Math.Max(population, 1);

        return stage.ApprovalMode == ApprovalMode.AllOf ? population : (population / 2) + 1;
    }

    private async Task<WorkflowStage?> NextStageAsync(WorkflowInstance instance, WorkflowStage current, CancellationToken cancellationToken)
    {
        var laterStages = await _db.WorkflowStages
            .IgnoreQueryFilters()
            .Where(stage => stage.WorkflowDefinitionId == instance.WorkflowDefinitionId
                            && stage.IsActive
                            && stage.Sequence > current.Sequence)
            .OrderBy(stage => stage.Sequence)
            .ToListAsync(cancellationToken);

        var amount = instance.Amount ?? 0m;
        return laterStages.FirstOrDefault(stage => stage.AppliesTo(amount));
    }

    private async Task<WorkflowDefinition?> ResolveDefinitionAsync(WorkflowRaiseRequest request, CancellationToken cancellationToken)
    {
        var candidates = await _db.WorkflowDefinitions
            .IgnoreQueryFilters()
            .Where(definition => definition.ChurchId == request.ChurchId
                                 && definition.Domain == request.Domain
                                 && definition.IsActive
                                 && (definition.OrganizationUnitId == null
                                     || definition.OrganizationUnitId == request.OrganizationUnitId))
            .OrderByDescending(definition => definition.OrganizationUnitId != null)
            .ToListAsync(cancellationToken);

        // A unit-specific definition wins over the church-wide one.
        return candidates.FirstOrDefault();
    }

    /// <summary>
    /// Loads the instance, the stage it stands at, and the approval-matrix entry that governs that
    /// stage: the most specific unit scope wins, then the highest priority entry whose amount band
    /// covers the transaction.
    /// </summary>
    private async Task<ResolvedInstance?> ResolveInstanceAsync(Guid workflowInstanceId, CancellationToken cancellationToken)
    {
        var instance = await _db.WorkflowInstances
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(candidate => candidate.Id == workflowInstanceId, cancellationToken);

        if (instance is null)
        {
            return null;
        }

        var stage = await _db.WorkflowStages
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(candidate => candidate.WorkflowDefinitionId == instance.WorkflowDefinitionId
                                              && candidate.Sequence == instance.CurrentStageSequence
                                              && candidate.IsActive, cancellationToken);

        if (stage is null)
        {
            return new ResolvedInstance(instance, null, null);
        }

        var amount = instance.Amount ?? 0m;
        var entries = await _db.ApprovalMatrix
            .IgnoreQueryFilters()
            .Where(entry => entry.ChurchId == instance.ChurchId
                            && entry.Domain == instance.Domain
                            && entry.StageSequence == instance.CurrentStageSequence
                            && entry.IsActive
                            && (entry.OrganizationUnitId == null
                                || entry.OrganizationUnitId == instance.OrganizationUnitId))
            .OrderByDescending(entry => entry.OrganizationUnitId != null)
            .ThenByDescending(entry => entry.Priority)
            .ToListAsync(cancellationToken);

        var match = entries.FirstOrDefault(entry => entry.AppliesTo(amount));
        return new ResolvedInstance(instance, stage, match);
    }

    /// <summary>
    /// The delegation that lets the acting user stand in for an approver, if one is in effect for
    /// this domain and unit at this moment (Blueprint section 6.4).
    /// </summary>
    private async Task<Guid?> ResolveDelegatorAsync(WorkflowInstance instance, Guid actingUserId, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;

        var delegation = await _db.Delegations
            .IgnoreQueryFilters()
            .Where(candidate => candidate.ChurchId == instance.ChurchId
                                && candidate.DelegateUserId == actingUserId
                                && candidate.IsActive
                                && candidate.StartAtUtc <= now
                                && candidate.EndAtUtc >= now
                                && (candidate.Domain == null || candidate.Domain == instance.Domain)
                                && (candidate.OrganizationUnitId == null
                                    || candidate.OrganizationUnitId == instance.OrganizationUnitId))
            .OrderByDescending(candidate => candidate.Domain != null)
            .FirstOrDefaultAsync(cancellationToken);

        return delegation?.DelegatorUserId;
    }

    private static string Describe(ApprovalDenialReason reason) => reason switch
    {
        ApprovalDenialReason.WorkflowNotRunning => "The workflow instance is not awaiting a decision.",
        ApprovalDenialReason.StageNotConfigured => "No approval rule is configured for the current stage.",
        ApprovalDenialReason.OutsideScope => "The transaction falls outside the approver's organization scope.",
        ApprovalDenialReason.SelfApprovalProhibited => "Self-approval is not permitted for this stage.",
        ApprovalDenialReason.NotEligibleForStage => "The user is not an eligible approver for this stage.",
        ApprovalDenialReason.InvalidContext => "The approval request is missing required identifiers.",
        ApprovalDenialReason.UserInactive => "The approver's account is not active.",
        ApprovalDenialReason.DelegationInvalid => "The delegation under which the user is acting is not valid.",
        ApprovalDenialReason.PermissionDenied => "The user does not hold the permission this approval requires.",
        ApprovalDenialReason.CrossChurchAccess => "The user does not belong to the church that owns this transaction.",
        _ => "Approval is not permitted.",
    };

    private sealed record ResolvedInstance(WorkflowInstance Instance, WorkflowStage? Stage, ApprovalMatrix? Entry);
}
