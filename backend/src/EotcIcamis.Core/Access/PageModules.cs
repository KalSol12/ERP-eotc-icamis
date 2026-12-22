namespace EotcIcamis.Core.Access;

/// <summary>
/// Maps a catalogue page to the module that must be enabled before the page can be used.
/// Module availability is independent of whether a role grants the page.
/// </summary>
public static class PageModules
{
    public static string? ModuleFor(string pageCode)
    {
        if (string.IsNullOrWhiteSpace(pageCode))
        {
            return null;
        }

        var separator = pageCode.IndexOf('.');
        if (separator <= 0)
        {
            return null;
        }

        return pageCode[..separator] switch
        {
            "org" => ModuleCodes.Organization,
            "identity" => ModuleCodes.Identity,
            "audit" => ModuleCodes.Audit,
            "platform" => ModuleCodes.Platform,
            "governance" => ModuleCodes.Governance,
            "workforce" => ModuleCodes.Workforce,
            "workflow" => ModuleCodes.Workflow,
            "registry" => ModuleCodes.ParishRegistry,
            "finance" => ModuleCodes.Finance,
            "procurement" => ModuleCodes.Procurement,
            "inventory" => ModuleCodes.Inventory,
            "assets" => ModuleCodes.Assets,
            "education" => ModuleCodes.Education,
            "operations" => ModuleCodes.Operations,
            "system" => ModuleCodes.Platform,
            _ => null,
        };
    }

    /// <summary>
    /// Module enablement gate. The church-module page stays reachable so an administrator can turn
    /// a module back on; every other page requires both a mapped module and that module to be enabled.
    /// </summary>
    public static bool IsModuleGateOpen(string pageCode, bool moduleEnabled)
    {
        if (string.Equals(pageCode, WellKnownPages.ChurchModules, StringComparison.Ordinal))
        {
            return true;
        }

        return ModuleFor(pageCode) is not null && moduleEnabled;
    }
}
