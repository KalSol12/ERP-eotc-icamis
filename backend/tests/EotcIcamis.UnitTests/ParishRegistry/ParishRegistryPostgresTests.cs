using EotcIcamis.Core.Abstractions;
using EotcIcamis.Identity.Domain;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Infrastructure.Services;
using EotcIcamis.Organization.Domain;
using EotcIcamis.ParishRegistry.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace EotcIcamis.UnitTests.ParishRegistry;

public sealed class ParishPostgresFactAttribute : FactAttribute
{
    public ParishPostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EOTC_PARISH_TEST_CONNECTION")))
            Skip = "A disposable Parish Registry PostgreSQL database was not provided.";
    }
}

public class ParishRegistryPostgresTests
{
    private sealed class TestUser(Guid churchId) : ICurrentUser
    {
        public Guid? UserId => null;
        public Guid? ChurchId => churchId;
        public string? UserName => null;
        public bool IsAuthenticated => true;
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public required UnitOfWork Work { get; init; }
        public required ParishRegistryDbContext Registry { get; init; }
        public required IdentityDbContext Identity { get; init; }
        public required OrganizationDbContext Organization { get; init; }
        public required AuditDbContext Audit { get; init; }
        public required Church Church { get; init; }

        public static async Task<Fixture> CreateAsync()
        {
            var connection = Environment.GetEnvironmentVariable("EOTC_PARISH_TEST_CONNECTION")!;
            if (new NpgsqlConnectionStringBuilder(connection).Database != "eotc_parish_test")
                throw new InvalidOperationException("Use the dedicated eotc_parish_test database.");
            var config = new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:Default"] = connection }).Build();
            var work = new UnitOfWork(config);
            await work.BeginAsync();
            var church = new Church { Code = Guid.NewGuid().ToString("N"), Name = "Registry test parish" };
            var user = new TestUser(church.Id);
            var clock = new SystemClock();
            var organization = new OrganizationDbContext(new DbContextOptionsBuilder<OrganizationDbContext>().UseNpgsql(work.Connection).Options, user, clock, work);
            var identity = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>().UseNpgsql(work.Connection).Options, user, clock, work);
            var registry = new ParishRegistryDbContext(new DbContextOptionsBuilder<ParishRegistryDbContext>().UseNpgsql(work.Connection).Options, user, clock, work);
            var audit = new AuditDbContext(new DbContextOptionsBuilder<AuditDbContext>().UseNpgsql(work.Connection).Options, user, clock, work);
            organization.Churches.Add(church);
            await organization.SaveChangesAsync();
            return new Fixture { Work = work, Registry = registry, Identity = identity, Organization = organization, Audit = audit, Church = church };
        }

