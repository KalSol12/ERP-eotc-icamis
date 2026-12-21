namespace EotcIcamis.Core.Workflow;

/// <summary>
/// Why an approval eligibility check failed (Blueprint sections 6.3 and 6.4). <see cref="None"/> is
/// reported only alongside a successful check.
/// </summary>
/// <remarks>
/// These values are persisted as integers, so the numbering must stay stable once supplied.
/// </remarks>
public enum ApprovalDenialReason
{
    None = 0,

    /// <summary>The instance is not awaiting a decision, for example it is already approved.</summary>
    WorkflowNotRunning = 1,

    /// <summary>No approval-matrix entry and no stage matched the instance.</summary>
    StageNotConfigured = 2,

    /// <summary>The transaction falls outside the approver's organization scope.</summary>
    OutsideScope = 3,

    /// <summary>The approver is the requester and the stage does not permit self-approval.</summary>
    SelfApprovalProhibited = 4,

    /// <summary>The approver holds none of the role, position or permission the stage requires.</summary>
    NotEligibleForStage = 5,

    /// <summary>An identifier required to evaluate the approval was missing.</summary>
    InvalidContext = 6,

    /// <summary>The acting user is not active.</summary>
    UserInactive = 7,

    /// <summary>The delegation the user is acting under is not valid.</summary>
    DelegationInvalid = 8,

    /// <summary>The user lacks the permission the approval requires.</summary>
    PermissionDenied = 9,

    /// <summary>The user does not belong to the church that owns the workflow instance.</summary>
    CrossChurchAccess = 10,
}
