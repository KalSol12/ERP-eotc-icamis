namespace EotcIcamis.Core.Workflow;

/// <summary>The outcome of an eligibility check (Blueprint section 6.3).</summary>
public sealed record ApprovalEligibility(
    bool IsEligible,
    ApprovalDenialReason Reason,
    bool IsDelegated,
    Guid? ActingForUserId)
{
    /// <summary>Creates a denial, which must name the reason it was denied.</summary>
    public static ApprovalEligibility Denied(ApprovalDenialReason reason)
    {
        if (reason == ApprovalDenialReason.None)
        {
            throw new ArgumentException("A denial must have a denial reason.", nameof(reason));
        }

        return new(false, reason, false, null);
    }

    /// <summary>
    /// Creates an eligible outcome. Delegation and the acting-for user must agree: a delegated
    /// approval names the principal, a direct one names nobody.
    /// </summary>
    public static ApprovalEligibility Eligible(bool isDelegated, Guid? actingForUserId)
    {
        if (isDelegated && actingForUserId is null)
        {
            throw new ArgumentException(
                "Delegated approval requires a principal user.", nameof(actingForUserId));
        }

        if (!isDelegated && actingForUserId is not null)
        {
            throw new ArgumentException(
                "Non-delegated approval cannot have a principal user.", nameof(actingForUserId));
        }

        return new(true, ApprovalDenialReason.None, isDelegated, actingForUserId);
    }
}
