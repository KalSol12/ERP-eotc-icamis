using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Identity.Domain;

/// <summary>
/// A software module in the catalogue (Blueprint section 9.2). Modules group the pages they own, so
/// that a page is reachable only when its module is enabled for the church and the user holds View
/// permission. Like <see cref="Page"/>, the catalogue is shared across churches; only enablement
/// (<c>ChurchModuleEnablement</c>) is per church. The <c>ModuleCodes</c> constants are the code-level
/// mirror of this table and must keep the same codes.
/// </summary>
public class Module : Entity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    /// <summary>Whether a newly created church has this module enabled by default.</summary>
    public bool IsEnabledByDefault { get; set; }
}

/// <summary>
/// A page in the permission catalogue (Blueprint sections 5.2 and 9.3). The catalogue is managed in
/// the database and is shared across churches, so that the page and action codes a deployment
/// authorizes against are uniform; only the role-to-permission bindings are per church.
/// </summary>
public class Page : Entity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string ModuleCode { get; set; } = string.Empty;

    /// <summary>True when the page may be reached without authentication, for example a health page.</summary>
    public bool IsPublic { get; set; }

    public int SortOrder { get; set; }
}

/// <summary>
/// An action in the permission catalogue. Named AppAction to avoid colliding with
/// <see cref="System.Action"/>. Typical actions include View, Create, Edit, Delete, Approve,
/// Reject, Print, Export and Import (Blueprint section 5.2).
/// </summary>
public class AppAction : Entity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}

/// <summary>
/// A page/action pair, the unit in which permissions are granted (Blueprint section 9.3).
/// </summary>
public class Permission : Entity
{
    public Guid PageId { get; set; }

    public Guid ActionId { get; set; }
}
