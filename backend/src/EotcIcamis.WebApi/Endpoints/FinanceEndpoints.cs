using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Finance.Domain;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Platform.Domain;
using EotcIcamis.WebApi.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.WebApi.Endpoints;

public static class FinanceEndpoints
{
    public sealed record SaveAccountRequest(
        string? Code,
        string Name,
        string? NameAm,
        AccountType AccountType,
        Guid? ParentId = null,
        bool IsPostable = false,
        int SortOrder = 0,
        string? Description = null);

    public sealed record SaveCashAccountRequest(
        string Name,
        CashAccountKind Kind,
        Guid GlAccountId,
        string? BankName = null,
        string? AccountNumber = null);

    public sealed record SaveBudgetRequest(
        Guid FiscalPeriodId,
        Guid AccountId,
        decimal Amount,
        Guid? OrganizationUnitId = null,
        string? Notes = null);

    public sealed record VoucherLineRequest(
        Guid AccountId,
        decimal Debit,
        decimal Credit,
        string? Description = null);

    public sealed record CreateVoucherRequest(
        string? Number,
        VoucherType VoucherType,
        DateOnly VoucherDate,
        string? Reference,
        string? Description,
        Guid? OrganizationUnitId,
        string? PartyName,
        IReadOnlyList<VoucherLineRequest> Lines);

    public sealed record UpdateVoucherRequest(
        string? Reference,
        string? Description,
        Guid? OrganizationUnitId,
        string? PartyName,
        IReadOnlyList<VoucherLineRequest> Lines);

    public sealed record VoucherDecisionRequest(string? Reason = null);

    public sealed record SaveMemberDueRequest(
        Guid FiscalPeriodId,
        string MemberReference,
        string MemberName,
        decimal Amount,
        string? Notes = null);

    public sealed record RecordPaymentRequest(decimal Amount);

    public sealed record SaveStatusRequest(bool IsActive);

    public sealed record TrialBalanceRow(
        Guid AccountId, string Code, string Name, AccountType AccountType, decimal Debit, decimal Credit, decimal Balance);

    public sealed record TrialBalanceReport(
        IReadOnlyList<TrialBalanceRow> Rows, decimal TotalDebit, decimal TotalCredit, bool IsBalanced);

    public sealed record IncomeExpenseRow(
        Guid AccountId, string Code, string Name, AccountType AccountType, decimal Amount);

    public sealed record IncomeExpenseReport(
        IReadOnlyList<IncomeExpenseRow> Income,
        IReadOnlyList<IncomeExpenseRow> Expenses,
        decimal TotalIncome,
        decimal TotalExpense,
        decimal Net);

    public sealed record BudgetVarianceRow(
        Guid BudgetId,
        Guid AccountId,
        string AccountCode,
        string AccountName,
        Guid FiscalPeriodId,
        Guid? OrganizationUnitId,
        decimal Budget,
        decimal Actual,
        decimal Variance);

    private static IResult Invalid(string message) => Results.Problem(detail: message, statusCode: 400);
    private static bool ValidText(string? value, int max) => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max;
    private static bool OptionalText(string? value, int max) => value is null || value.Length <= max;
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>
    /// Evaluates the invariant that a voucher is a balanced, at-least-two-line journal entry whose
    /// lines each carry a debit or a credit but never both.
    /// </summary>
    private static (string? Error, decimal TotalDebit, decimal TotalCredit) EvaluateLines(IReadOnlyList<VoucherLineRequest>? lines)
    {
        if (lines is null || lines.Count < 2)
        {
            return ("A voucher must have at least two lines.", 0m, 0m);
        }

        decimal totalDebit = 0m, totalCredit = 0m;
        foreach (var line in lines)
        {
            if (line.Debit < 0 || line.Credit < 0)
            {
                return ("Line amounts cannot be negative.", 0m, 0m);
            }

            if (line.Debit > 0 && line.Credit > 0)
            {
                return ("A line cannot carry both a debit and a credit.", 0m, 0m);
            }

            if (line.Debit == 0 && line.Credit == 0)
            {
                return ("Each line must carry a debit or a credit.", 0m, 0m);
            }

            totalDebit += line.Debit;
            totalCredit += line.Credit;
        }

        if (totalDebit != totalCredit)
        {
            return ("Total debits must equal total credits.", 0m, 0m);
        }

        if (totalDebit == 0m)
        {
            return ("A voucher must have a non-zero total.", 0m, 0m);
        }

        return (null, totalDebit, totalCredit);
    }

