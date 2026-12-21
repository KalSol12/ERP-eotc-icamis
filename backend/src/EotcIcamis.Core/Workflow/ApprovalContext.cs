namespace EotcIcamis.Core.Workflow;

/// <summary>
/// Everything the eligibility rule is evaluated against. The role, position and permission codes
/// belong to the <see cref="EffectivePrincipalUserId"/>, which is the delegate when the acting user
/// is acting under a delegation (Blueprint section 6.4).
/// </summary>
/// <remarks>
/// <see cref="ChurchId"/> and <see cref="WorkflowInstanceId"/> are carried so that the caller can
/// confirm the requester and the approver belong to the same church and instance. The evaluator only
/// rejects an empty identifier; checking these ids against trusted database rows is the application
/// service's responsibility.
/// </remarks>
public sealed record ApprovalContext(
    Guid ChurchId,
    Guid WorkflowInstanceId,
    Guid RequesterUserId,
    Guid ActingUserId,
    Guid EffectivePrincipalUserId,
    bool AllowSelfApproval,
    bool IsWithinScope,
    IReadOnlySet<string> RoleCodes,
    IReadOnlySet<string> PositionCodes,
    IReadOnlySet<string> PermissionCodes);
