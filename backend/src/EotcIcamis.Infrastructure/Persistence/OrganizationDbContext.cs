using EotcIcamis.Core.Abstractions;
using EotcIcamis.Organization.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Persistence;

/// <summary>Owns the <c>organization</c> schema (Blueprint sections 10.1 and 11).</summary>
public class OrganizationDbContext : AppDbContextBase
{
    public const string Schema = "organization";

    public OrganizationDbContext(DbContextOptions<OrganizationDbContext> options, ICurrentUser currentUser, IClock clock, UnitOfWork unitOfWork)
        : base(options, currentUser, clock, unitOfWork, "EotcIcamis.Infrastructure.Persistence.Configurations.Organization")
    {
    }

    public DbSet<Church> Churches => Set<Church>();

    public DbSet<OrganizationType> OrganizationTypes => Set<OrganizationType>();

    public DbSet<OrganizationTypeModule> OrganizationTypeModules => Set<OrganizationTypeModule>();

    public DbSet<OrganizationUnit> OrganizationUnits => Set<OrganizationUnit>();

    public DbSet<Position> Positions => Set<Position>();

    public DbSet<Committee> Committees => Set<Committee>();

    public DbSet<CommitteeMembership> CommitteeMemberships => Set<CommitteeMembership>();

    public DbSet<PositionAssignment> PositionAssignments => Set<PositionAssignment>();

    public DbSet<ChurchModuleEnablement> ChurchModuleEnablements => Set<ChurchModuleEnablement>();
}
