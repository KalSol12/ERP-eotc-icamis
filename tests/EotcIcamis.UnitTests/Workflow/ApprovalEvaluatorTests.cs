using EotcIcamis.Core.Workflow;

namespace EotcIcamis.UnitTests.Workflow;

/// <summary>
/// Tests for the approval gate of Blueprint sections 6.3 and 6.4: organization scope, stage
/// eligibility, the separation-of-duties rule, and acting approvers. The evaluator is pure, so
/// these tests exercise the rules directly with no database.
/// </summary>
public class ApprovalEvaluatorTests
{
    private static readonly Guid Church = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid Instance = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid Requester = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Approver = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid StandIn = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly StageEligibilityRule DepartmentHeadRule = new("department-head", null, null);

    [Fact]
    public void Self_approval_is_prohibited_by_default()
    {
        var context = Context(Requester, Requester, roleCode: "department-head");

        var eligibility = ApprovalEvaluator.Evaluate(DepartmentHeadRule, context);

        Assert.False(eligibility.IsEligible);
        Assert.Equal(ApprovalDenialReason.SelfApprovalProhibited, eligibility.Reason);
    }

    [Fact]
    public void Self_approval_is_allowed_when_the_stage_permits_it()
    {
        var context = Context(Requester, Requester, roleCode: "department-head", allowSelfApproval: true);

        var eligibility = ApprovalEvaluator.Evaluate(DepartmentHeadRule, context);

        Assert.True(eligibility.IsEligible);
        Assert.False(eligibility.IsDelegated);
        Assert.Null(eligibility.ActingForUserId);
    }

    [Fact]
    public void Approver_holding_the_required_role_is_eligible()
    {
        var context = Context(Approver, Approver, roleCode: "department-head");

        var eligibility = ApprovalEvaluator.Evaluate(DepartmentHeadRule, context);

        Assert.True(eligibility.IsEligible);
        Assert.Equal(ApprovalDenialReason.None, eligibility.Reason);
    }

    [Fact]
    public void Approver_without_the_required_role_is_not_eligible()
    {
        var context = Context(Approver, Approver, roleCode: "data-entry-clerk");

        var eligibility = ApprovalEvaluator.Evaluate(DepartmentHeadRule, context);

        Assert.False(eligibility.IsEligible);
        Assert.Equal(ApprovalDenialReason.NotEligibleForStage, eligibility.Reason);
    }

    [Fact]
    public void An_eligible_position_also_qualifies()
    {
        var rule = new StageEligibilityRule(null, "DEPUTY", null);
        var context = Context(Approver, Approver, positionCode: "DEPUTY");

        var eligibility = ApprovalEvaluator.Evaluate(rule, context);

        Assert.True(eligibility.IsEligible);
    }

    [Fact]
    public void An_eligible_permission_also_qualifies()
    {
        var rule = new StageEligibilityRule(null, null, "finance.vouchers:Approve");
        var context = Context(Approver, Approver, permissionCode: "finance.vouchers:Approve");

        var eligibility = ApprovalEvaluator.Evaluate(rule, context);

        Assert.True(eligibility.IsEligible);
    }

    [Fact]
    public void A_rule_naming_no_role_position_or_permission_qualifies_anyone_in_scope()
    {
        var rule = new StageEligibilityRule(null, null, null);
        var context = Context(Approver, Approver);

        var eligibility = ApprovalEvaluator.Evaluate(rule, context);

        Assert.True(eligibility.IsEligible);
    }

    [Fact]
    public void A_transaction_outside_the_approvers_scope_is_denied()
    {
        var context = Context(Approver, Approver, roleCode: "department-head", isWithinScope: false);

        var eligibility = ApprovalEvaluator.Evaluate(DepartmentHeadRule, context);

        Assert.False(eligibility.IsEligible);
        Assert.Equal(ApprovalDenialReason.OutsideScope, eligibility.Reason);
    }

