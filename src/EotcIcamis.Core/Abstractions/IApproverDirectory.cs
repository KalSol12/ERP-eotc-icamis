using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// The role, position and permission codes a user holds in a church. Read by the workflow engine to
/// decide stage eligibility (Blueprint section 6.2), without the engine referencing the identity or
/// organization module.
/// </summary>
public sealed record ApproverCapabilities(
    IReadOnlySet<string> RoleCodes,
    IReadOnlySet<string> PositionCodes,
    IReadOnlySet<string> PermissionCodes);

/// <summary>
/// Read-only view of who may approve, mirroring <see cref="IOrganizationDirectory"/>: the shared
/// kernel API through which a module consults identity and organization without referencing them
/// (Blueprint section 10.1). Implemented in Infrastructure, the only project that sees every module.
/// </summary>
public interface IApproverDirectory
{
    /// <summary>
    /// The codes a user holds in a church. Positions are resolved through the user's linked Person,
    /// because positions are held by people rather than logins (Blueprint section 9.2).
    /// </summary>
    /// <remarks>
    /// A user who does not exist, is not active, or is not an active member of the church is a
    /// failure, not an empty answer: "holds nothing" is a real and different outcome for a user in
    /// good standing, and collapsing the two would turn a deactivated account into an ordinary
    /// approver who happens to be ineligible.
    /// </remarks>
    Task<Result<ApproverCapabilities>> GetCapabilitiesAsync(Guid churchId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// How many distinct principals are eligible to act at a stage, used by the all-of and majority
    /// approval modes. The eligible-role and eligible-position terms of the rule are counted;
    /// a permission-only rule returns 0 because the population cannot be enumerated from codes.
    /// </summary>
    /// <remarks>
    /// The principal counted is the user account, and only active accounts in good standing are
    /// counted. Whether an approval policy should instead count natural persons is a policy question
    /// this method does not answer.
    /// </remarks>
    Task<int> CountEligibleApproversAsync(
        Guid churchId,
        string? eligibleRoleCode,
        string? eligiblePositionCode,
        CancellationToken cancellationToken = default);
}
