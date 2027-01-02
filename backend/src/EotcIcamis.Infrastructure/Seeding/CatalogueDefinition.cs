using EotcIcamis.Core.Access;

namespace EotcIcamis.Infrastructure.Seeding;

/// <summary>
/// The page and action catalogue of Phase 1 (Blueprint sections 5.2 and 5.5). Pages are seeded as
/// rows so that the codes an authorization attribute uses and the codes in the database can never
/// drift apart.
/// </summary>
public static class CatalogueDefinition
{
    /// <summary>
    /// The module catalogue (Blueprint section 9.2). A page belongs to exactly one module, and a page
    /// is reachable only when its module is enabled for the church. The order here is the display
    /// order. <c>IsEnabledByDefault</c> is what a newly created church starts with.
    /// </summary>
    public static readonly IReadOnlyList<(string Code, string Name, bool IsEnabledByDefault)> Modules =
    [
        (ModuleCodes.Platform, "Platform", true),
        (ModuleCodes.Organization, "Organization", true),
        (ModuleCodes.Identity, "Identity & Access", true),
        (ModuleCodes.Audit, "Audit", true),
        (ModuleCodes.Governance, "Governance", true),
        (ModuleCodes.Workforce, "Workforce", true),
        (ModuleCodes.Workflow, "Workflow", true),
        (ModuleCodes.Finance, "Finance", true),
        (ModuleCodes.Procurement, "Procurement", false),
        (ModuleCodes.Inventory, "Inventory", false),
        (ModuleCodes.Assets, "Assets", false),
        (ModuleCodes.ParishRegistry, "Parish Registry", true),
        (ModuleCodes.Education, "Education", false),
        (ModuleCodes.Operations, "Operations", false),
    ];

