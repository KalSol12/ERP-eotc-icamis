namespace EotcIcamis.Core.Workflow;

/// <summary>
/// The resolved eligibility rule for one stage, taken from the approval matrix (Blueprint
/// section 6.2). Any term left null does not restrict eligibility; the terms that are set are
/// alternatives, so any one of them qualifies the approver.
/// </summary>
public sealed record StageEligibilityRule(
    string? EligibleRoleCode,
    string? EligiblePositionCode,
    string? EligiblePermissionCode)
{
    /// <summary>True when the rule names no role, position or permission, so anyone in scope qualifies.</summary>
    public bool IsUnrestricted =>
        EligibleRoleCode is null && EligiblePositionCode is null && EligiblePermissionCode is null;

    /// <summary>
    /// Rejects a rule that names a term as an empty or whitespace string: a null term means "not
    /// restricted", while an empty one is a configuration mistake that would match nothing.
    /// </summary>
    public void Validate()
    {
        ValidateCode(EligibleRoleCode, nameof(EligibleRoleCode));
        ValidateCode(EligiblePositionCode, nameof(EligiblePositionCode));
        ValidateCode(EligiblePermissionCode, nameof(EligiblePermissionCode));
    }

    private static void ValidateCode(string? code, string name)
    {
        if (code is not null && string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException($"{name} cannot be empty or whitespace.", name);
        }
    }
}
