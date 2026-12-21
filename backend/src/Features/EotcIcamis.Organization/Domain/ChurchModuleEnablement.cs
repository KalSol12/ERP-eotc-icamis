using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Organization.Domain;

/// <summary>
/// Which modules are enabled for a church (Blueprint section 9.2). Consulted together with View
/// permission by the sidebar rule: a page is shown only when the user has View permission and the
/// module is enabled for the church.
/// </summary>
public class ChurchModuleEnablement : TenantEntity
{
    public string ModuleCode { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public DateTimeOffset? EnabledAtUtc { get; set; }
}
