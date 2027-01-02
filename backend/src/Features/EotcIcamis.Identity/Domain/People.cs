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

    /// <summary>National identity number (Fayda/FIN). Unique per church when set.</summary>
    public string? NationalId { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public string? Gender { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// The login identity (Blueprint section 9.1). Kept separate from <see cref="Person"/> so that a
/// person may exist without a login. A user is a global identity that is linked to its church
/// through <see cref="UserChurchMembership"/>.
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
/// Links a user to the one church it belongs to (Blueprint section 9.1) and, optionally, to that
/// church's <see cref="Person"/> record. One login account belongs to one church, so a user has at
/// most one membership.
/// </summary>
public class UserChurchMembership : TenantEntity
{
    public Guid UserId { get; set; }

    public Guid? PersonId { get; set; }

    public bool IsActive { get; set; } = true;
}
