using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Identity.Domain;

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
