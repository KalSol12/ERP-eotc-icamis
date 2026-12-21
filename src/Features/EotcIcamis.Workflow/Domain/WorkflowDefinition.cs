using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Workflow.Domain;

/// <summary>
/// How the approvers eligible for a stage must agree before the stage clears (Blueprint section 6.2).
/// </summary>
public enum ApprovalMode
{
    /// <summary>A single eligible approver clears the stage.</summary>
    AnyOne = 0,

    /// <summary>Every eligible approver must approve.</summary>
    AllOf = 1,

    /// <summary>More than half of the eligible approvers must approve.</summary>
    Majority = 2,
}

/// <summary>
/// The configuration of one workflow for a church (Blueprint sections 6.1 and 9.4). One shared
/// engine serves every department; departments differ by their definitions, not by code. A
/// definition is scoped to a domain and, optionally, to a single organization unit so that a
/// department can override the church-wide definition.
/// </summary>
public class WorkflowDefinition : TenantEntity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? NameAm { get; set; }

    /// <summary>Business domain the definition applies to, for example finance or procurement.</summary>
    public string Domain { get; set; } = string.Empty;

    /// <summary>Null when the definition applies to the whole church rather than one unit.</summary>
    public Guid? OrganizationUnitId { get; set; }

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<WorkflowStage> Stages { get; set; } = new List<WorkflowStage>();
}

/// <summary>
/// An ordered stage of a definition (Blueprint sections 6.2 and 9.4). Stages advance in
/// <see cref="Sequence"/> order and the stage marked <see cref="IsFinal"/> completes the instance.
/// </summary>
public class WorkflowStage : TenantEntity
{
    public Guid WorkflowDefinitionId { get; set; }

    /// <summary>One-based position of the stage within the definition.</summary>
    public int Sequence { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? NameAm { get; set; }

    public ApprovalMode ApprovalMode { get; set; } = ApprovalMode.AnyOne;

    /// <summary>True for the stage that completes the instance when it clears.</summary>
    public bool IsFinal { get; set; }

    /// <summary>
    /// Whether a requester may approve their own transaction at this stage. False by default, because
    /// self-approval is prohibited for finance and procurement (Blueprint section 6.4).
    /// </summary>
    public bool AllowSelfApproval { get; set; }

    /// <summary>
    /// Whether a rejection at this stage must carry a comment. Configurable per stage so that one
    /// department can require a reason without imposing it on every workflow (Blueprint section 6.2).
    /// </summary>
    public bool RequireCommentOnReject { get; set; }

    /// <summary>Lower bound of the amount band this stage applies to; null means no lower bound.</summary>
    public decimal? MinAmount { get; set; }

    /// <summary>Upper bound of the amount band this stage applies to; null means no upper bound.</summary>
    public decimal? MaxAmount { get; set; }

    public bool IsActive { get; set; } = true;

    public bool AppliesTo(decimal amount) =>
        (MinAmount is null || amount >= MinAmount) && (MaxAmount is null || amount <= MaxAmount);
}

/// <summary>
/// The eligibility and threshold rule for a stage (Blueprint sections 6.2 and 9.3). Each entry names
/// a domain, an optional organization unit, an amount band, the stage sequence, and the eligible
/// role, position or permission. The engine resolves the most specific matching entry.
/// </summary>
public class ApprovalMatrix : TenantEntity
{
    public string Domain { get; set; } = string.Empty;

    /// <summary>Null when the entry applies church-wide rather than to one unit.</summary>
    public Guid? OrganizationUnitId { get; set; }

    /// <summary>Stage sequence this entry grants eligibility for.</summary>
    public int StageSequence { get; set; }

    public decimal? MinAmount { get; set; }

    public decimal? MaxAmount { get; set; }

    /// <summary>Eligible role code, for example "finance-head".</summary>
    public string? EligibleRoleCode { get; set; }

    /// <summary>Eligible position code, for example "DEPUTY".</summary>
    public string? EligiblePositionCode { get; set; }

    /// <summary>Eligible permission code, for page or action level grants.</summary>
    public string? EligiblePermissionCode { get; set; }

    /// <summary>Higher values are resolved first when several entries match the same stage.</summary>
    public int Priority { get; set; }

    public bool IsActive { get; set; } = true;

    public bool AppliesTo(decimal amount) =>
        (MinAmount is null || amount >= MinAmount) && (MaxAmount is null || amount <= MaxAmount);
}
