using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Finance.Domain;

/// <summary>
/// The class of a general-ledger account, which determines how it behaves in the trial balance and
/// the income-and-expense statement (Blueprint section 8).
/// </summary>
public enum AccountType
{
    Asset = 1,
    Liability = 2,
    Equity = 3,
    Income = 4,
    Expense = 5,
}

/// <summary>
/// The kind of cash account: physical cash held in a till or a bank account (Blueprint section 8).
/// </summary>
public enum CashAccountKind
{
    Cash = 1,
    Bank = 2,
}

/// <summary>
/// The type of a voucher, which selects its numbering series (Blueprint section 8).
/// </summary>
public enum VoucherType
{
    Receipt = 1,
    Payment = 2,
    Journal = 3,
}

/// <summary>
/// The lifecycle of a voucher, from a draft entry to a posted, immovable ledger entry
/// (Blueprint section 8).
/// </summary>
public enum VoucherStatus
{
    Draft = 1,
    PendingApproval = 2,
    Approved = 3,
    Posted = 4,
    Rejected = 5,
    Cancelled = 6,
}

/// <summary>
/// The settlement state of a member due (Blueprint section 8).
/// </summary>
public enum MemberDueStatus
{
    Unpaid = 1,
    Partial = 2,
    Paid = 3,
}

/// <summary>
/// A general-ledger account in the chart of accounts (Blueprint section 8). Accounts form a tree
/// through <see cref="ParentId"/>; only leaf accounts are postable.
/// </summary>
public class Account : TenantEntity
{
    /// <summary>Account code, unique within the church.</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>Account name in Amharic.</summary>
    public string? NameAm { get; set; }

    public AccountType AccountType { get; set; }

    /// <summary>Parent account in the chart tree; null for a root account.</summary>
    public Guid? ParentId { get; set; }

    /// <summary>Whether transactions may be posted directly to this account (true for a leaf).</summary>
    public bool IsPostable { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }

    public string? Description { get; set; }
}

/// <summary>
/// A cash or bank account linked to the general-ledger account that represents it
/// (Blueprint section 8).
/// </summary>
public class CashAccount : TenantEntity
{
    public string Name { get; set; } = string.Empty;

    public CashAccountKind Kind { get; set; } = CashAccountKind.Cash;

    /// <summary>The general-ledger account this cash account posts to.</summary>
    public Guid GlAccountId { get; set; }

    public string? BankName { get; set; }

    public string? AccountNumber { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// A budget for an account within a fiscal period, optionally scoped to an organization unit
/// (Blueprint section 8).
/// </summary>
public class Budget : TenantEntity
{
    /// <summary>Fiscal period the budget applies to. Cross-module reference (Platform), no foreign key.</summary>
    public Guid FiscalPeriodId { get; set; }

    public Guid AccountId { get; set; }

    /// <summary>Organization unit the budget is scoped to. Cross-module reference, no foreign key.</summary>
    public Guid? OrganizationUnitId { get; set; }

    /// <summary>Budgeted amount.</summary>
    public decimal Amount { get; set; }

    public string? Notes { get; set; }
}

/// <summary>
/// A double-entry voucher: a balanced set of debits and credits that moves through an approval
/// workflow before it is posted to the ledger (Blueprint section 8).
/// </summary>
public class Voucher : TenantEntity
{
    public VoucherType VoucherType { get; set; } = VoucherType.Journal;

    /// <summary>Voucher number, gap-free within the fiscal period and voucher type.</summary>
    public string Number { get; set; } = string.Empty;

    /// <summary>Fiscal period the voucher belongs to. Cross-module reference (Platform), no foreign key.</summary>
    public Guid FiscalPeriodId { get; set; }

    public DateOnly VoucherDate { get; set; }

    public string? Reference { get; set; }

    public string? Description { get; set; }

    /// <summary>Organization unit the voucher is charged to. Cross-module reference, no foreign key.</summary>
    public Guid? OrganizationUnitId { get; set; }

    /// <summary>The party the voucher concerns, for example a member or a supplier.</summary>
    public string? PartyName { get; set; }

    public VoucherStatus Status { get; set; } = VoucherStatus.Draft;

    /// <summary>Total of the debit lines; always equal to <see cref="TotalCredit"/>.</summary>
    public decimal TotalDebit { get; set; }

    /// <summary>Total of the credit lines; always equal to <see cref="TotalDebit"/>.</summary>
    public decimal TotalCredit { get; set; }

    /// <summary>Workflow instance raised for approval. Cross-module reference, no foreign key.</summary>
    public Guid? WorkflowInstanceId { get; set; }

    public DateTimeOffset? PostedAtUtc { get; set; }

    /// <summary>Reason recorded when an approver rejects the voucher.</summary>
    public string? RejectionReason { get; set; }
}

/// <summary>
/// A single debit or credit line of a voucher (Blueprint section 8).
/// </summary>
public class VoucherLine : TenantEntity
{
    public Guid VoucherId { get; set; }

    /// <summary>Line order within the voucher.</summary>
    public int LineNumber { get; set; }

    public Guid AccountId { get; set; }

    /// <summary>Debit amount; a line carries either a debit or a credit, never both.</summary>
    public decimal Debit { get; set; }

    /// <summary>Credit amount; a line carries either a debit or a credit, never both.</summary>
    public decimal Credit { get; set; }

    public string? Description { get; set; }
}

/// <summary>
/// A due owed by a member for a fiscal period, with the amount paid tracked as payments are
/// recorded (Blueprint section 8).
/// </summary>
public class MemberDue : TenantEntity
{
    /// <summary>Fiscal period the due relates to. Cross-module reference (Platform), no foreign key.</summary>
    public Guid FiscalPeriodId { get; set; }

    /// <summary>Member/person code from the registry. Cross-module reference, no foreign key.</summary>
    public string MemberReference { get; set; } = string.Empty;

    /// <summary>Name snapshot taken when the due was raised.</summary>
    public string MemberName { get; set; } = string.Empty;

    /// <summary>Amount owed.</summary>
    public decimal Amount { get; set; }

    /// <summary>Amount settled so far.</summary>
    public decimal AmountPaid { get; set; }

    public MemberDueStatus Status { get; set; } = MemberDueStatus.Unpaid;

    public string? Notes { get; set; }
}
