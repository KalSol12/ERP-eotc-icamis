using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Workflow.Domain;

/// <summary>Lifecycle state of a running workflow (Blueprint section 9.4).</summary>
public enum WorkflowInstanceStatus
{
    Running = 0,
    Approved = 1,
    Rejected = 2,
    Cancelled = 3,
}

/// <summary>The action recorded against a stage (Blueprint section 9.4).</summary>
public enum WorkflowStageActionType
{
    Submitted = 0,
    Approved = 1,
    Rejected = 2,
    Returned = 3,
    Cancelled = 4,
}

/// <summary>
/// One running instance of a workflow over a business subject (Blueprint section 9.4). The subject is
/// referenced by type and identifier only, so the workflow module holds no cross-module foreign key
/// (Blueprint section 10.1). The stage sequence records where the instance currently stands.
/// </summary>
public class WorkflowInstance : TenantEntity
{
    public Guid WorkflowDefinitionId { get; set; }

    public string Domain { get; set; } = string.Empty;

    /// <summary>Logical name of the subject entity, for example PaymentVoucher.</summary>
    public string SubjectType { get; set; } = string.Empty;

    /// <summary>Identifier of the subject record, as text so non-GUID keys also work.</summary>
    public string SubjectId { get; set; } = string.Empty;

    /// <summary>Organization unit the transaction belongs to, for scope and eligibility checks.</summary>
    public Guid? OrganizationUnitId { get; set; }

    /// <summary>Amount under approval, when the subject carries one. Drives threshold resolution.</summary>
    public decimal? Amount { get; set; }

    /// <summary>Sequence of the stage awaiting action. Zero while the instance is being raised.</summary>
    public int CurrentStageSequence { get; set; }

    public WorkflowInstanceStatus Status { get; set; } = WorkflowInstanceStatus.Running;

    public Guid RequestedByUserId { get; set; }

    public DateTimeOffset RequestedAtUtc { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public ICollection<WorkflowStageAction> Actions { get; set; } = new List<WorkflowStageAction>();
}

/// <summary>
/// An append-only record of an action taken on an instance (Blueprint section 9.4). Actions include
/// submissions, approvals and rejections, and carry the acting user plus the user being acted for
/// when the action was taken under a delegation (Blueprint section 6.4).
/// </summary>
public class WorkflowStageAction : TenantEntity
{
    public Guid WorkflowInstanceId { get; set; }

    public int StageSequence { get; set; }

    public WorkflowStageActionType Action { get; set; }

    public Guid ActorUserId { get; set; }

    public string? ActorUserName { get; set; }

    /// <summary>Delegator the actor was acting for, when the action came from a delegation.</summary>
    public Guid? OnBehalfOfUserId { get; set; }

    public string? Comment { get; set; }

    public DateTimeOffset ActedAtUtc { get; set; }
}

/// <summary>
/// An acting approver appointment for a date-bounded period (Blueprint section 6.4). Delegation and
/// acting approvers are required, not optional: without them a parish either bypasses its own
/// controls or cannot process routine payments during a single absence. Both the delegation and every
/// action taken under it are audited.
/// </summary>
public class Delegation : TenantEntity
{
    /// <summary>The approver who would normally act.</summary>
    public Guid DelegatorUserId { get; set; }

    /// <summary>The acting approver who may act in their place.</summary>
    public Guid DelegateUserId { get; set; }

    /// <summary>Null when the delegation covers every domain.</summary>
    public string? Domain { get; set; }

    /// <summary>Null when the delegation is not restricted to one organization unit.</summary>
    public Guid? OrganizationUnitId { get; set; }

    public string Reason { get; set; } = string.Empty;

    public DateTimeOffset StartAtUtc { get; set; }

    public DateTimeOffset EndAtUtc { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsInEffect(DateTimeOffset at) =>
        IsActive && at >= StartAtUtc && at <= EndAtUtc;
}
