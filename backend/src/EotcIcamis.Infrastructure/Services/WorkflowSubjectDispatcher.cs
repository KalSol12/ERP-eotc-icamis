using EotcIcamis.Core.Abstractions;

namespace EotcIcamis.Infrastructure.Services;

/// <summary>
/// Routes a completed workflow to the handler that owns its subject type (Blueprint section 10.1).
/// The lookup lives here rather than in the engine, so the engine stays free of any knowledge of the
/// modules that consume it.
/// </summary>
public sealed class WorkflowSubjectDispatcher : IWorkflowSubjectDispatcher
{
    private readonly IReadOnlyList<IWorkflowSubjectHandler> _handlers;

    public WorkflowSubjectDispatcher(IEnumerable<IWorkflowSubjectHandler> handlers)
    {
        _handlers = handlers.ToList();
    }

    public async Task DispatchAsync(WorkflowSubjectOutcome outcome, CancellationToken cancellationToken = default)
    {
        foreach (var handler in _handlers)
        {
            if (!string.Equals(handler.SubjectType, outcome.SubjectType, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            await handler.ApplyAsync(outcome, cancellationToken);
        }
    }
}
