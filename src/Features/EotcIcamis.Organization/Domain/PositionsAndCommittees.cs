using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Organization.Domain;

/// <summary>
/// A job position or office such as Administrator, Deputy, General Secretary or Department Head
/// (Blueprint sections 4.1, 4.3 and 9.2). A position is not a department.
/// </summary>
public class Position : TenantEntity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? NameAm { get; set; }

    public string? Description { get; set; }

    /// <summary>
    /// The organization type this position belongs to, when a position is specific to a type of
    /// unit. Null when the position is usable anywhere in the church.
    /// </summary>
    public Guid? OrganizationTypeId { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// A governing or standing body (Blueprint sections 4.2 and 9.2). The Parish Spiritual
/// Administration Council is a Committee with CommitteeMembership records, not an organization
/// unit.
/// </summary>
public class Committee : TenantEntity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? NameAm { get; set; }

    public string? Description { get; set; }

    /// <summary>The unit the committee belongs to, when it is attached to one.</summary>
    public Guid? OrganizationUnitId { get; set; }

    public DateOnly? FormedDate { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// A Person in a Committee, with role and term (Blueprint section 9.2). PersonId references the
/// identity module by identifier only; modules never navigate another module's entities
/// (Blueprint section 9.5).
/// </summary>
public class CommitteeMembership : TenantEntity
{
    public Guid CommitteeId { get; set; }

    public Guid PersonId { get; set; }

    /// <summary>Role in the committee, for example Member, Chairperson or Secretary.</summary>
    public string RoleInCommittee { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// A Person holding a Position in an OrganizationUnit, with start and end dates (Blueprint
/// sections 4.3 and 9.2). This is how department heads are represented while departments remain
/// leaf units.
/// </summary>
public class PositionAssignment : TenantEntity
{
    public Guid PersonId { get; set; }

    public Guid PositionId { get; set; }

    public Guid OrganizationUnitId { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public bool IsPrimary { get; set; }

    public bool IsActive { get; set; } = true;
}
