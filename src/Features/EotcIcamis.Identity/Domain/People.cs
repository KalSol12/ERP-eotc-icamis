using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Identity.Domain;

/// <summary>
/// The single record of a human being — staff, clergy, member or household head (Blueprint section
/// 9.1). It is deliberately shared: HR, Parish Registry, committees and positions all reference
/// this one record, which is what makes them describe the same person.
/// </summary>
public class Person : TenantEntity
{
    public string Code { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string? FatherName { get; set; }

    public string? GrandfatherName { get; set; }

    /// <summary>Full name as displayed, in the parish's preferred order.</summary>
    public string FullName { get; set; } = string.Empty;

    public string? FullNameAm { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public string? Gender { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// The login identity (Blueprint section 9.1). Kept separate from <see cref="Person"/> so that a
/// person may exist without a login. A user is a global identity that is linked to churches through
/// <see cref="UserChurchMembership"/>, which is what keeps multi-church support possible.
/// </summary>
public class User : Entity, IAuditableEntity
{
    public string UserName { get; set; } = string.Empty;

    public string NormalizedUserName { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public int FailedAccessCount { get; set; }

    public DateTimeOffset? LockoutEndUtc { get; set; }

    /// <summary>Rotated on password change; a stale value invalidates outstanding access tokens.</summary>
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

    public DateTimeOffset CreatedAtUtc { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public DateTimeOffset? ModifiedAtUtc { get; set; }

    public Guid? ModifiedByUserId { get; set; }
}

/// <summary>
/// Links a user to a church (Blueprint section 9.1). This is also the point at which a login is
/// tied to a Person for that church, so a user in two churches can be a different natural person in
/// each — or the same one, by reusing the PersonId.
/// </summary>
public class UserChurchMembership : TenantEntity
{
    public Guid UserId { get; set; }

    public Guid? PersonId { get; set; }

    public bool IsDefault { get; set; }

    public bool IsActive { get; set; } = true;
}
