namespace EotcIcamis.Core.Access;

/// <summary>
/// The action half of a permission. Pages and actions are rows in the database
/// (Blueprint section 5.2); this enum is the code-level mirror of the action table and must keep
/// the same codes.
/// </summary>
public enum PermissionAction
{
    View = 0,
    Create = 1,
    Edit = 2,
    Delete = 3,
    Approve = 4,
    Reject = 5,
    Print = 6,
    Export = 7,
    Import = 8,
}

/// <summary>
/// A page/action pair. This is the unit in which permissions are granted and checked.
/// </summary>
public readonly record struct PermissionKey(string PageCode, PermissionAction Action)
{
    public override string ToString() => $"{PageCode}:{Action}";
}

/// <summary>
/// Canonical page codes for Phase 1. Pages are seeded as rows and can be extended without a
/// deployment, but the codes used by the platform itself are fixed here so that they cannot
/// drift between the seed data and the authorization attributes.
/// </summary>
public static class WellKnownPages
{
    public const string OrganizationUnits = "org.units";
    public const string OrganizationTypes = "org.types";
    public const string Positions = "org.positions";
    public const string Committees = "org.committees";
    public const string PositionAssignments = "org.assignments";
    public const string ChurchModules = "org.modules";
    public const string Users = "identity.users";
    public const string People = "identity.people";
    public const string Roles = "identity.roles";
    public const string Permissions = "identity.permissions";
    public const string RoleAssignments = "identity.roleassignments";
    public const string AuditLog = "audit.entries";
    public const string NumberSequences = "platform.numbersequences";
    public const string FiscalPeriods = "platform.fiscalperiods";
    public const string GovernancePolicies = "governance.policies";
    public const string GovernanceMeetings = "governance.meetings";
    public const string GovernanceDecisions = "governance.decisions";
    public const string GovernanceCompliance = "governance.compliance";
    public const string GovernanceCorrespondence = "governance.correspondence";
    public const string GovernanceRecords = "governance.records";
    public const string ParishHouseholds = "registry.households";
    public const string ParishMemberships = "registry.memberships";
    public const string ParishSacramentRegisters = "registry.sacraments";
    public const string ParishDashboard = "registry.dashboard";
    public const string WorkforceEmployees = "workforce.employees";
    public const string WorkforceContracts = "workforce.contracts";
    public const string WorkforceLeave = "workforce.leave";
    public const string WorkforceAttendance = "workforce.attendance";
    public const string WorkforcePerformance = "workforce.performance";
    public const string WorkforceRecruitment = "workforce.recruitment";
    public const string WorkforceTraining = "workforce.training";
    public const string WorkforceBenefits = "workforce.benefits";
    public const string WorkforceDisciplinary = "workforce.disciplinary";
    public const string WorkforceSalary = "workforce.salary";
    public const string FinanceAccounts = "finance.accounts";
    public const string FinanceCashAccounts = "finance.cashaccounts";
    public const string FinanceBudgets = "finance.budgets";
    public const string FinanceVouchers = "finance.vouchers";
    public const string FinanceMemberDues = "finance.memberdues";
    public const string FinanceReports = "finance.reports";
    public const string WorkflowDefinitions = "workflow.definitions";
    public const string WorkflowStages = "workflow.stages";
    public const string ApprovalMatrix = "workflow.approvalmatrix";
    public const string WorkflowInstances = "workflow.instances";
    public const string SystemMigration = "system.migration";
}

/// <summary>
/// Canonical action codes. Kept identical to <see cref="PermissionAction"/> names.
/// </summary>
public static class WellKnownActions
{
    public const string View = nameof(PermissionAction.View);
    public const string Create = nameof(PermissionAction.Create);
    public const string Edit = nameof(PermissionAction.Edit);
    public const string Delete = nameof(PermissionAction.Delete);
    public const string Approve = nameof(PermissionAction.Approve);
    public const string Reject = nameof(PermissionAction.Reject);
    public const string Print = nameof(PermissionAction.Print);
    public const string Export = nameof(PermissionAction.Export);
    public const string Import = nameof(PermissionAction.Import);
}

/// <summary>
/// Module codes. Enabling a module for a church is separate from granting a user access to it
/// (Blueprint sections 5.2 and 11).
/// </summary>
public static class ModuleCodes
{
    public const string Platform = "platform";
    public const string Organization = "organization";
    public const string Identity = "identity";
    public const string Audit = "audit";
    public const string Governance = "governance";
    public const string Workforce = "workforce";
    public const string Workflow = "workflow";
    public const string Finance = "finance";
    public const string Procurement = "procurement";
    public const string Inventory = "inventory";
    public const string Assets = "assets";
    public const string ParishRegistry = "parishregistry";
    public const string Education = "education";
    public const string Operations = "operations";
}

/// <summary>
/// The initial role catalogue (Blueprint section 5.5). Seeded per church.
/// </summary>
public static class WellKnownRoles
{
    public const string ParishAdministrator = "parish-administrator";
    public const string CouncilOfficeAdministrator = "council-office-administrator";
    public const string DepartmentHead = "department-head";
    public const string FinanceOfficer = "finance-officer";
    public const string Treasurer = "treasurer";
    public const string Auditor = "auditor";
    public const string DataEntryClerk = "data-entry-clerk";
    public const string Clergy = "clergy";
    public const string SundaySchoolCoordinator = "sunday-school-coordinator";
    public const string ParishRegistrar = "parish-registrar";
}
