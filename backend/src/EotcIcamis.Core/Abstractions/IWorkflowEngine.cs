using EotcIcamis.Core.Primitives;
using EotcIcamis.Core.Workflow;

namespace EotcIcamis.Core.Abstractions;

/// <summary>The instance that was raised and the stage now awaiting a decision.</summary>
public sealed record WorkflowStart(Guid WorkflowInstanceId, int StageSequence);

/// <summary>
/// A request to raise a workflow over a business subject. The subject is identified by type and
/// identifier so that the workflow module stays free of cross-module references (Blueprint
/// section 10.1).
/// </summary>
public sealed record WorkflowRaiseRequest(
    Guid ChurchId,
    string Domain,
    string SubjectType,
    string SubjectId,
    Guid? OrganizationUnitId,
    decimal? Amount,
    Guid RequestedByUserId);

/// <summary>
/// The decision an approver records at the instance's current stage.
/// </summary>
public enum WorkflowDecision
{
    Approve = 1,

    Reject = 2,
}

/// <summary>A request to approve or reject the stage the instance is currently at.</summary>
public sealed record WorkflowDecisionRequest(
    Guid WorkflowInstanceId,
    Guid ActingUserId,
    WorkflowDecision Decision,
    string? Comment);

/// <summary>The result of a decision: where the instance now stands and why.</summary>
public sealed record WorkflowDecisionOutcome(
    Guid WorkflowInstanceId,
    int StageSequence,
    bool IsCompleted,
    bool IsApproved,
    int ApprovalsRecorded,
    int ApprovalsRequired);

/// <summary>
/// The shared approval engine (Blueprint section 6.1). One engine serves every department; the
/// departments differ by their workflow definitions and approval-matrix entries, not by code.
/// </summary>
/// <remarks>
/// Approval is not part of the effective access set. It is an additional gate that applies only to
/// the approve and reject actions, only on a specific instance, and only when the instance is at
/// the stage the user is eligible for (Blueprint section 5).
/// </remarks>
public interface IWorkflowEngine
{
    /// <summary>
    /// Raises an instance for a subject, selecting the definition for the domain and unit, and the
    /// first stage whose amount band covers the transaction.
    /// </summary>
    Task<Result<WorkflowStart>> RaiseAsync(WorkflowRaiseRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether an active definition governs a domain and unit. A module asks this before it commits an
    /// operation, so that it can hold the operation back when a workflow is configured and let it
    /// through unchanged when none is (Blueprint section 6.1).
    /// </summary>
    Task<bool> HasActiveDefinitionAsync(Guid churchId, string domain, Guid? organizationUnitId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Evaluates whether a user may act on the instance's current stage, honouring the amount
    /// threshold, organization scope, separation of duties and any active delegation
    /// (Blueprint sections 6.3 and 6.4).
    /// </summary>
    Task<Result<ApprovalEligibility>> EvaluateEligibilityAsync(Guid workflowInstanceId, Guid actingUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records an approval or rejection. An approval advances the instance once the stage's
    /// approval mode is satisfied; a rejection completes it as rejected.
    /// </summary>
    Task<Result<WorkflowDecisionOutcome>> DecideAsync(WorkflowDecisionRequest request, CancellationToken cancellationToken = default);
}
