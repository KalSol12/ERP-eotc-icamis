namespace EotcIcamis.Core.Workflow;

/// <summary>
/// Evaluates whether a user may approve a transaction at its current stage. Like
/// <see cref="EotcIcamis.Core.Access.AccessEvaluator"/> this type is deliberately pure: it takes
/// plain data and returns plain data, so that the approval rules in Blueprint sections 6.3 and 6.4
/// can be unit tested directly.
/// </summary>
/// <remarks>
/// The caller has already established the facts the evaluator cannot know: that the acting user is
/// active, that any delegation is valid, that the workflow is running, and that the identifier it
/// supplies really belongs to the church and instance it claims.
/// </remarks>
public static class ApprovalEvaluator
{
    public static ApprovalEligibility Evaluate(StageEligibilityRule rule, ApprovalContext context)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(context);

        if (context.ChurchId == Guid.Empty
            || context.WorkflowInstanceId == Guid.Empty
            || context.RequesterUserId == Guid.Empty
            || context.ActingUserId == Guid.Empty
            || context.EffectivePrincipalUserId == Guid.Empty)
        {
            return ApprovalEligibility.Denied(ApprovalDenialReason.InvalidContext);
        }

        // Section 6.3: the transaction must belong to the user's authorized organization scope.
        if (!context.IsWithinScope)
        {
            return ApprovalEligibility.Denied(ApprovalDenialReason.OutsideScope);
        }

        // Section 6.4: self-approval is prohibited by default and only configurable per stage.
        // The check is made against the effective principal, so delegating to a colleague does not
        // let a requester approve their own transaction through a stand-in.
        if (context.EffectivePrincipalUserId == context.RequesterUserId && !context.AllowSelfApproval)
        {
            return ApprovalEligibility.Denied(ApprovalDenialReason.SelfApprovalProhibited);
        }

        // Section 6.3: the user must be an eligible approver for that stage and transaction.
        var matchesRule = rule.IsUnrestricted
            || (rule.EligibleRoleCode is { } roleCode && context.RoleCodes.Contains(roleCode))
            || (rule.EligiblePositionCode is { } positionCode && context.PositionCodes.Contains(positionCode))
            || (rule.EligiblePermissionCode is { } permissionCode && context.PermissionCodes.Contains(permissionCode));

        if (!matchesRule)
        {
            return ApprovalEligibility.Denied(ApprovalDenialReason.NotEligibleForStage);
        }

        var isDelegated = context.ActingUserId != context.EffectivePrincipalUserId;
        return ApprovalEligibility.Eligible(isDelegated, isDelegated ? context.EffectivePrincipalUserId : null);
    }
}