        public async ValueTask DisposeAsync()
        {
            await Work.RollbackAsync();
            await Registry.DisposeAsync();
            await Identity.DisposeAsync();
            await Organization.DisposeAsync();
            await Audit.DisposeAsync();
            await Work.DisposeAsync();
        }
    }

    [ParishPostgresFact]
    public async Task PersonReferenceAndMembershipHistoryRoundTrip()
    {
        await using var f = await Fixture.CreateAsync();
        var person = new Person { Code = "P1", FirstName = "Test", FullName = "Test Person" };
        f.Identity.People.Add(person);
        await f.Identity.SaveChangesAsync();
        var directory = new PersonDirectory(f.Identity);
        Assert.True(await directory.PersonExistsAsync(person.Id));
        Assert.False(await directory.PersonExistsAsync(Guid.NewGuid()));
        var membership = new ParishMembership { PersonId = person.Id, MemberNumber = "M1", JoinedDate = new DateOnly(2025, 1, 1) };
        f.Registry.Memberships.Add(membership);
        f.Registry.MembershipStatusEntries.Add(new MembershipStatusEntry { MembershipId = membership.Id, Status = MembershipStatus.Active, EffectiveDate = membership.JoinedDate });
        await f.Registry.SaveChangesAsync();
        membership.Status = MembershipStatus.Inactive;
        membership.EndedDate = new DateOnly(2025, 6, 1);
        f.Registry.MembershipStatusEntries.Add(new MembershipStatusEntry { MembershipId = membership.Id, Status = membership.Status, EffectiveDate = membership.EndedDate.Value });
        await f.Registry.SaveChangesAsync();
        f.Registry.ChangeTracker.Clear();
        Assert.Equal(person.Id, (await f.Registry.Memberships.SingleAsync()).PersonId);
        Assert.Equal(2, await f.Registry.MembershipStatusEntries.CountAsync());
        Assert.Equal("Test Person", (await f.Identity.People.SingleAsync()).FullName);
    }

    [ParishPostgresFact]
    public async Task MembershipStatusHistoryKeepsReason()
    {
        await using var f = await Fixture.CreateAsync();
        var membership = new ParishMembership { PersonId = Guid.NewGuid(), MemberNumber = "M-REASON", JoinedDate = new DateOnly(2025, 1, 1) };
        f.Registry.Memberships.Add(membership);
        f.Registry.MembershipStatusEntries.Add(new MembershipStatusEntry
        {
            MembershipId = membership.Id,
            Status = MembershipStatus.Active,
            EffectiveDate = membership.JoinedDate,
            Reason = "Initial registration",
        });
        await f.Registry.SaveChangesAsync();
        membership.Status = MembershipStatus.Transferred;
        membership.EndedDate = new DateOnly(2025, 6, 1);
        f.Registry.MembershipStatusEntries.Add(new MembershipStatusEntry
        {
            MembershipId = membership.Id,
            Status = MembershipStatus.Transferred,
            EffectiveDate = membership.EndedDate.Value,
            Reason = "Transferred to Debre Libanos parish",
        });
        await f.Registry.SaveChangesAsync();
        f.Registry.ChangeTracker.Clear();
        var history = await f.Registry.MembershipStatusEntries.OrderBy(x => x.EffectiveDate).ToListAsync();
        Assert.Equal(2, history.Count);
        Assert.Equal("Initial registration", history[0].Reason);
        Assert.Equal("Transferred to Debre Libanos parish", history[1].Reason);
    }

    [ParishPostgresFact]
    public async Task AuditSnapshotsWithAmharicTextAreAcceptedByJsonb()
    {
        await using var f = await Fixture.CreateAsync();
        var entry = new EotcIcamis.Audit.Domain.AuditEntry
        {
            ChurchId = f.Church.Id,
            Action = "Updated",
            EntityName = "Person",
            EntityId = Guid.NewGuid().ToString(),
            OccurredAtUtc = DateTimeOffset.UtcNow,
            OldValues = ParishRegistryAuditJson.Serialize(new { fullNameAm = "አበበ ከበደ ታደሰ", reason = "ንስሐ" }),
            NewValues = ParishRegistryAuditJson.Serialize(new { fullNameAm = "አበበ ከበደ", note = "<script>አ" }),
        };
        f.Audit.AuditEntries.Add(entry);
        await f.Audit.SaveChangesAsync();
        f.Audit.ChangeTracker.Clear();
        var stored = await f.Audit.AuditEntries.SingleAsync(x => x.Id == entry.Id);
        Assert.Contains("አበበ ከበደ ታደሰ", stored.OldValues);
        Assert.Contains("አበበ ከበደ", stored.NewValues);
    }

    [ParishPostgresFact]
    public async Task DuplicateActiveRegistrationIsRejected()
    {
        await using var f = await Fixture.CreateAsync();
        var personId = Guid.NewGuid();
        f.Registry.Memberships.Add(new ParishMembership { PersonId = personId, MemberNumber = "M1", JoinedDate = new DateOnly(2025, 1, 1) });
        await f.Registry.SaveChangesAsync();
        f.Registry.Memberships.Add(new ParishMembership { PersonId = personId, MemberNumber = "M2", JoinedDate = new DateOnly(2025, 2, 1) });
        await Assert.ThrowsAsync<DbUpdateException>(() => f.Registry.SaveChangesAsync());
    }

    [ParishPostgresFact]
    public async Task HouseholdAndUnitTermsPreserveHistory()
    {
        await using var f = await Fixture.CreateAsync();
        var type = new OrganizationType { Code = "parish", Name = "Parish" };
        var unit = new OrganizationUnit { OrganizationTypeId = type.Id, Code = "P1", Name = "Parish unit" };
        f.Organization.AddRange(type, unit);
        await f.Organization.SaveChangesAsync();
        var directory = new OrganizationDirectory(f.Organization);
        Assert.True(await directory.UnitExistsAsync(f.Church.Id, unit.Id));
        Assert.False(await directory.UnitExistsAsync(f.Church.Id, Guid.NewGuid()));
        var household = new Household { HouseholdNumber = "H1", Name = "Test household" };
        var member = new ParishMembership { PersonId = Guid.NewGuid(), MemberNumber = "M1", HouseholdId = household.Id, JoinedDate = new DateOnly(2025, 1, 1) };
        f.Registry.AddRange(household, member);
        f.Registry.HouseholdMembers.Add(new HouseholdMember { HouseholdId = household.Id, PersonId = member.PersonId, Relationship = HouseholdRelationship.Head });
        var term = new MembershipUnitTerm { MembershipId = member.Id, OrganizationUnitId = unit.Id, StartDate = member.JoinedDate };
        f.Registry.MembershipUnitTerms.Add(term);
        await f.Registry.SaveChangesAsync();
        term.EndDate = new DateOnly(2025, 6, 1);
        await f.Registry.SaveChangesAsync();
        f.Registry.ChangeTracker.Clear();
        Assert.Equal(new DateOnly(2025, 6, 1), (await f.Registry.MembershipUnitTerms.SingleAsync()).EndDate);
        Assert.Equal(member.PersonId, (await f.Registry.HouseholdMembers.SingleAsync()).PersonId);
        Assert.Equal(household.Id, (await f.Registry.Memberships.SingleAsync()).HouseholdId);
    }

    [ParishPostgresFact]
    public async Task SacramentCorrectionRetainsOriginalEntry()
    {
        await using var f = await Fixture.CreateAsync();
        var original = new SacramentRegisterEntry
        {
            EntryNumber = "S1", PersonId = Guid.NewGuid(), Type = SacramentType.Baptism,
            EventDate = new DateOnly(2025, 1, 1), Location = "Original location"
        };
        f.Registry.SacramentEntries.Add(original);
        await f.Registry.SaveChangesAsync();
        f.Registry.SacramentEntries.Add(new SacramentRegisterEntry
        {
            EntryNumber = "S2", PersonId = original.PersonId, Type = original.Type,
            EventDate = original.EventDate, Location = "Corrected location",
            CorrectsEntryId = original.Id, CorrectionReason = "Location correction"
        });
        await f.Registry.SaveChangesAsync();
        f.Registry.ChangeTracker.Clear();
        Assert.Equal("Original location", (await f.Registry.SacramentEntries.SingleAsync(x => x.Id == original.Id)).Location);
        Assert.Equal(original.Id, (await f.Registry.SacramentEntries.SingleAsync(x => x.CorrectsEntryId == original.Id)).CorrectsEntryId);
    }

    [ParishPostgresFact]
    public async Task ConcurrentDuplicateBusinessRowsAreRejectedByPostgres()
    {
        var connection = Environment.GetEnvironmentVariable("EOTC_PARISH_TEST_CONNECTION")!;
        if (new NpgsqlConnectionStringBuilder(connection).Database != "eotc_parish_test")
            throw new InvalidOperationException("Use the dedicated eotc_parish_test database.");
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:Default"] = connection }).Build();
        var churchId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        async Task<T> Run<T>(Func<ParishRegistryDbContext, Task<T>> operation)
        {
            await using var work = new UnitOfWork(config);
            await using var db = new ParishRegistryDbContext(
                new DbContextOptionsBuilder<ParishRegistryDbContext>().UseNpgsql(connection).Options,
                new TestUser(churchId), new SystemClock(), work);
            return await operation(db);
        }
        async Task<bool> Insert(Func<ParishRegistryDbContext, Task> operation)
        {
            return await Run(async db =>
            {
                try
                {
                    await operation(db);
                    await db.SaveChangesAsync();
                    return true;
                }
                catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
                {
                    return false;
                }
            });
        }
        try
        {
            var registrations = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => Insert(db =>
            {
                db.Memberships.Add(new ParishMembership { PersonId = personId, MemberNumber = $"M{i}", JoinedDate = new DateOnly(2025, 1, 1) });
                return Task.CompletedTask;
            })));
            Assert.Single(registrations, x => x);
            var membershipId = await Run(db => db.Memberships.Select(x => x.Id).SingleAsync());
            var householdId = await Run(async db =>
            {
                var household = new Household { HouseholdNumber = "H1", Name = "Test household" };
                db.Households.Add(household);
                await db.SaveChangesAsync();
                return household.Id;
            });
            var householdMembers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Insert(db =>
            {
                db.HouseholdMembers.Add(new HouseholdMember { HouseholdId = householdId, PersonId = personId, Relationship = HouseholdRelationship.Head });
                return Task.CompletedTask;
            })));
            Assert.Single(householdMembers, x => x);
            var unitId = Guid.NewGuid();
            var terms = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Insert(db =>
            {
                db.MembershipUnitTerms.Add(new MembershipUnitTerm { MembershipId = membershipId, OrganizationUnitId = unitId, StartDate = new DateOnly(2025, 1, 1) });
                return Task.CompletedTask;
            })));
            Assert.Single(terms, x => x);
        }
        finally
        {
            await Run(async db =>
            {
                await db.MembershipUnitTerms.Where(x => x.ChurchId == churchId).ExecuteDeleteAsync();
                await db.HouseholdMembers.Where(x => x.ChurchId == churchId).ExecuteDeleteAsync();
                await db.Memberships.Where(x => x.ChurchId == churchId).ExecuteDeleteAsync();
                await db.Households.Where(x => x.ChurchId == churchId).ExecuteDeleteAsync();
                return true;
            });
        }
    }
}
