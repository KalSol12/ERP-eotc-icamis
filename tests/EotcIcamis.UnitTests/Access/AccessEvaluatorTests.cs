using EotcIcamis.Core.Access;

namespace EotcIcamis.UnitTests.Access;

/// <summary>
/// Tests for the corrected access formula of Blueprint section 5.1:
/// <c>Access = (Union of role permissions) AND Church boundary AND Organization/Department scope</c>.
/// The evaluator is pure, so these tests exercise the rules directly with no database.
/// </summary>
public class AccessEvaluatorTests
{
    private static readonly Guid ChurchId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Root = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid Child = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");
    private static readonly Guid Grandchild = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003");
    private static readonly Guid OtherRoot = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001");

    private const string FinancePage = "finance.vouchers";
    private const string RegistryPage = "registry.members";

    private static readonly IReadOnlyDictionary<Guid, Guid?> Hierarchy = new Dictionary<Guid, Guid?>
    {
        [Root] = null,
        [Child] = Root,
        [Grandchild] = Child,
        [OtherRoot] = null,
    };

    [Fact]
    public void No_church_boundary_means_no_access()
    {
        var assignment = Assignment("finance-officer", [FinancePage], (Root, includeDescendants: true));

        var access = AccessEvaluator.Evaluate(Guid.Empty, [assignment], Hierarchy, isAuditor: false);

        Assert.False(access.Can(FinancePage, PermissionAction.View));
        Assert.Same(EffectiveAccess.None.GetType(), access.GetType());
        Assert.Empty(access.Permissions);
    }

    [Fact]
    public void No_assignments_means_no_permissions()
    {
        var access = AccessEvaluator.Evaluate(ChurchId, [], Hierarchy, isAuditor: false);

        Assert.False(access.Can(FinancePage, PermissionAction.View));
        Assert.False(access.IsChurchWideReader);
    }

    [Fact]
    public void Permissions_of_multiple_roles_are_unioned()
    {
        var finance = Assignment("finance-officer", [FinancePage], (Root, includeDescendants: true));
        var clerk = Assignment("data-entry-clerk", [RegistryPage], (Root, includeDescendants: true));

        var access = AccessEvaluator.Evaluate(ChurchId, [finance, clerk], Hierarchy, isAuditor: false);

        Assert.True(access.Can(FinancePage, PermissionAction.View));
        Assert.True(access.Can(RegistryPage, PermissionAction.View));
        Assert.Equal(2, access.Permissions.Count);
    }

    [Fact]
    public void Scope_is_paired_with_its_own_role_and_not_pooled()
    {
        // The Finance role may view vouchers only inside the Finance subtree (Root). The Registry
        // role may view members only inside OtherRoot. The union of permissions must not make the
        // Finance permission exercisable in the Registry scope.
        var finance = Assignment("finance-officer", [FinancePage], (Root, includeDescendants: true));
        var registry = Assignment("registry-clerk", [RegistryPage], (OtherRoot, includeDescendants: true));

        var access = AccessEvaluator.Evaluate(ChurchId, [finance, registry], Hierarchy, isAuditor: false);

        Assert.True(access.CanOnRecord(FinancePage, PermissionAction.View, Child));
        Assert.False(access.CanOnRecord(FinancePage, PermissionAction.View, OtherRoot));

        Assert.True(access.CanOnRecord(RegistryPage, PermissionAction.View, OtherRoot));
        Assert.False(access.CanOnRecord(RegistryPage, PermissionAction.View, Child));
    }

    [Fact]
    public void Include_descendants_expands_the_scope_transitively()
    {
        var assignment = Assignment("department-head", [FinancePage], (Root, includeDescendants: true));

        var access = AccessEvaluator.Evaluate(ChurchId, [assignment], Hierarchy, isAuditor: false);

        Assert.True(access.CanOnRecord(FinancePage, PermissionAction.View, Root));
        Assert.True(access.CanOnRecord(FinancePage, PermissionAction.View, Child));
        Assert.True(access.CanOnRecord(FinancePage, PermissionAction.View, Grandchild));
        Assert.False(access.CanOnRecord(FinancePage, PermissionAction.View, OtherRoot));
    }

    [Fact]
    public void Without_include_descendants_only_the_unit_itself_is_covered()
    {
        var assignment = Assignment("department-head", [FinancePage], (Root, includeDescendants: false));

        var access = AccessEvaluator.Evaluate(ChurchId, [assignment], Hierarchy, isAuditor: false);

        Assert.True(access.CanOnRecord(FinancePage, PermissionAction.View, Root));
        Assert.False(access.CanOnRecord(FinancePage, PermissionAction.View, Child));
    }

    [Fact]
    public void Auditor_reads_anywhere_in_the_church_but_never_exports_or_writes()
    {
        var access = AccessEvaluator.Evaluate(ChurchId, [], Hierarchy, isAuditor: true);

        Assert.True(access.IsChurchWideReader);
        Assert.True(access.Can(FinancePage, PermissionAction.View));
        Assert.True(access.Can(RegistryPage, PermissionAction.Print));
        Assert.True(access.CanOnRecord(FinancePage, PermissionAction.View, OtherRoot));

        // Export is the most consequential data leak, so it is never inherited.
        Assert.False(access.Can(RegistryPage, PermissionAction.Export));
        Assert.False(access.Can(FinancePage, PermissionAction.Create));
        Assert.False(access.Can(FinancePage, PermissionAction.Delete));
    }

    [Fact]
    public void An_assignment_without_scope_covers_nothing()
    {
        var assignment = new RoleAssignmentData(
            new RoleGrantData("finance-officer", [new PermissionKey(FinancePage, PermissionAction.View)]),
            []);

        var access = AccessEvaluator.Evaluate(ChurchId, [assignment], Hierarchy, isAuditor: false);

        Assert.True(access.Can(FinancePage, PermissionAction.View));
        Assert.False(access.CanOnRecord(FinancePage, PermissionAction.View, Root));
    }

    private static RoleAssignmentData Assignment(
        string roleCode,
        IReadOnlyCollection<string> pages,
        (Guid Unit, bool IncludeDescendants) scope) =>
        new(
            new RoleGrantData(
                roleCode,
                pages.Select(page => new PermissionKey(page, PermissionAction.View)).ToList()),
            [new ScopeGrantData(scope.Unit, scope.IncludeDescendants)]);
}