    private static async Task<string?> ValidatePostableAccountsAsync(
        FinanceDbContext db,
        IReadOnlyList<VoucherLineRequest> lines,
        CancellationToken ct)
    {
        var accountIds = lines.Select(line => line.AccountId).Distinct().ToList();
        var found = await db.Accounts.Where(a => accountIds.Contains(a.Id)).Select(a => a.Id).ToListAsync(ct);
        if (found.Count != accountIds.Count)
        {
            return "One or more accounts do not exist in this church.";
        }

        if (await db.Accounts.AnyAsync(a => accountIds.Contains(a.Id) && !a.IsPostable, ct))
        {
            return "Vouchers may only post to postable (leaf) accounts.";
        }

        return null;
    }

    private static async Task<(string? Error, int StatusCode, FiscalPeriod? Period, string? Number)> ResolveVoucherPeriodAndNumberAsync(
        string? suppliedNumber,
        VoucherType voucherType,
        DateOnly voucherDate,
        Guid churchId,
        PlatformDbContext platformDb,
        INumberSequenceService sequences,
        CancellationToken ct)
    {
        var (documentType, prefix) = voucherType switch
        {
            VoucherType.Receipt => ("FINANCE_RECEIPT", "RV-"),
            VoucherType.Payment => ("FINANCE_PAYMENT", "PV-"),
            _ => ("FINANCE_JOURNAL", "JV-"),
        };

        var period = await platformDb.FiscalPeriods
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.ChurchId == churchId && p.StartDate <= voucherDate && p.EndDate >= voucherDate, ct);

        if (period is null)
        {
            return ($"No fiscal period covers {voucherDate:yyyy-MM-dd}. Create an open fiscal period or supply a number explicitly.", 409, null, null);
        }

        if (!period.IsOpenForPosting)
        {
            return ($"Fiscal period '{period.Name}' is {period.State} and is not open for numbering.", 409, null, null);
        }

        var trimmed = Clean(suppliedNumber);
        if (trimmed is not null)
        {
            return trimmed.Length <= 30
                ? (null, 200, period, trimmed)
                : ("Voucher number must be at most 30 characters.", 400, null, null);
        }

        if (await sequences.PeekAsync(churchId, documentType, period.Id, ct) is null)
        {
            await sequences.ConfigureAsync(churchId, documentType, period.Id, prefix, 4, 1, ct);
        }