    /// <summary>The module codes in the catalogue, used to validate that a page names a real module.</summary>
    public static IReadOnlySet<string> KnownModuleCodes { get; } =
        Modules.Select(module => module.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>The actions offered by each page. A page/action pair becomes a <c>Permission</c> row.</summary>
    public static readonly IReadOnlyDictionary<string, PermissionAction[]> PageActions =
        new Dictionary<string, PermissionAction[]>
        {
            [WellKnownPages.OrganizationUnits] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.OrganizationTypes] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.Positions] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.Committees] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.PositionAssignments] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.ChurchModules] =
                [PermissionAction.View, PermissionAction.Edit],
            [WellKnownPages.Users] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete, PermissionAction.Print, PermissionAction.Export],
            [WellKnownPages.People] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete, PermissionAction.Print, PermissionAction.Export],
            [WellKnownPages.Roles] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete, PermissionAction.Export],
            [WellKnownPages.Permissions] =
                [PermissionAction.View],
            [WellKnownPages.RoleAssignments] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.AuditLog] =
                [PermissionAction.View, PermissionAction.Print, PermissionAction.Export],
            [WellKnownPages.NumberSequences] =
                [PermissionAction.View, PermissionAction.Edit],
            [WellKnownPages.FiscalPeriods] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Approve],
            [WellKnownPages.GovernancePolicies] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete, PermissionAction.Approve],
            [WellKnownPages.GovernanceMeetings] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.GovernanceDecisions] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.GovernanceCompliance] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.GovernanceCorrespondence] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete, PermissionAction.Export],
            [WellKnownPages.GovernanceRecords] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete, PermissionAction.Print, PermissionAction.Export],
            [WellKnownPages.ParishHouseholds] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.ParishMemberships] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete, PermissionAction.Export, PermissionAction.Import],
            [WellKnownPages.ParishSacramentRegisters] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete, PermissionAction.Export, PermissionAction.Import],
            [WellKnownPages.ParishDashboard] =
                [PermissionAction.View],
            [WellKnownPages.WorkforceEmployees] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete, PermissionAction.Print, PermissionAction.Export],
            [WellKnownPages.WorkforceContracts] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.WorkforceLeave] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete, PermissionAction.Approve, PermissionAction.Reject],
            [WellKnownPages.WorkforceAttendance] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.WorkforcePerformance] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.WorkforceRecruitment] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.WorkforceTraining] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.WorkforceBenefits] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.WorkforceDisciplinary] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.WorkforceSalary] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.FinanceAccounts] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.FinanceCashAccounts] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.FinanceBudgets] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.FinanceVouchers] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete, PermissionAction.Approve, PermissionAction.Reject],
            [WellKnownPages.FinanceMemberDues] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.FinanceReports] =
                [PermissionAction.View, PermissionAction.Print, PermissionAction.Export],
            [WellKnownPages.WorkflowDefinitions] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.WorkflowStages] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.ApprovalMatrix] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete],
            [WellKnownPages.WorkflowInstances] =
                [PermissionAction.View, PermissionAction.Create, PermissionAction.Approve, PermissionAction.Reject],
            [WellKnownPages.SystemMigration] =
                [PermissionAction.View, PermissionAction.Create],
        };

    /// <summary>Page display names and the module each page belongs to.</summary>
    public static readonly IReadOnlyDictionary<string, (string Name, string ModuleCode)> Pages =
        new Dictionary<string, (string, string)>
        {
            [WellKnownPages.OrganizationUnits] = ("Organization Units", ModuleCodes.Organization),
            [WellKnownPages.OrganizationTypes] = ("Organization Types", ModuleCodes.Organization),
            [WellKnownPages.Positions] = ("Positions", ModuleCodes.Organization),
            [WellKnownPages.Committees] = ("Committees", ModuleCodes.Organization),
            [WellKnownPages.PositionAssignments] = ("Position Assignments", ModuleCodes.Organization),
            [WellKnownPages.ChurchModules] = ("Church Modules", ModuleCodes.Organization),
            [WellKnownPages.Users] = ("Users", ModuleCodes.Identity),
            [WellKnownPages.People] = ("People", ModuleCodes.Identity),
            [WellKnownPages.Roles] = ("Roles", ModuleCodes.Identity),
            [WellKnownPages.Permissions] = ("Permissions", ModuleCodes.Identity),
            [WellKnownPages.RoleAssignments] = ("Role Assignments", ModuleCodes.Identity),
            [WellKnownPages.AuditLog] = ("Audit Log", ModuleCodes.Audit),
            [WellKnownPages.NumberSequences] = ("Number Sequences", ModuleCodes.Platform),
            [WellKnownPages.FiscalPeriods] = ("Fiscal Periods", ModuleCodes.Platform),
            [WellKnownPages.GovernancePolicies] = ("Policies", ModuleCodes.Governance),
            [WellKnownPages.GovernanceMeetings] = ("Board Meetings", ModuleCodes.Governance),
            [WellKnownPages.GovernanceDecisions] = ("Meeting Decisions", ModuleCodes.Governance),
            [WellKnownPages.GovernanceCompliance] = ("Compliance", ModuleCodes.Governance),
            [WellKnownPages.GovernanceCorrespondence] = ("Correspondence", ModuleCodes.Governance),
            [WellKnownPages.GovernanceRecords] = ("Governance Records", ModuleCodes.Governance),
            [WellKnownPages.ParishHouseholds] = ("Households", ModuleCodes.ParishRegistry),
            [WellKnownPages.ParishMemberships] = ("Parish Memberships", ModuleCodes.ParishRegistry),
            [WellKnownPages.ParishSacramentRegisters] = ("Sacrament Registers", ModuleCodes.ParishRegistry),
            [WellKnownPages.ParishDashboard] = ("Parish Dashboard", ModuleCodes.ParishRegistry),
            [WellKnownPages.WorkforceEmployees] = ("Employees", ModuleCodes.Workforce),
            [WellKnownPages.WorkforceContracts] = ("Employment Contracts", ModuleCodes.Workforce),
            [WellKnownPages.WorkforceLeave] = ("Leave Management", ModuleCodes.Workforce),
            [WellKnownPages.WorkforceAttendance] = ("Attendance", ModuleCodes.Workforce),
            [WellKnownPages.WorkforcePerformance] = ("Performance Reviews", ModuleCodes.Workforce),
            [WellKnownPages.WorkforceRecruitment] = ("Recruitment", ModuleCodes.Workforce),
            [WellKnownPages.WorkforceTraining] = ("Training", ModuleCodes.Workforce),
            [WellKnownPages.WorkforceBenefits] = ("Benefits", ModuleCodes.Workforce),
            [WellKnownPages.WorkforceDisciplinary] = ("Disciplinary Records", ModuleCodes.Workforce),
            [WellKnownPages.WorkforceSalary] = ("Salary History", ModuleCodes.Workforce),
            [WellKnownPages.FinanceAccounts] = ("Chart of Accounts", ModuleCodes.Finance),
            [WellKnownPages.FinanceCashAccounts] = ("Cash & Bank Accounts", ModuleCodes.Finance),
            [WellKnownPages.FinanceBudgets] = ("Budgets", ModuleCodes.Finance),
            [WellKnownPages.FinanceVouchers] = ("Vouchers", ModuleCodes.Finance),
            [WellKnownPages.FinanceMemberDues] = ("Member Dues", ModuleCodes.Finance),
            [WellKnownPages.FinanceReports] = ("Financial Reports", ModuleCodes.Finance),
            [WellKnownPages.WorkflowDefinitions] = ("Workflow Definitions", ModuleCodes.Workflow),
            [WellKnownPages.WorkflowStages] = ("Workflow Stages", ModuleCodes.Workflow),
            [WellKnownPages.ApprovalMatrix] = ("Approval Matrix", ModuleCodes.Workflow),
            [WellKnownPages.WorkflowInstances] = ("Workflow Instances", ModuleCodes.Workflow),
            [WellKnownPages.SystemMigration] = ("Data Migration", ModuleCodes.Platform),
        };

    /// <summary>The action catalogue with display names, in the order they appear in the enum.</summary>
    public static readonly IReadOnlyList<(PermissionAction Action, string Name)> Actions =
    [
        (PermissionAction.View, "View"),
        (PermissionAction.Create, "Create"),
        (PermissionAction.Edit, "Edit"),
        (PermissionAction.Delete, "Delete"),
        (PermissionAction.Approve, "Approve"),
        (PermissionAction.Reject, "Reject"),
        (PermissionAction.Print, "Print"),
        (PermissionAction.Export, "Export"),
        (PermissionAction.Import, "Import"),
    ];

    /// <summary>Formats a page/action pair the way <see cref="PermissionKey"/> does.</summary>
    public static string Key(string pageCode, PermissionAction action) => $"{pageCode}:{action}";

    private static string[] Keys(string pageCode, params PermissionAction[] actions) =>
        actions.Select(action => Key(pageCode, action)).ToArray();

    /// <summary>Every permission in the catalogue, used for the all-permissions roles.</summary>
    public static string[] Everything() =>
        PageActions.SelectMany(entry => Keys(entry.Key, entry.Value)).ToArray();

    /// <summary>Read-only permissions for a page (View and Print only, never Export).</summary>
    private static string[] Reads(string pageCode) =>
        Keys(pageCode, PermissionAction.View, PermissionAction.Print);

    /// <summary>
    /// The initial role catalogue of Blueprint section 5.5. Seeded per church so that role names do
    /// not by themselves grant access; only these bindings do.
    /// </summary>
    public static IReadOnlyList<RoleDefinition> Roles() =>
    [
        new(WellKnownRoles.ParishAdministrator, "Parish Administrator",
            "Full administrative access to the parish.", Everything()),

        new(WellKnownRoles.CouncilOfficeAdministrator, "Council Office Administrator",
            "Runs the parish office: registry, users and organization.", Everything()),

        new(WellKnownRoles.DepartmentHead, "Department Head",
            "Views and maintains the records of a single department.",
            [
                .. Keys(WellKnownPages.OrganizationUnits, PermissionAction.View),
                .. Keys(WellKnownPages.PositionAssignments, PermissionAction.View),
                .. Keys(WellKnownPages.People, PermissionAction.View, PermissionAction.Edit),
                .. Keys(WellKnownPages.Users, PermissionAction.View),
                .. Keys(WellKnownPages.AuditLog, PermissionAction.View),
            ]),

        new(WellKnownRoles.FinanceOfficer, "Finance Officer",
            "Maintains the financial module once it is enabled.",
            [
                .. Keys(WellKnownPages.NumberSequences, PermissionAction.View, PermissionAction.Edit),
                .. Keys(WellKnownPages.FiscalPeriods, PermissionAction.View, PermissionAction.Edit),
                .. Keys(WellKnownPages.AuditLog, PermissionAction.View, PermissionAction.Print),
            ]),

        new(WellKnownRoles.Treasurer, "Treasurer",
            "Reviews financial numbering and the audit trail.",
            [
                .. Keys(WellKnownPages.NumberSequences, PermissionAction.View),
                .. Keys(WellKnownPages.FiscalPeriods, PermissionAction.View),
                .. Keys(WellKnownPages.AuditLog, PermissionAction.View, PermissionAction.Print),
            ]),

        // The Auditor carve-out also gives church-wide read access; these grants make the intent
        // explicit and predictable. Export is deliberately withheld (Blueprint section 12.3).
        new(WellKnownRoles.Auditor, "Auditor",
            "Read-only access across the whole church. Export is never granted.",
            [
                .. Reads(WellKnownPages.OrganizationUnits),
                .. Reads(WellKnownPages.OrganizationTypes),
                .. Reads(WellKnownPages.Positions),
                .. Reads(WellKnownPages.Committees),
                .. Reads(WellKnownPages.PositionAssignments),
                .. Reads(WellKnownPages.ChurchModules),
                .. Reads(WellKnownPages.Users),
                .. Reads(WellKnownPages.People),
                .. Reads(WellKnownPages.Roles),
                .. Reads(WellKnownPages.Permissions),
                .. Reads(WellKnownPages.RoleAssignments),
                .. Reads(WellKnownPages.AuditLog),
                .. Reads(WellKnownPages.NumberSequences),
                .. Keys(WellKnownPages.FiscalPeriods, PermissionAction.View),
                .. Reads(WellKnownPages.ParishHouseholds),
                .. Reads(WellKnownPages.ParishMemberships),
                .. Reads(WellKnownPages.ParishSacramentRegisters),
            ]),

        new(WellKnownRoles.DataEntryClerk, "Data Entry Clerk",
            "Enters organization and people records.",
            [
                .. Keys(WellKnownPages.OrganizationUnits, PermissionAction.View, PermissionAction.Create),
                .. Keys(WellKnownPages.Positions, PermissionAction.View, PermissionAction.Create),
                .. Keys(WellKnownPages.Committees, PermissionAction.View, PermissionAction.Create),
                .. Keys(WellKnownPages.PositionAssignments, PermissionAction.View, PermissionAction.Create),
                .. Keys(WellKnownPages.People, PermissionAction.View, PermissionAction.Create, PermissionAction.Edit),
            ]),

        new(WellKnownRoles.Clergy, "Clergy",
            "Views parish records relevant to ministry.",
            [
                .. Keys(WellKnownPages.OrganizationUnits, PermissionAction.View),
                .. Keys(WellKnownPages.People, PermissionAction.View),
                .. Keys(WellKnownPages.Committees, PermissionAction.View),
                .. Keys(WellKnownPages.ParishHouseholds, PermissionAction.View),
                .. Keys(WellKnownPages.ParishMemberships, PermissionAction.View),
                .. Keys(WellKnownPages.ParishSacramentRegisters, PermissionAction.View),
            ]),

        new(WellKnownRoles.SundaySchoolCoordinator, "Sunday School Coordinator",
            "Coordinates the Sunday school department.",
            [
                .. Keys(WellKnownPages.OrganizationUnits, PermissionAction.View),
                .. Keys(WellKnownPages.People, PermissionAction.View, PermissionAction.Create),
                .. Keys(WellKnownPages.PositionAssignments, PermissionAction.View),
            ]),

        new(WellKnownRoles.ParishRegistrar, "Parish Registrar",
            "Manages parish registrations, households, and sacrament records.",
            [
                .. Keys(WellKnownPages.ParishDashboard, PermissionAction.View),
                .. Keys(WellKnownPages.ParishHouseholds, PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete),
                .. Keys(WellKnownPages.ParishMemberships, PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete, PermissionAction.Export),
                .. Keys(WellKnownPages.ParishSacramentRegisters, PermissionAction.View, PermissionAction.Create, PermissionAction.Edit, PermissionAction.Delete, PermissionAction.Export),
                .. Keys(WellKnownPages.People, PermissionAction.View, PermissionAction.Create, PermissionAction.Edit),
                .. Keys(WellKnownPages.OrganizationUnits, PermissionAction.View),
                .. Keys(WellKnownPages.AuditLog, PermissionAction.View, PermissionAction.Print),
            ]),
    ];
}

/// <summary>Definition of one seeded role and the permissions bound to it.</summary>
public sealed record RoleDefinition(
    string Code,
    string Name,
    string Description,
    IReadOnlyList<string> Permissions);
