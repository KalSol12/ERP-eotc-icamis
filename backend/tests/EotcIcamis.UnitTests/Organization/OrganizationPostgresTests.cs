using EotcIcamis.Core.Abstractions;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Organization.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace EotcIcamis.UnitTests.Organization;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EOTC_ORG_TEST_CONNECTION")))
            Skip = "A disposable PostgreSQL test database was not provided.";
    }
}

public class OrganizationPostgresTests
{
    private sealed class TestUser(Guid churchId) : ICurrentUser
    {
        public Guid? UserId => null;
        public Guid? ChurchId => churchId;
        public string? UserName => null;
        public bool IsAuthenticated => true;
    }

    [PostgresFact]
    public async Task ReferencedUnitsAndPositionsCannotBeDeletedAfterATermEnds()
    {
        var connection = Environment.GetEnvironmentVariable("EOTC_ORG_TEST_CONNECTION")!;
        if (new NpgsqlConnectionStringBuilder(connection).Database != "eotc_org_test")
            throw new InvalidOperationException("Use the dedicated eotc_org_test database.");
        var options = new DbContextOptionsBuilder<OrganizationDbContext>().UseNpgsql(connection).Options;
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:Default"] = connection }).Build();
        var church = new Church { Code = Guid.NewGuid().ToString("N"), Name = "Lifecycle test" };
        await using var work = new UnitOfWork(configuration);
        using var db = new OrganizationDbContext(options, new TestUser(church.Id), new SystemClock(), work);
        await db.Database.EnsureCreatedAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var type = new OrganizationType { ChurchId = church.Id, Code = "office", Name = "Office" };
        var unit = new OrganizationUnit { ChurchId = church.Id, OrganizationTypeId = type.Id, Code = "office", Name = "Office" };
        var position = new Position { ChurchId = church.Id, Code = "admin", Name = "Administrator" };
        db.AddRange(church, type, unit, position);
        await db.SaveChangesAsync();
        var assignment = new PositionAssignment
        {
            PositionId = position.Id, OrganizationUnitId = unit.Id, PersonId = Guid.NewGuid(),
            StartDate = new DateOnly(2025, 1, 1), EndDate = new DateOnly(2025, 12, 31), IsActive = false
        };
        db.PositionAssignments.Add(assignment);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        db.Positions.Remove(await db.Positions.SingleAsync(x => x.Id == position.Id));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();
        var storedUnit = await db.OrganizationUnits.SingleAsync(x => x.Id == unit.Id);
        db.OrganizationUnits.Remove(storedUnit);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();
        db.OrganizationTypes.Remove(await db.OrganizationTypes.SingleAsync(x => x.Id == type.Id));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        await transaction.RollbackAsync();
    }

