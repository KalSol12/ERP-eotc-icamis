using EotcIcamis.Audit.Domain;
using EotcIcamis.Core.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Persistence;

/// <summary>Owns the <c>audit</c> schema. Append-only (Blueprint sections 9.4 and 9.5).</summary>
public class AuditDbContext : AppDbContextBase
{
    public const string Schema = "audit";

    public AuditDbContext(DbContextOptions<AuditDbContext> options, ICurrentUser currentUser, IClock clock, UnitOfWork unitOfWork)
        : base(options, currentUser, clock, unitOfWork, "EotcIcamis.Infrastructure.Persistence.Configurations.Audit")
    {
    }

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public override int SaveChanges()
    {
        RejectMutationOfExistingEntries();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        RejectMutationOfExistingEntries();
        return base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// The audit log is append-only: entries may be inserted but never updated or removed
    /// (Blueprint section 9.5). A database trigger enforces the same rule at the store (migration
    /// <c>AuditAppendOnly</c>); this guard fails fast with a clearer message.
    /// </summary>
    private void RejectMutationOfExistingEntries()
    {
        var offender = ChangeTracker.Entries<AuditEntry>()
            .FirstOrDefault(entry => entry.State is EntityState.Modified or EntityState.Deleted);

        if (offender is not null)
        {
            throw new InvalidOperationException(
                $"Audit entries are append-only: a {offender.State} of entry {offender.Entity.Id} was rejected.");
        }
    }
}
