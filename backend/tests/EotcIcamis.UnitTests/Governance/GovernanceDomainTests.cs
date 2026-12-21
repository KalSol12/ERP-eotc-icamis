using EotcIcamis.Governance.Domain;

namespace EotcIcamis.UnitTests.Governance;

public class GovernanceDomainTests
{
    [Fact]
    public void Policy_CanBeCreated()
    {
        var policy = new Policy
        {
            ChurchId = Guid.NewGuid(),
            Code = "POL-001",
            Title = "Test Policy",
            Status = PolicyStatus.Draft,
            Version = 1,
        };

        Assert.Equal("POL-001", policy.Code);
        Assert.Equal("Test Policy", policy.Title);
        Assert.Equal(PolicyStatus.Draft, policy.Status);
        Assert.Equal(1, policy.Version);
    }

    [Fact]
    public void BoardMeeting_CanBeCreated()
    {
        var meeting = new BoardMeeting
        {
            ChurchId = Guid.NewGuid(),
            Code = "MTG-001",
            Title = "Test Meeting",
            MeetingDate = new DateOnly(2026, 1, 15),
            Status = MeetingStatus.Scheduled,
        };

        Assert.Equal("MTG-001", meeting.Code);
        Assert.Equal("Test Meeting", meeting.Title);
        Assert.Equal(new DateOnly(2026, 1, 15), meeting.MeetingDate);
        Assert.Equal(MeetingStatus.Scheduled, meeting.Status);
    }

    [Fact]
    public void MeetingDecision_CanBeCreated()
    {
        var decision = new MeetingDecision
        {
            ChurchId = Guid.NewGuid(),
            Code = "DEC-001",
            Title = "Test Decision",
            BoardMeetingId = Guid.NewGuid(),
            Sequence = 1,
            DecisionText = "Approve the proposal",
            VotingResult = VotingResult.Unanimous,
            VotesInFavor = 5,
            VotesAgainst = 0,
        };

        Assert.Equal("DEC-001", decision.Code);
        Assert.Equal("Test Decision", decision.Title);
        Assert.Equal(1, decision.Sequence);
        Assert.Equal("Approve the proposal", decision.DecisionText);
        Assert.Equal(VotingResult.Unanimous, decision.VotingResult);
        Assert.Equal(5, decision.VotesInFavor);
    }

    [Fact]
    public void ComplianceRecord_CanBeCreated()
    {
        var compliance = new ComplianceRecord
        {
            ChurchId = Guid.NewGuid(),
            Code = "CMP-001",
            Title = "Test Compliance",
            Requirement = "Annual audit",
            Status = ComplianceStatus.NotStarted,
            DueDate = new DateOnly(2026, 12, 31),
        };

        Assert.Equal("CMP-001", compliance.Code);
        Assert.Equal("Test Compliance", compliance.Title);
        Assert.Equal("Annual audit", compliance.Requirement);
        Assert.Equal(ComplianceStatus.NotStarted, compliance.Status);
        Assert.Equal(new DateOnly(2026, 12, 31), compliance.DueDate);
    }
}