    [Fact]
    public void A_delegate_acts_with_the_delegators_codes()
    {
        var context = Context(StandIn, Approver, roleCode: "department-head");

        var eligibility = ApprovalEvaluator.Evaluate(DepartmentHeadRule, context);

        Assert.True(eligibility.IsEligible);
        Assert.True(eligibility.IsDelegated);
        Assert.Equal(Approver, eligibility.ActingForUserId);
    }

    [Fact]
    public void Delegation_does_not_make_an_ineligible_delegate_eligible()
    {
        var context = Context(StandIn, Approver, roleCode: "data-entry-clerk");

        var eligibility = ApprovalEvaluator.Evaluate(DepartmentHeadRule, context);

        Assert.False(eligibility.IsEligible);
        Assert.Equal(ApprovalDenialReason.NotEligibleForStage, eligibility.Reason);
    }

    [Fact]
    public void Delegation_does_not_let_a_requester_approve_their_own_transaction()
    {
        // The stand-in works for the requester, so the separation-of-duties rule still applies.
        var context = Context(StandIn, Requester, roleCode: "department-head");

        var eligibility = ApprovalEvaluator.Evaluate(DepartmentHeadRule, context);

        Assert.False(eligibility.IsEligible);
        Assert.Equal(ApprovalDenialReason.SelfApprovalProhibited, eligibility.Reason);
    }

    [Fact]
    public void A_context_without_a_church_is_denied()
    {
        var context = Context(Approver, Approver, roleCode: "department-head", churchId: Guid.Empty);

        var eligibility = ApprovalEvaluator.Evaluate(DepartmentHeadRule, context);

        Assert.False(eligibility.IsEligible);
        Assert.Equal(ApprovalDenialReason.InvalidContext, eligibility.Reason);
    }

    [Fact]
    public void A_context_without_a_workflow_instance_is_denied()
    {
        var context = Context(Approver, Approver, roleCode: "department-head", workflowInstanceId: Guid.Empty);

        var eligibility = ApprovalEvaluator.Evaluate(DepartmentHeadRule, context);

        Assert.False(eligibility.IsEligible);
        Assert.Equal(ApprovalDenialReason.InvalidContext, eligibility.Reason);
    }

    [Fact]
    public void A_denial_must_name_a_reason()
    {
        Assert.Throws<ArgumentException>(() => ApprovalEligibility.Denied(ApprovalDenialReason.None));
    }

    [Fact]
    public void Delegation_and_the_acting_for_user_must_agree()
    {
        Assert.Throws<ArgumentException>(() => ApprovalEligibility.Eligible(isDelegated: true, actingForUserId: null));
        Assert.Throws<ArgumentException>(() => ApprovalEligibility.Eligible(isDelegated: false, actingForUserId: Approver));
    }

    [Fact]
    public void A_rule_naming_an_empty_code_is_rejected()
    {
        var unrestricted = new StageEligibilityRule(null, null, null);
        var empty = new StageEligibilityRule(string.Empty, null, null);

        unrestricted.Validate();
        Assert.Throws<ArgumentException>(empty.Validate);
    }

    private static ApprovalContext Context(
        Guid actingUserId,
        Guid effectivePrincipalUserId,
        string? roleCode = null,
        string? positionCode = null,
        string? permissionCode = null,
        bool allowSelfApproval = false,
        bool isWithinScope = true,
        Guid? churchId = null,
        Guid? workflowInstanceId = null,
        Guid? requesterUserId = null) =>
        new(
            churchId ?? Church,
            workflowInstanceId ?? Instance,
            requesterUserId ?? Requester,
            actingUserId,
            effectivePrincipalUserId,
            allowSelfApproval,
            isWithinScope,
            Set(roleCode),
            Set(positionCode),
            Set(permissionCode));

    private static IReadOnlySet<string> Set(string? value)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (value is not null)
        {
            set.Add(value);
        }

        return set;
    }
}
