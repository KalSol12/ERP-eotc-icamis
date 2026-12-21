using EotcIcamis.Core.Access;
using EotcIcamis.Infrastructure.Seeding;

namespace EotcIcamis.UnitTests.Seeding;

/// <summary>
/// Guards the seed catalogue: every permission key a role references must name a page that is
/// seeded and an action that the enum understands. This is what keeps the authorization attributes,
/// the enum and the seeded rows from drifting apart.
/// </summary>
public class CatalogueDefinitionTests
{
    [Fact]
    public void Every_page_in_the_catalogue_has_a_display_name_and_module()
    {
        foreach (var pageCode in CatalogueDefinition.PageActions.Keys)
        {
            Assert.True(
                CatalogueDefinition.Pages.ContainsKey(pageCode),
                $"Page '{pageCode}' has actions but no display name or module.");
        }
    }

    [Fact]
    public void Every_page_in_the_catalogue_names_a_module_in_the_module_catalogue()
    {
        foreach (var (pageCode, (_, moduleCode)) in CatalogueDefinition.Pages)
        {
            Assert.True(
                CatalogueDefinition.KnownModuleCodes.Contains(moduleCode),
                $"Page '{pageCode}' names module '{moduleCode}', which is not in the module catalogue.");
        }
    }

    [Fact]
    public void Every_well_known_module_code_is_in_the_catalogue()
    {
        var catalogueCodes = CatalogueDefinition.KnownModuleCodes;
        var wellKnownModules = typeof(ModuleCodes)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Select(field => (string)field.GetValue(null)!);

        foreach (var moduleCode in wellKnownModules)
        {
            Assert.Contains(moduleCode, catalogueCodes);
        }
    }

    [Fact]
    public void Every_well_known_page_is_seeded()
    {
        var seededCodes = CatalogueDefinition.Pages.Keys.ToHashSet(StringComparer.Ordinal);
        var wellKnownPages = typeof(WellKnownPages)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Select(field => (string)field.GetValue(null)!);

        foreach (var pageCode in wellKnownPages)
        {
            Assert.Contains(pageCode, seededCodes);
        }
    }

    [Fact]
    public void Every_seeded_role_permission_is_a_known_page_and_action()
    {
        var knownPages = CatalogueDefinition.Pages.Keys.ToHashSet(StringComparer.Ordinal);
        var knownActions = CatalogueDefinition.Actions.Select(action => action.Action.ToString()).ToHashSet(StringComparer.Ordinal);

        foreach (var role in CatalogueDefinition.Roles())
        {
            Assert.NotEmpty(role.Permissions);
            foreach (var key in role.Permissions)
            {
                var parts = key.Split(':');
                Assert.Equal(2, parts.Length);
                Assert.Contains(parts[0], knownPages);
                Assert.Contains(parts[1], knownActions);
            }
        }
    }

    [Fact]
    public void The_auditor_role_never_grants_export()
    {
        var auditor = CatalogueDefinition.Roles().Single(role => role.Code == WellKnownRoles.Auditor);

        Assert.DoesNotContain(auditor.Permissions, key => key.EndsWith($":{PermissionAction.Export}", StringComparison.Ordinal));
        Assert.DoesNotContain(auditor.Permissions, key => key.EndsWith($":{PermissionAction.Create}", StringComparison.Ordinal));
        Assert.DoesNotContain(auditor.Permissions, key => key.EndsWith($":{PermissionAction.Delete}", StringComparison.Ordinal));
    }

    [Fact]
    public void The_parish_administrator_holds_every_permission_in_the_catalogue()
    {
        var administrator = CatalogueDefinition.Roles().Single(role => role.Code == WellKnownRoles.ParishAdministrator);

        Assert.Equal(
            CatalogueDefinition.Everything().OrderBy(key => key, StringComparer.Ordinal),
            administrator.Permissions.OrderBy(key => key, StringComparer.Ordinal));
    }
}
