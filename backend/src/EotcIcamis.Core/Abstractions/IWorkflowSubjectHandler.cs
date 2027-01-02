namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// The outcome of a workflow that has stopped running, delivered to the module that owns the subject.
/// The workflow module refers to the subject by type and identifier only, so it cannot apply the
/// outcome itself (Blueprint section 10.1).
/// </summary>
public sealed record WorkflowSubjectOutcome(
    Guid ChurchId,
    string Domain,
    string SubjectType,
    string SubjectId,
    bool IsApproved);

/// <summary>
/// Applies the outcome of a completed workflow to the business subject. The direction is inverted
/// rather than referenced: the module owning the subject implements this, and the shared engine calls
/// it through <see cref="IWorkflowSubjectDispatcher"/>. A module that raises no workflows simply does
/// not implement it.
/// </summary>
public interface IWorkflowSubjectHandler
{
    /// <summary>The subject type this handler applies, for example ParishMembership.</summary>
    string SubjectType { get; }

    /// <summary>
    /// Applies a completed workflow to its subject. The workflow has already been committed, so an
    /// implementation must be idempotent and must not assume the subject is still awaiting the outcome.
    /// </summary>
    Task ApplyAsync(WorkflowSubjectOutcome outcome, CancellationToken cancellationToken = default);
}

/// <summary>
/// Routes a completed workflow to the handler that owns its subject type. Keeping the lookup here
/// rather than in the engine leaves the engine free of any knowledge of the modules that consume it.
/// </summary>
public interface IWorkflowSubjectDispatcher
{
    /// <summary>
    /// Delivers the outcome to every handler that claims the subject type. A subject type no module
    /// claims — for example one configured ahead of the module that will own it — is ignored.
    /// </summary>
    Task DispatchAsync(WorkflowSubjectOutcome outcome, CancellationToken cancellationToken = default);
}
