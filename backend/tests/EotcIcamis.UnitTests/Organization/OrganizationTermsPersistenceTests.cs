using EotcIcamis.Core.Abstractions;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Organization.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EotcIcamis.UnitTests.Organization;

public class OrganizationTermsPersistenceTests
{
    private sealed class TestUser(Guid churchId) : ICurrentUser
    {
        public Guid? UserId => null;
        public Guid? ChurchId => churchId;
        public string? UserName => null;
        public bool IsAuthenticated => true;
    }

    [Fact]
    public async Task CommitteeAndOfficeTermsRetainTheirHistory()
    {
        var churchId = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<OrganizationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:Default"] = "Host=localhost;Database=unused" }).Build();
        await using var work = new UnitOfWork(configuration);
        using var db = new OrganizationDbContext(options, new TestUser(churchId), new SystemClock(), work);
        var type = new OrganizationType { ChurchId = churchId, Code = "office", Name = "Office" };
        var unit = new OrganizationUnit { ChurchId = churchId, Code = "office", Name = "Council Office", OrganizationTypeId = type.Id };
        var committee = new Committee { ChurchId = churchId, Code = "council", Name = "Council" };
        var position = new Position { ChurchId = churchId, Code = "admin", Name = "Administrator" };
        db.AddRange(type, unit, committee, position);
        await db.SaveChangesAsync();
        var personId = Guid.NewGuid();
        var start = new DateOnly(2024, 1, 1);
        var end = new DateOnly(2024, 12, 31);
        db.CommitteeMemberships.Add(new CommitteeMembership
        {
            CommitteeId = committee.Id, PersonId = personId, RoleInCommittee = "Chair", StartDate = start
        });
        db.PositionAssignments.Add(new PositionAssignment
        {
            PositionId = position.Id, OrganizationUnitId = unit.Id, PersonId = personId,
            StartDate = start, IsPrimary = true
        });
        await db.SaveChangesAsync();
        var membership = await db.CommitteeMemberships.SingleAsync();
        var assignment = await db.PositionAssignments.SingleAsync();
        membership.EndDate = end;
        membership.IsActive = false;
        assignment.EndDate = end;
        assignment.IsActive = false;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var savedMember = await db.CommitteeMemberships.SingleAsync();
        var savedAssignment = await db.PositionAssignments.SingleAsync();
        Assert.Equal(personId, savedMember.PersonId);
        Assert.Equal(committee.Id, savedMember.CommitteeId);
        Assert.Equal(end, savedMember.EndDate);
        Assert.False(savedMember.IsActive);
        Assert.Equal(unit.Id, savedAssignment.OrganizationUnitId);
        Assert.Equal(position.Id, savedAssignment.PositionId);
        Assert.Equal(end, savedAssignment.EndDate);
        Assert.True(savedAssignment.IsPrimary);
        Assert.False(savedAssignment.IsActive);
    }
}
