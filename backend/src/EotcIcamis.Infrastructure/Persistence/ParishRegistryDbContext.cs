using EotcIcamis.Core.Abstractions;
using EotcIcamis.ParishRegistry.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Persistence;

/// <summary>Owns the parish registry schema and migration chain.</summary>
public sealed class ParishRegistryDbContext : AppDbContextBase
{
    public const string Schema = "parish_registry";

    public ParishRegistryDbContext(DbContextOptions<ParishRegistryDbContext> options, ICurrentUser currentUser, IClock clock, UnitOfWork unitOfWork)
        : base(options, currentUser, clock, unitOfWork, "EotcIcamis.Infrastructure.Persistence.Configurations.ParishRegistry")
    {
    }

    public DbSet<ParishPerson> People => Set<ParishPerson>();
    public DbSet<Household> Households => Set<Household>();
    public DbSet<ParishMemberProfile> MemberProfiles => Set<ParishMemberProfile>();
    public DbSet<ParishMembership> Memberships => Set<ParishMembership>();
    public DbSet<MembershipStatusEntry> MembershipStatusEntries => Set<MembershipStatusEntry>();
    public DbSet<HouseholdMember> HouseholdMembers => Set<HouseholdMember>();
    public DbSet<MembershipUnitTerm> MembershipUnitTerms => Set<MembershipUnitTerm>();
    public DbSet<SacramentRegisterEntry> SacramentEntries => Set<SacramentRegisterEntry>();
    public DbSet<BaptismRegisterDetail> BaptismDetails => Set<BaptismRegisterDetail>();
    public DbSet<ConvertBaptismRegisterDetail> ConvertBaptismDetails => Set<ConvertBaptismRegisterDetail>();
    public DbSet<MarriageRegisterDetail> MarriageDetails => Set<MarriageRegisterDetail>();
    public DbSet<DeathBurialRegisterDetail> DeathBurialDetails => Set<DeathBurialRegisterDetail>();
}
