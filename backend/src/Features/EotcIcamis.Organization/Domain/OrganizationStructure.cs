using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Organization.Domain;

/// <summary>
/// From the Organization Hierarchy (Blueprint sections 4 and 9.2). A type describes a kind of unit
/// — for example Parish, Department — and declares which functional modules are available to units
/// of that type.
/// </summary>
public class OrganizationType : TenantEntity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? NameAm { get; set; }

    /// <summary>True for the type of the single root unit of a church.</summary>
    public bool IsRoot { get; set; }

    /// <summary>
    /// When true, units of this type are leaf units and may not contain child units. The hierarchy is
    /// self-referencing and supports unlimited depth, so this flag is declarative (Blueprint
    /// section 4.3 as amended: departments may be nested).
    /// </summary>
    public bool IsLeafOnly { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Which modules are available to an organization type (Blueprint section 4). This is the
/// hierarchy half of the enablement model; <see cref="ChurchModuleEnablement"/> is the
/// per-church half.
/// </summary>
public class OrganizationTypeModule : TenantEntity
{
    public Guid OrganizationTypeId { get; set; }

    public string ModuleCode { get; set; } = string.Empty;
}

/// <summary>
/// An actual unit and its parent-child relationship for a specific church (Blueprint section 9.2).
/// The Parish is the root; the Parish Spiritual Administration Council is a Committee, not a unit
/// (Blueprint section 4.2).
/// </summary>
public class OrganizationUnit : TenantEntity
{
    public Guid OrganizationTypeId { get; set; }

    /// <summary>Null for the root unit of the church.</summary>
    public Guid? ParentId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? NameAm { get; set; }

    public string? Description { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