    [PostgresFact]
    public async Task FailedUnitWriteRollsBackTheWholeBusinessChange()
    {
        var connection = Environment.GetEnvironmentVariable("EOTC_ORG_TEST_CONNECTION")!;
        if (new NpgsqlConnectionStringBuilder(connection).Database != "eotc_org_test")
            throw new InvalidOperationException("Use the dedicated eotc_org_test database.");

        var options = new DbContextOptionsBuilder<OrganizationDbContext>().UseNpgsql(connection).Options;
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:Default"] = connection }).Build();
        var church = new Church { Code = Guid.NewGuid().ToString("N"), Name = "Rollback test parish" };
        await using var work = new UnitOfWork(configuration);
        using var db = new OrganizationDbContext(options, new TestUser(church.Id), new SystemClock(), work);
        await db.Database.EnsureCreatedAsync();
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            var type = new OrganizationType { ChurchId = church.Id, Code = "office", Name = "Office" };
            db.AddRange(church, type);
            await db.SaveChangesAsync();
            db.OrganizationUnits.Add(new OrganizationUnit
            {
                ChurchId = church.Id, OrganizationTypeId = Guid.NewGuid(), Code = "invalid", Name = "Invalid unit"
            });
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            await transaction.RollbackAsync();
        }
        db.ChangeTracker.Clear();
        Assert.False(await db.Churches.AnyAsync(x => x.Id == church.Id));
        Assert.False(await db.OrganizationTypes.AnyAsync(x => x.Id != Guid.Empty));
        Assert.False(await db.OrganizationUnits.AnyAsync());
    }

    [PostgresFact]
    public async Task TermsRoundTripOnPostgres()
    {
        var connection = Environment.GetEnvironmentVariable("EOTC_ORG_TEST_CONNECTION")!;
        var settings = new NpgsqlConnectionStringBuilder(connection);
        if (settings.Database != "eotc_org_test")
            throw new InvalidOperationException("Use the dedicated eotc_org_test database.");

        var options = new DbContextOptionsBuilder<OrganizationDbContext>().UseNpgsql(connection).Options;
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:Default"] = connection }).Build();
        var church = new Church { Code = "TEST", Name = "Test parish" };
        await using var work = new UnitOfWork(configuration);
        using var db = new OrganizationDbContext(options, new TestUser(church.Id), new SystemClock(), work);
        await db.Database.EnsureCreatedAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.Churches.Add(church);
        var type = new OrganizationType { ChurchId = church.Id, Code = "office", Name = "Office" };
        var unit = new OrganizationUnit { ChurchId = church.Id, OrganizationTypeId = type.Id, Code = "office", Name = "Office" };
        var committee = new Committee { ChurchId = church.Id, Code = "council", Name = "Council", OrganizationUnitId = unit.Id };
        var position = new Position { ChurchId = church.Id, Code = "admin", Name = "Administrator", OrganizationTypeId = type.Id };
        db.AddRange(type, unit, committee, position);
        await db.SaveChangesAsync();
        var person = Guid.NewGuid();
        var start = new DateOnly(2025, 1, 1);
        var end = new DateOnly(2025, 12, 31);
        var member = new CommitteeMembership { CommitteeId = committee.Id, PersonId = person, RoleInCommittee = "Chair", StartDate = start };
        var assignment = new PositionAssignment { PositionId = position.Id, OrganizationUnitId = unit.Id, PersonId = person, StartDate = start, IsPrimary = true };
        db.AddRange(member, assignment);
        await db.SaveChangesAsync();
        var memberId = member.Id;
        var assignmentId = assignment.Id;
        db.ChangeTracker.Clear();
        db.CommitteeMemberships.Add(new CommitteeMembership
        {
            CommitteeId = committee.Id, PersonId = person, RoleInCommittee = "Duplicate", StartDate = start
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();
        db.PositionAssignments.Add(new PositionAssignment
        {
            PositionId = position.Id, OrganizationUnitId = unit.Id, PersonId = person, StartDate = start
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();
        member = await db.CommitteeMemberships.SingleAsync(x => x.Id == memberId);
        assignment = await db.PositionAssignments.SingleAsync(x => x.Id == assignmentId);
        member.EndDate = end;
        member.IsActive = false;
        assignment.EndDate = end;
        assignment.IsActive = false;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var savedMember = await db.CommitteeMemberships.SingleAsync();
        var savedAssignment = await db.PositionAssignments.SingleAsync();
        Assert.Equal(person, savedMember.PersonId);
        Assert.Equal(committee.Id, savedMember.CommitteeId);
        Assert.Equal(end, savedMember.EndDate);
        Assert.False(savedMember.IsActive);
        Assert.Equal(position.Id, savedAssignment.PositionId);
        Assert.Equal(unit.Id, savedAssignment.OrganizationUnitId);
        Assert.Equal(end, savedAssignment.EndDate);
        Assert.True(savedAssignment.IsPrimary);
        Assert.False(savedAssignment.IsActive);
        await transaction.RollbackAsync();
    }
}
