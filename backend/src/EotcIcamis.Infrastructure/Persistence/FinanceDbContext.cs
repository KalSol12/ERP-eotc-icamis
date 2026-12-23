using EotcIcamis.Core.Abstractions;
using EotcIcamis.Finance.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Persistence;

/// <summary>Owns the <c>finance</c> schema: the double-entry general ledger (Blueprint section 8).</summary>
public class FinanceDbContext : AppDbContextBase
{
    public const string Schema = "finance";

    public FinanceDbContext(DbContextOptions<FinanceDbContext> options, ICurrentUser currentUser, IClock clock, UnitOfWork unitOfWork)
        : base(options, currentUser, clock, unitOfWork, "EotcIcamis.Infrastructure.Persistence.Configurations.Finance")
    {
    }

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<CashAccount> CashAccounts => Set<CashAccount>();

    public DbSet<Budget> Budgets => Set<Budget>();

    public DbSet<Voucher> Vouchers => Set<Voucher>();

    public DbSet<VoucherLine> VoucherLines => Set<VoucherLine>();

    public DbSet<MemberDue> MemberDues => Set<MemberDue>();
}
