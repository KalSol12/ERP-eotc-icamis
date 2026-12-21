using EotcIcamis.Core.Abstractions;
using EotcIcamis.Platform.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Persistence;

/// <summary>Owns the <c>platform</c> schema: numbering and fiscal period control (Blueprint section 13).</summary>
public class PlatformDbContext : AppDbContextBase
{
    public const string Schema = "platform";

    public PlatformDbContext(DbContextOptions<PlatformDbContext> options, ICurrentUser currentUser, IClock clock, UnitOfWork unitOfWork)
        : base(options, currentUser, clock, unitOfWork, "EotcIcamis.Infrastructure.Persistence.Configurations.Platform")
    {
    }

    public DbSet<NumberSequence> NumberSequences => Set<NumberSequence>();

    public DbSet<FiscalPeriod> FiscalPeriods => Set<FiscalPeriod>();
}
