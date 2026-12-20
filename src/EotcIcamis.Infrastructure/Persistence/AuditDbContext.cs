using EotcIcamis.Audit.Domain;
using EotcIcamis.Core.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Persistence;

/// <summary>Owns the <c>audit</c> schema. Append-only (Blueprint sections 9.4 and 9.5).</summary>
public class AuditDbContext : AppDbContextBase
{
    public const string Schema = "audit";

    public AuditDbContext(DbContextOptions<AuditDbContext> options, ICurrentUser currentUser, IClock clock)
        : base(options, currentUser, clock, "EotcIcamis.Infrastructure.Persistence.Configurations.Audit")
    {
    }

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
}
