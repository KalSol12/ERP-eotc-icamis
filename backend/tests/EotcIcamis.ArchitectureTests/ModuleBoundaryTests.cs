using System.Reflection;
using EotcIcamis.Audit.Domain;
using EotcIcamis.Core.Primitives;
using EotcIcamis.Finance.Domain;
using EotcIcamis.Governance.Domain;
using EotcIcamis.Identity.Domain;
using EotcIcamis.Organization.Domain;
using EotcIcamis.ParishRegistry.Domain;
using EotcIcamis.Platform.Domain;
using EotcIcamis.Workflow.Domain;
using EotcIcamis.Workforce.Domain;

namespace EotcIcamis.ArchitectureTests;

/// <summary>
/// Enforces Blueprint section 10.1 rule 2: a module may reference the shared kernel, and nothing
/// else. A module must never reference another module, and nothing below the composition root may
/// reference the web layer. These are the boundary rules that keep the modular monolith splittable.
/// </summary>
public class ModuleBoundaryTests
{
    private const string RootNamespace = "EotcIcamis";

    private static readonly Assembly Core = typeof(Entity).Assembly;
    private static readonly Assembly Governance = typeof(Policy).Assembly;
    private static readonly Assembly Organization = typeof(Church).Assembly;
    private static readonly Assembly Identity = typeof(User).Assembly;
    private static readonly Assembly Audit = typeof(AuditEntry).Assembly;
    private static readonly Assembly Platform = typeof(NumberSequence).Assembly;
    private static readonly Assembly Workflow = typeof(WorkflowDefinition).Assembly;
    private static readonly Assembly ParishRegistry = typeof(Household).Assembly;
    private static readonly Assembly Workforce = typeof(Employee).Assembly;
    private static readonly Assembly Finance = typeof(Account).Assembly;

    private static readonly IReadOnlyDictionary<string, Assembly> Modules = new Dictionary<string, Assembly>
    {
        ["EotcIcamis.Governance"] = Governance,
        ["EotcIcamis.Organization"] = Organization,
        ["EotcIcamis.Identity"] = Identity,
        ["EotcIcamis.Audit"] = Audit,
        ["EotcIcamis.Platform"] = Platform,
        ["EotcIcamis.Workflow"] = Workflow,
        ["EotcIcamis.ParishRegistry"] = ParishRegistry,
        ["EotcIcamis.Workforce"] = Workforce,
        ["EotcIcamis.Finance"] = Finance,
    };

    [Fact]
    public void No_module_references_another_module()
    {
        foreach (var (name, assembly) in Modules)
        {
            var referencedModules = ReferencedProjectNames(assembly)
                .Where(reference => Modules.ContainsKey(reference))
                .ToList();

            Assert.True(
                referencedModules.Count == 0,
                $"Module '{name}' must not reference other modules but references: {string.Join(", ", referencedModules)}.");
        }
    }

    [Fact]
    public void No_module_references_infrastructure_or_webapi()
    {
        foreach (var (name, assembly) in Modules)
        {
            var forbidden = ReferencedProjectNames(assembly)
                .Where(reference => reference is "EotcIcamis.Infrastructure" or "EotcIcamis.WebApi")
                .ToList();

            Assert.True(
                forbidden.Count == 0,
                $"Module '{name}' must not reference {string.Join(" or ", forbidden)}; it communicates through the shared kernel.");
        }
    }

    [Fact]
    public void The_shared_kernel_references_no_other_project()
    {
        var references = ReferencedProjectNames(Core)
            .Where(reference => reference != "EotcIcamis.Core")
            .ToList();

        Assert.True(
            references.Count == 0,
            $"The shared kernel must not reference other projects but references: {string.Join(", ", references)}.");
    }

    [Fact]
    public void Every_module_references_the_shared_kernel()
    {
        foreach (var (name, assembly) in Modules)
        {
            Assert.Contains("EotcIcamis.Core", ReferencedProjectNames(assembly));
        }
    }

    private static IEnumerable<string> ReferencedProjectNames(Assembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .Where(name => name is not null && name.StartsWith(RootNamespace, StringComparison.Ordinal))
            .Select(name => name!);
}