        var next = await sequences.NextAsync(churchId, documentType, period.Id, ct);
        return (null, 200, period, next);
    }

    public static IEndpointRouteBuilder MapFinanceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance").WithTags("Finance").RequireAuthorization();

        MapAccounts(group);
        MapCashAccounts(group);
        MapBudgets(group);
        MapVouchers(group);
        MapMemberDues(group);
        MapReports(group);

        return app;
    }

    private static void MapAccounts(RouteGroupBuilder group)
    {
        group.MapGet("/accounts", async (FinanceDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Accounts.OrderBy(a => a.Code).ToListAsync(ct)))
            .RequirePermission(WellKnownPages.FinanceAccounts, PermissionAction.View);

        group.MapPost("/accounts", async (
            SaveAccountRequest r,
            FinanceDbContext db,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (!ValidText(r.Code, 30) || !ValidText(r.Name, 200) || !OptionalText(r.NameAm, 200) || !OptionalText(r.Description, 1000))
                return Invalid("Check the account code, name, and field lengths.");
            if (!Enum.IsDefined(r.AccountType)) return Invalid("Invalid account type.");
            if (r.ParentId is { } parentId && !await db.Accounts.AnyAsync(a => a.Id == parentId, ct))
                return Invalid("The parent account does not exist in this church.");
            if (await db.Accounts.AnyAsync(a => a.Code == r.Code!.Trim(), ct))
                return Results.Conflict("Account code already exists.");

            var item = new Account
            {
                Code = r.Code!.Trim(),
                Name = r.Name.Trim(),
                NameAm = Clean(r.NameAm),
                AccountType = r.AccountType,
                ParentId = r.ParentId,
                IsPostable = r.IsPostable,
                SortOrder = r.SortOrder,
                Description = Clean(r.Description),
            };
            db.Accounts.Add(item);
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord("Created", nameof(Account), item.Id.ToString(), churchId, null, null, null,
                $"{{\"code\":\"{item.Code}\"}}"), ct);
            return Results.Created($"/api/finance/accounts/{item.Id}", item);
        }).RequirePermission(WellKnownPages.FinanceAccounts, PermissionAction.Create);

        group.MapPut("/accounts/{id:guid}", async (
            Guid id,
            SaveAccountRequest r,
            FinanceDbContext db,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (!ValidText(r.Code, 30) || !ValidText(r.Name, 200) || !OptionalText(r.NameAm, 200) || !OptionalText(r.Description, 1000))
                return Invalid("Check the account code, name, and field lengths.");
            if (!Enum.IsDefined(r.AccountType)) return Invalid("Invalid account type.");
            if (r.ParentId == id) return Invalid("An account cannot be its own parent.");
            if (r.ParentId is { } parentId && !await db.Accounts.AnyAsync(a => a.Id == parentId, ct))
                return Invalid("The parent account does not exist in this church.");
            if (await db.Accounts.AnyAsync(a => a.Id != id && a.Code == r.Code!.Trim(), ct))
                return Results.Conflict("Account code already exists.");

            item.Code = r.Code!.Trim();
            item.Name = r.Name.Trim();
            item.NameAm = Clean(r.NameAm);
            item.AccountType = r.AccountType;
            item.ParentId = r.ParentId;
            item.IsPostable = r.IsPostable;
            item.SortOrder = r.SortOrder;
            item.Description = Clean(r.Description);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.FinanceAccounts, PermissionAction.Edit);

        group.MapPut("/accounts/{id:guid}/status", async (
            Guid id,
            SaveStatusRequest r,
            FinanceDbContext db,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct);
            if (item is null) return Results.NotFound();
            item.IsActive = r.IsActive;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.FinanceAccounts, PermissionAction.Edit);
    }

    private static void MapCashAccounts(RouteGroupBuilder group)
    {
        group.MapGet("/cash-accounts", async (FinanceDbContext db, CancellationToken ct) =>
            Results.Ok(await db.CashAccounts.OrderBy(a => a.Name).ToListAsync(ct)))
            .RequirePermission(WellKnownPages.FinanceCashAccounts, PermissionAction.View);

        group.MapPost("/cash-accounts", async (
            SaveCashAccountRequest r,
            FinanceDbContext db,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (!ValidText(r.Name, 200) || !OptionalText(r.BankName, 200) || !OptionalText(r.AccountNumber, 50))
                return Invalid("Check the cash account name and field lengths.");
            if (!Enum.IsDefined(r.Kind)) return Invalid("Invalid cash account kind.");
            if (!await db.Accounts.AnyAsync(a => a.Id == r.GlAccountId, ct))
                return Invalid("The linked general-ledger account does not exist in this church.");

            var item = new CashAccount
            {
                Name = r.Name.Trim(),
                Kind = r.Kind,
                GlAccountId = r.GlAccountId,
                BankName = Clean(r.BankName),
                AccountNumber = Clean(r.AccountNumber),
            };
            db.CashAccounts.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/finance/cash-accounts/{item.Id}", item);
        }).RequirePermission(WellKnownPages.FinanceCashAccounts, PermissionAction.Create);

        group.MapPut("/cash-accounts/{id:guid}", async (
            Guid id,
            SaveCashAccountRequest r,
            FinanceDbContext db,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.CashAccounts.FirstOrDefaultAsync(a => a.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (!ValidText(r.Name, 200) || !OptionalText(r.BankName, 200) || !OptionalText(r.AccountNumber, 50))
                return Invalid("Check the cash account name and field lengths.");
            if (!Enum.IsDefined(r.Kind)) return Invalid("Invalid cash account kind.");
            if (!await db.Accounts.AnyAsync(a => a.Id == r.GlAccountId, ct))
                return Invalid("The linked general-ledger account does not exist in this church.");

            item.Name = r.Name.Trim();
            item.Kind = r.Kind;
            item.GlAccountId = r.GlAccountId;
            item.BankName = Clean(r.BankName);
            item.AccountNumber = Clean(r.AccountNumber);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.FinanceCashAccounts, PermissionAction.Edit);
    }

    private static void MapBudgets(RouteGroupBuilder group)
    {
        group.MapGet("/budgets", async (Guid? fiscalPeriodId, FinanceDbContext db, CancellationToken ct) =>
        {
            var query = db.Budgets.AsQueryable();
            if (fiscalPeriodId is { } periodId) query = query.Where(b => b.FiscalPeriodId == periodId);
            return Results.Ok(await query.OrderBy(b => b.AccountId).ToListAsync(ct));
        }).RequirePermission(WellKnownPages.FinanceBudgets, PermissionAction.View);

        group.MapPost("/budgets", async (
            SaveBudgetRequest r,
            FinanceDbContext db,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (r.FiscalPeriodId == Guid.Empty || r.Amount < 0 || !OptionalText(r.Notes, 2000))
                return Invalid("Check the fiscal period, amount, and notes.");
            if (!await db.Accounts.AnyAsync(a => a.Id == r.AccountId, ct))
                return Invalid("The account does not exist in this church.");
            if (await db.Budgets.AnyAsync(b => b.FiscalPeriodId == r.FiscalPeriodId && b.AccountId == r.AccountId && b.OrganizationUnitId == r.OrganizationUnitId, ct))
                return Results.Conflict("A budget already exists for this period, account, and unit.");

            var item = new Budget
            {
                FiscalPeriodId = r.FiscalPeriodId,
                AccountId = r.AccountId,
                OrganizationUnitId = r.OrganizationUnitId,
                Amount = r.Amount,
                Notes = Clean(r.Notes),
            };
            db.Budgets.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/finance/budgets/{item.Id}", item);
        }).RequirePermission(WellKnownPages.FinanceBudgets, PermissionAction.Create);

        group.MapPut("/budgets/{id:guid}", async (
            Guid id,
            SaveBudgetRequest r,
            FinanceDbContext db,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.Budgets.FirstOrDefaultAsync(b => b.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (r.FiscalPeriodId == Guid.Empty || r.Amount < 0 || !OptionalText(r.Notes, 2000))
                return Invalid("Check the fiscal period, amount, and notes.");
            if (!await db.Accounts.AnyAsync(a => a.Id == r.AccountId, ct))
                return Invalid("The account does not exist in this church.");
            if (await db.Budgets.AnyAsync(b => b.Id != id && b.FiscalPeriodId == r.FiscalPeriodId && b.AccountId == r.AccountId && b.OrganizationUnitId == r.OrganizationUnitId, ct))
                return Results.Conflict("A budget already exists for this period, account, and unit.");

            item.FiscalPeriodId = r.FiscalPeriodId;
            item.AccountId = r.AccountId;
            item.OrganizationUnitId = r.OrganizationUnitId;
            item.Amount = r.Amount;
            item.Notes = Clean(r.Notes);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.FinanceBudgets, PermissionAction.Edit);

        group.MapDelete("/budgets/{id:guid}", async (
            Guid id,
            FinanceDbContext db,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.Budgets.FirstOrDefaultAsync(b => b.Id == id, ct);
            if (item is null) return Results.NotFound();
            db.Budgets.Remove(item);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.FinanceBudgets, PermissionAction.Delete);
    }

    private static void MapVouchers(RouteGroupBuilder group)
    {
        group.MapGet("/vouchers", async (Guid? fiscalPeriodId, VoucherStatus? status, FinanceDbContext db, CancellationToken ct) =>
        {
            var query = db.Vouchers.AsQueryable();
            if (fiscalPeriodId is { } periodId) query = query.Where(v => v.FiscalPeriodId == periodId);
            if (status is { } s) query = query.Where(v => v.Status == s);
            return Results.Ok(await query.OrderByDescending(v => v.VoucherDate).ThenBy(v => v.Number).ToListAsync(ct));
        }).RequirePermission(WellKnownPages.FinanceVouchers, PermissionAction.View);

        group.MapGet("/vouchers/{id:guid}", async (Guid id, FinanceDbContext db, CancellationToken ct) =>
        {
            var voucher = await db.Vouchers.FirstOrDefaultAsync(v => v.Id == id, ct);
            if (voucher is null) return Results.NotFound();
            var lines = await db.VoucherLines.Where(l => l.VoucherId == id).OrderBy(l => l.LineNumber).ToListAsync(ct);
            return Results.Ok(new { voucher, lines });
        }).RequirePermission(WellKnownPages.FinanceVouchers, PermissionAction.View);

        group.MapPost("/vouchers", async (
            CreateVoucherRequest r,
            FinanceDbContext db,
            PlatformDbContext platformDb,
            INumberSequenceService sequences,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (!Enum.IsDefined(r.VoucherType) || r.VoucherDate == default)
                return Invalid("Provide a valid voucher type and date.");
            if (!OptionalText(r.Reference, 100) || !OptionalText(r.Description, 1000) || !OptionalText(r.PartyName, 200))
                return Invalid("One or more voucher fields exceed the maximum length.");

            var (lineError, totalDebit, totalCredit) = EvaluateLines(r.Lines);
            if (lineError is not null) return Invalid(lineError);
            if (await ValidatePostableAccountsAsync(db, r.Lines, ct) is { } accountError) return Invalid(accountError);

            var (numError, statusCode, period, number) = await ResolveVoucherPeriodAndNumberAsync(
                r.Number, r.VoucherType, r.VoucherDate, churchId, platformDb, sequences, ct);
            if (numError is not null) return Results.Problem(detail: numError, statusCode: statusCode);

            if (await db.Vouchers.AnyAsync(v => v.FiscalPeriodId == period!.Id && v.VoucherType == r.VoucherType && v.Number == number!, ct))
                return Results.Conflict("Voucher number already exists for this fiscal period and type.");

            var item = new Voucher
            {
                VoucherType = r.VoucherType,
                Number = number!,
                FiscalPeriodId = period!.Id,
                VoucherDate = r.VoucherDate,
                Reference = Clean(r.Reference),
                Description = Clean(r.Description),
                OrganizationUnitId = r.OrganizationUnitId,
                PartyName = Clean(r.PartyName),
                Status = VoucherStatus.Draft,
                TotalDebit = totalDebit,
                TotalCredit = totalCredit,
            };
            db.Vouchers.Add(item);
            AddLines(db, item, r.Lines);
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord("Created", nameof(Voucher), item.Id.ToString(), churchId, null, null, null,
                $"{{\"number\":\"{item.Number}\",\"totalDebit\":{item.TotalDebit}}}"), ct);
            return Results.Created($"/api/finance/vouchers/{item.Id}", item);
        }).RequirePermission(WellKnownPages.FinanceVouchers, PermissionAction.Create);

        group.MapPut("/vouchers/{id:guid}", async (
            Guid id,
            UpdateVoucherRequest r,
            FinanceDbContext db,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.Vouchers.FirstOrDefaultAsync(v => v.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.Status != VoucherStatus.Draft) return Results.Conflict("Only a draft voucher can be edited.");
            if (!OptionalText(r.Reference, 100) || !OptionalText(r.Description, 1000) || !OptionalText(r.PartyName, 200))
                return Invalid("One or more voucher fields exceed the maximum length.");

            var (lineError, totalDebit, totalCredit) = EvaluateLines(r.Lines);
            if (lineError is not null) return Invalid(lineError);
            if (await ValidatePostableAccountsAsync(db, r.Lines, ct) is { } accountError) return Invalid(accountError);

            var existing = await db.VoucherLines.Where(l => l.VoucherId == id).ToListAsync(ct);
            db.VoucherLines.RemoveRange(existing);

            item.Reference = Clean(r.Reference);
            item.Description = Clean(r.Description);
            item.OrganizationUnitId = r.OrganizationUnitId;
            item.PartyName = Clean(r.PartyName);
            item.TotalDebit = totalDebit;
            item.TotalCredit = totalCredit;
            AddLines(db, item, r.Lines);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequirePermission(WellKnownPages.FinanceVouchers, PermissionAction.Edit);

        group.MapPost("/vouchers/{id:guid}/submit", async (
            Guid id,
            FinanceDbContext db,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.Vouchers.FirstOrDefaultAsync(v => v.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.Status != VoucherStatus.Draft) return Results.Conflict($"Voucher is already {item.Status}.");

            item.Status = VoucherStatus.PendingApproval;
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord("SubmittedForApproval", nameof(Voucher), item.Id.ToString(), churchId, null, null, null, null), ct);
            return Results.Ok(item);
        }).RequirePermission(WellKnownPages.FinanceVouchers, PermissionAction.Edit);

        group.MapPost("/vouchers/{id:guid}/approve", async (
            Guid id,
            FinanceDbContext db,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.Vouchers.FirstOrDefaultAsync(v => v.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.Status != VoucherStatus.PendingApproval) return Results.Conflict($"Voucher is not awaiting approval (status {item.Status}).");

            item.Status = VoucherStatus.Approved;
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord("Approved", nameof(Voucher), item.Id.ToString(), churchId, null, null, null, null), ct);
            return Results.Ok(item);
        }).RequirePermission(WellKnownPages.FinanceVouchers, PermissionAction.Approve);

        group.MapPost("/vouchers/{id:guid}/reject", async (
            Guid id,
            VoucherDecisionRequest r,
            FinanceDbContext db,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.Vouchers.FirstOrDefaultAsync(v => v.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.Status != VoucherStatus.PendingApproval) return Results.Conflict($"Voucher is not awaiting approval (status {item.Status}).");

            item.Status = VoucherStatus.Rejected;
            item.RejectionReason = Clean(r.Reason);
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord("Rejected", nameof(Voucher), item.Id.ToString(), churchId, null, null, null, null), ct);
            return Results.Ok(item);
        }).RequirePermission(WellKnownPages.FinanceVouchers, PermissionAction.Reject);

        group.MapPost("/vouchers/{id:guid}/post", async (
            Guid id,
            FinanceDbContext db,
            PlatformDbContext platformDb,
            IAuditLog audit,
            IClock clock,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.Vouchers.FirstOrDefaultAsync(v => v.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.Status != VoucherStatus.Approved) return Results.Conflict($"Voucher must be approved before posting (status {item.Status}).");

            var period = await platformDb.FiscalPeriods
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.ChurchId == churchId && p.Id == item.FiscalPeriodId, ct);
            if (period is null) return Results.Conflict("The voucher's fiscal period no longer exists.");
            if (period.State != FiscalPeriodState.Open)
                return Results.Conflict($"Fiscal period '{period.Name}' is {period.State}; posting is only allowed while it is Open.");

            item.Status = VoucherStatus.Posted;
            item.PostedAtUtc = clock.UtcNow;
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord("Posted", nameof(Voucher), item.Id.ToString(), churchId, null, null, null, null), ct);
            return Results.Ok(item);
        }).RequirePermission(WellKnownPages.FinanceVouchers, PermissionAction.Approve);

        group.MapPost("/vouchers/{id:guid}/cancel", async (
            Guid id,
            FinanceDbContext db,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.Vouchers.FirstOrDefaultAsync(v => v.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.Status == VoucherStatus.Posted) return Results.Conflict("A posted voucher cannot be cancelled.");
            if (item.Status == VoucherStatus.Cancelled) return Results.Conflict("Voucher is already cancelled.");

            item.Status = VoucherStatus.Cancelled;
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord("Cancelled", nameof(Voucher), item.Id.ToString(), churchId, null, null, null, null), ct);
            return Results.Ok(item);
        }).RequirePermission(WellKnownPages.FinanceVouchers, PermissionAction.Edit);
    }

    private static void AddLines(FinanceDbContext db, Voucher voucher, IReadOnlyList<VoucherLineRequest> lines)
    {
        var lineNumber = 1;
        foreach (var line in lines)
        {
            db.VoucherLines.Add(new VoucherLine
            {
                VoucherId = voucher.Id,
                LineNumber = lineNumber++,
                AccountId = line.AccountId,
                Debit = line.Debit,
                Credit = line.Credit,
                Description = Clean(line.Description),
            });
        }
    }

    private static void MapMemberDues(RouteGroupBuilder group)
    {
        group.MapGet("/member-dues", async (Guid? fiscalPeriodId, MemberDueStatus? status, FinanceDbContext db, CancellationToken ct) =>
        {
            var query = db.MemberDues.AsQueryable();
            if (fiscalPeriodId is { } periodId) query = query.Where(d => d.FiscalPeriodId == periodId);
            if (status is { } s) query = query.Where(d => d.Status == s);
            return Results.Ok(await query.OrderBy(d => d.MemberName).ToListAsync(ct));
        }).RequirePermission(WellKnownPages.FinanceMemberDues, PermissionAction.View);

        group.MapPost("/member-dues", async (
            SaveMemberDueRequest r,
            FinanceDbContext db,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            if (r.FiscalPeriodId == Guid.Empty || !ValidText(r.MemberReference, 50) || !ValidText(r.MemberName, 200)
                || r.Amount < 0 || !OptionalText(r.Notes, 2000))
                return Invalid("Check the fiscal period, member, amount, and field lengths.");
            if (await db.MemberDues.AnyAsync(d => d.FiscalPeriodId == r.FiscalPeriodId && d.MemberReference == r.MemberReference.Trim(), ct))
                return Results.Conflict("A due already exists for this member and fiscal period.");

            var item = new MemberDue
            {
                FiscalPeriodId = r.FiscalPeriodId,
                MemberReference = r.MemberReference.Trim(),
                MemberName = r.MemberName.Trim(),
                Amount = r.Amount,
                AmountPaid = 0m,
                Status = MemberDueStatus.Unpaid,
                Notes = Clean(r.Notes),
            };
            db.MemberDues.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/finance/member-dues/{item.Id}", item);
        }).RequirePermission(WellKnownPages.FinanceMemberDues, PermissionAction.Create);

        group.MapPost("/member-dues/{id:guid}/payments", async (
            Guid id,
            RecordPaymentRequest r,
            FinanceDbContext db,
            IAuditLog audit,
            ICurrentUser user,
            CancellationToken ct) =>
        {
            if (user.ChurchId is not { } churchId) return Results.Unauthorized();
            var item = await db.MemberDues.FirstOrDefaultAsync(d => d.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (r.Amount <= 0) return Invalid("A payment amount greater than zero is required.");

            item.AmountPaid += r.Amount;
            item.Status = item.AmountPaid >= item.Amount
                ? MemberDueStatus.Paid
                : item.AmountPaid > 0m
                    ? MemberDueStatus.Partial
                    : MemberDueStatus.Unpaid;
            await db.SaveChangesAsync(ct);
            await audit.WriteAsync(new AuditRecord("PaymentRecorded", nameof(MemberDue), item.Id.ToString(), churchId, null, null, null,
                $"{{\"amountPaid\":{item.AmountPaid}}}"), ct);
            return Results.Ok(item);
        }).RequirePermission(WellKnownPages.FinanceMemberDues, PermissionAction.Edit);
    }

    private static void MapReports(RouteGroupBuilder group)
    {
        group.MapGet("/reports/trial-balance", async (FinanceDbContext db, CancellationToken ct) =>
        {
            var balances = await (from line in db.VoucherLines
                                  join voucher in db.Vouchers on line.VoucherId equals voucher.Id
                                  where voucher.Status == VoucherStatus.Posted
                                  group new { line.Debit, line.Credit } by line.AccountId into g
                                  select new { AccountId = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
                .ToListAsync(ct);

            var accounts = await db.Accounts.ToDictionaryAsync(a => a.Id, ct);
            var rows = balances
                .Where(b => accounts.ContainsKey(b.AccountId))
                .OrderBy(b => accounts[b.AccountId].Code)
                .Select(b => new TrialBalanceRow(
                    b.AccountId,
                    accounts[b.AccountId].Code,
                    accounts[b.AccountId].Name,
                    accounts[b.AccountId].AccountType,
                    b.Debit,
                    b.Credit,
                    b.Debit - b.Credit))
                .ToList();

            var totalDebit = rows.Sum(x => x.Debit);
            var totalCredit = rows.Sum(x => x.Credit);
            return Results.Ok(new TrialBalanceReport(rows, totalDebit, totalCredit, totalDebit == totalCredit));
        }).RequirePermission(WellKnownPages.FinanceReports, PermissionAction.View);

        group.MapGet("/reports/income-expense", async (FinanceDbContext db, CancellationToken ct) =>
        {
            var balances = await (from line in db.VoucherLines
                                  join voucher in db.Vouchers on line.VoucherId equals voucher.Id
                                  where voucher.Status == VoucherStatus.Posted
                                  group new { line.Debit, line.Credit } by line.AccountId into g
                                  select new { AccountId = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
                .ToListAsync(ct);

            var accounts = await db.Accounts.ToDictionaryAsync(a => a.Id, ct);
            var income = new List<IncomeExpenseRow>();
            var expenses = new List<IncomeExpenseRow>();
            foreach (var balance in balances)
            {
                if (!accounts.TryGetValue(balance.AccountId, out var account))
                {
                    continue;
                }

                if (account.AccountType == AccountType.Income)
                {
                    income.Add(new IncomeExpenseRow(account.Id, account.Code, account.Name, account.AccountType, balance.Credit - balance.Debit));
                }
                else if (account.AccountType == AccountType.Expense)
                {
                    expenses.Add(new IncomeExpenseRow(account.Id, account.Code, account.Name, account.AccountType, balance.Debit - balance.Credit));
                }
            }

            income = income.OrderBy(x => x.Code).ToList();
            expenses = expenses.OrderBy(x => x.Code).ToList();
            var totalIncome = income.Sum(x => x.Amount);
            var totalExpense = expenses.Sum(x => x.Amount);
            return Results.Ok(new IncomeExpenseReport(income, expenses, totalIncome, totalExpense, totalIncome - totalExpense));
        }).RequirePermission(WellKnownPages.FinanceReports, PermissionAction.View);

        group.MapGet("/reports/budget-variance", async (FinanceDbContext db, CancellationToken ct) =>
        {
            var budgets = await db.Budgets.ToListAsync(ct);
            var accounts = await db.Accounts.ToDictionaryAsync(a => a.Id, ct);
            var periodIds = budgets.Select(b => b.FiscalPeriodId).Distinct().ToList();

            var posted = await (from line in db.VoucherLines
                                join voucher in db.Vouchers on line.VoucherId equals voucher.Id
                                where voucher.Status == VoucherStatus.Posted && periodIds.Contains(voucher.FiscalPeriodId)
                                select new { voucher.FiscalPeriodId, line.AccountId, line.Debit, line.Credit })
                .ToListAsync(ct);

            var rows = budgets
                .Select(budget =>
                {
                    var account = accounts.TryGetValue(budget.AccountId, out var a) ? a : null;
                    var actual = posted
                        .Where(p => p.FiscalPeriodId == budget.FiscalPeriodId && p.AccountId == budget.AccountId)
                        .Sum(p => account?.AccountType == AccountType.Income ? p.Credit - p.Debit : p.Debit - p.Credit);
                    return new BudgetVarianceRow(
                        budget.Id,
                        budget.AccountId,
                        account?.Code ?? string.Empty,
                        account?.Name ?? string.Empty,
                        budget.FiscalPeriodId,
                        budget.OrganizationUnitId,
                        budget.Amount,
                        actual,
                        budget.Amount - actual);
                })
                .OrderBy(r => r.AccountCode)
                .ToList();

            return Results.Ok(rows);
        }).RequirePermission(WellKnownPages.FinanceReports, PermissionAction.View);
    }
}
