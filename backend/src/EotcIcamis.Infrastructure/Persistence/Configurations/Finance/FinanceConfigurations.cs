using EotcIcamis.Finance.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EotcIcamis.Infrastructure.Persistence.Configurations.Finance;

/// <summary>
/// Fluent mappings for the finance module. Every unique key and every reference between
/// tenant-scoped tables is composite with ChurchId (Blueprint sections 2 and 9.5).
/// Cross-module references (FiscalPeriodId, OrganizationUnitId, WorkflowInstanceId,
/// MemberReference) are identifier-only and carry no foreign key, because a module may not depend
/// on another module's tables or span migrations across modules (Blueprint section 10.1).
/// </summary>
public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts", FinanceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.NameAm).HasMaxLength(200);
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.HasIndex(x => new { x.ChurchId, x.Code }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.ParentId });
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.ParentId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class CashAccountConfiguration : IEntityTypeConfiguration<CashAccount>
{
    public void Configure(EntityTypeBuilder<CashAccount> builder)
    {
        builder.ToTable("cash_accounts", FinanceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.BankName).HasMaxLength(200);
        builder.Property(x => x.AccountNumber).HasMaxLength(50);
        builder.HasIndex(x => new { x.ChurchId, x.GlAccountId });
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.GlAccountId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class BudgetConfiguration : IEntityTypeConfiguration<Budget>
{
    public void Configure(EntityTypeBuilder<Budget> builder)
    {
        builder.ToTable("budgets", FinanceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.HasIndex(x => new { x.ChurchId, x.FiscalPeriodId, x.AccountId, x.OrganizationUnitId }).IsUnique();
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.AccountId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class VoucherConfiguration : IEntityTypeConfiguration<Voucher>
{
    public void Configure(EntityTypeBuilder<Voucher> builder)
    {
        builder.ToTable("vouchers", FinanceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Number).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.PartyName).HasMaxLength(200);
        builder.Property(x => x.TotalDebit).HasPrecision(18, 2);
        builder.Property(x => x.TotalCredit).HasPrecision(18, 2);
        builder.Property(x => x.RejectionReason).HasMaxLength(1000);
        builder.HasIndex(x => new { x.ChurchId, x.FiscalPeriodId, x.VoucherType, x.Number }).IsUnique();
        builder.HasIndex(x => new { x.ChurchId, x.Status });
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });
    }
}

public class VoucherLineConfiguration : IEntityTypeConfiguration<VoucherLine>
{
    public void Configure(EntityTypeBuilder<VoucherLine> builder)
    {
        builder.ToTable("voucher_lines", FinanceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Debit).HasPrecision(18, 2);
        builder.Property(x => x.Credit).HasPrecision(18, 2);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasIndex(x => new { x.ChurchId, x.VoucherId });
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });

        builder.HasOne<Voucher>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.VoucherId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(x => new { x.ChurchId, x.AccountId })
            .HasPrincipalKey(x => new { x.ChurchId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class MemberDueConfiguration : IEntityTypeConfiguration<MemberDue>
{
    public void Configure(EntityTypeBuilder<MemberDue> builder)
    {
        builder.ToTable("member_dues", FinanceDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MemberReference).HasMaxLength(50).IsRequired();
        builder.Property(x => x.MemberName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.AmountPaid).HasPrecision(18, 2);
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.HasIndex(x => new { x.ChurchId, x.FiscalPeriodId, x.MemberReference }).IsUnique();
        builder.HasAlternateKey(x => new { x.ChurchId, x.Id });
    }
}
