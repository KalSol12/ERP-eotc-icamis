using EotcIcamis.Core.Abstractions;
using EotcIcamis.Governance.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Persistence;

/// <summary>Owns the <c>governance</c> schema (Blueprint section 3).</summary>
public class GovernanceDbContext : AppDbContextBase
{
    public const string Schema = "governance";

    public GovernanceDbContext(DbContextOptions<GovernanceDbContext> options, ICurrentUser currentUser, IClock clock, UnitOfWork unitOfWork)
        : base(options, currentUser, clock, unitOfWork, "EotcIcamis.Infrastructure.Persistence.Configurations.Governance")
    {
    }

    public DbSet<Policy> Policies => Set<Policy>();

    public DbSet<BoardMeeting> BoardMeetings => Set<BoardMeeting>();

    public DbSet<MeetingDecision> MeetingDecisions => Set<MeetingDecision>();

    public DbSet<ComplianceRecord> ComplianceRecords => Set<ComplianceRecord>();

    public DbSet<Correspondence> Correspondence => Set<Correspondence>();

    public DbSet<GovernanceRecord> Records => Set<GovernanceRecord>();
}
