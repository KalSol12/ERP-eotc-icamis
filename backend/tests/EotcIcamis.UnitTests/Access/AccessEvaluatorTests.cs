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
    private static readonly Guid UnknownUnit = Guid.Parse("cccccccc-0000-0000-0000-000000000001");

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

        var access = AccessEvaluator.Evaluate(Guid.Empty, [assignment], Hierarchy);

        Assert.False(access.Can(FinancePage, PermissionAction.View));
        Assert.Same(EffectiveAccess.None.GetType(), access.GetType());
        Assert.Empty(access.Permissions);
    }

    [Fact]
    public void No_assignments_means_no_permissions()
    {
        var access = AccessEvaluator.Evaluate(ChurchId, [], Hierarchy);

        Assert.False(access.Can(FinancePage, PermissionAction.View));
        Assert.False(access.IsChurchWideReader);
    }

    [Fact]
    public void Permissions_of_multiple_roles_are_unioned()
    {
        var finance = Assignment("finance-officer", [FinancePage], (Root, includeDescendants: true));
        var clerk = Assignment("data-entry-clerk", [RegistryPage], (Root, includeDescendants: true));

        var access = AccessEvaluator.Evaluate(ChurchId, [finance, clerk], Hierarchy);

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

        var access = AccessEvaluator.Evaluate(ChurchId, [finance, registry], Hierarchy);

        Assert.True(access.CanOnRecord(FinancePage, PermissionAction.View, Child));
        Assert.False(access.CanOnRecord(FinancePage, PermissionAction.View, OtherRoot));

        Assert.True(access.CanOnRecord(RegistryPage, PermissionAction.View, OtherRoot));
        Assert.False(access.CanOnRecord(RegistryPage, PermissionAction.View, Child));
    }

    [Fact]
    public void Include_descendants_expands_the_scope_transitively()
    {
        var assignment = Assignment("department-head", [FinancePage], (Root, includeDescendants: true));

        var access = AccessEvaluator.Evaluate(ChurchId, [assignment], Hierarchy);

        Assert.True(access.CanOnRecord(FinancePage, PermissionAction.View, Root));
        Assert.True(access.CanOnRecord(FinancePage, PermissionAction.View, Child));
        Assert.True(access.CanOnRecord(FinancePage, PermissionAction.View, Grandchild));
        Assert.False(access.CanOnRecord(FinancePage, PermissionAction.View, OtherRoot));
    }

    [Fact]
    public void Without_include_descendants_only_the_unit_itself_is_covered()
    {
        var assignment = Assignment("department-head", [FinancePage], (Root, includeDescendants: false));

        var access = AccessEvaluator.Evaluate(ChurchId, [assignment], Hierarchy);

        Assert.True(access.CanOnRecord(FinancePage, PermissionAction.View, Root));
        Assert.False(access.CanOnRecord(FinancePage, PermissionAction.View, Child));
    }

    [Fact]
    public void Auditor_role_is_derived_from_the_assignment_and_reads_anywhere_in_the_church()
    {
        // No isAuditor flag is passed: the carve-out is granted only because the user actually holds
        // the Auditor role.
        var auditor = new RoleAssignmentData(new RoleGrantData(WellKnownRoles.Auditor, []), []);

        var access = AccessEvaluator.Evaluate(ChurchId, [auditor], Hierarchy);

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
    public void A_user_without_the_auditor_role_is_not_a_church_wide_reader()
    {
        var clerk = Assignment("data-entry-clerk", [RegistryPage], (Root, includeDescendants: true));

        var access = AccessEvaluator.Evaluate(ChurchId, [clerk], Hierarchy);

        Assert.False(access.IsChurchWideReader);
        Assert.False(access.Can(FinancePage, PermissionAction.View));
    }

    [Fact]
    public void An_assignment_without_scope_covers_nothing()
    {
        var assignment = new RoleAssignmentData(
            new RoleGrantData("finance-officer", [new PermissionKey(FinancePage, PermissionAction.View)]),
            []);

        var access = AccessEvaluator.Evaluate(ChurchId, [assignment], Hierarchy);

        Assert.True(access.Can(FinancePage, PermissionAction.View));
        Assert.False(access.CanOnRecord(FinancePage, PermissionAction.View, Root));
    }

    [Fact]
    public void A_scope_unit_absent_from_the_verified_hierarchy_is_ignored()
    {
        // The unit is not part of this church's hierarchy (for example it belongs to another church,
        // or is stale). Accepting it would silently widen the user's scope, so it is dropped.
        var assignment = Assignment("finance-officer", [FinancePage], (UnknownUnit, includeDescendants: true));

        var access = AccessEvaluator.Evaluate(ChurchId, [assignment], Hierarchy);

        Assert.False(access.CanOnRecord(FinancePage, PermissionAction.View, UnknownUnit));
        Assert.False(access.CanOnRecord(FinancePage, PermissionAction.View, Root));
    }

    [Fact]
    public void An_empty_scope_unit_is_ignored()
    {
        var assignment = Assignment("finance-officer", [FinancePage], (Guid.Empty, includeDescendants: true));

        var access = AccessEvaluator.Evaluate(ChurchId, [assignment], Hierarchy);

        Assert.False(access.CanOnRecord(FinancePage, PermissionAction.View, Guid.Empty));
        Assert.False(access.CanOnRecord(FinancePage, PermissionAction.View, Root));
    }

    [Fact]
    public void An_assignment_with_an_empty_role_code_is_ignored()
    {
        var assignment = Assignment(string.Empty, [FinancePage], (Root, includeDescendants: true));

        var access = AccessEvaluator.Evaluate(ChurchId, [assignment], Hierarchy);

        Assert.False(access.Can(FinancePage, PermissionAction.View));
        Assert.Empty(access.Permissions);
        Assert.Empty(access.Grants);
    }

    [Fact]
    public void Malformed_permission_keys_are_dropped()
    {
        var role = new RoleGrantData(
            "finance-officer",
            [
                new PermissionKey(FinancePage, PermissionAction.View),
                default, // no page code
                new PermissionKey(RegistryPage, (PermissionAction)999), // undefined action
                new PermissionKey("   ", PermissionAction.Edit), // blank page code
            ]);

        var access = AccessEvaluator.Evaluate(
            ChurchId,
            [new RoleAssignmentData(role, [new ScopeGrantData(Root, IncludeDescendants: true)])],
            Hierarchy);

        Assert.True(access.Can(FinancePage, PermissionAction.View));
        Assert.False(access.Can(RegistryPage, (PermissionAction)999));
        Assert.Single(access.Permissions);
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
