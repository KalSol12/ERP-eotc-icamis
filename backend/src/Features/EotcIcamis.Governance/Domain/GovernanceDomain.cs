using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Governance.Domain;

/// <summary>
/// Status of a policy document (Blueprint section 3).
/// </summary>
public enum PolicyStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Superseded = 3,
    Archived = 4,
}

/// <summary>
/// A policy document with versioning, effective dates, and approval status (Blueprint section 3).
/// Policies are the foundation of church governance and guide operational decisions.
/// </summary>
public class Policy : TenantEntity
{
    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? TitleAm { get; set; }

    public string? Description { get; set; }

    /// <summary>The version number of this policy document.</summary>
    public int Version { get; set; } = 1;

    /// <summary>When this version of the policy becomes effective.</summary>
    public DateOnly? EffectiveDate { get; set; }

    /// <summary>When this version of the policy expires or is superseded.</summary>
    public DateOnly? ExpiryDate { get; set; }

    public PolicyStatus Status { get; set; } = PolicyStatus.Draft;

    /// <summary>The previous version this policy supersedes, if any.</summary>
    public Guid? SupersedesPolicyId { get; set; }

    /// <summary>The user who approved this policy.</summary>
    public Guid? ApprovedByUserId { get; set; }

    /// <summary>When the policy was approved.</summary>
    public DateTimeOffset? ApprovedAtUtc { get; set; }

    /// <summary>Additional notes or rationale for the policy.</summary>
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Status of a board meeting (Blueprint section 3).
/// </summary>
public enum MeetingStatus
{
    Scheduled = 0,
    InProgress = 1,
    Completed = 2,
    Cancelled = 3,
}

/// <summary>
/// A board or council meeting record with date, location, attendees, and agenda (Blueprint section 3).
/// Meetings are where key governance decisions are made and recorded.
/// </summary>
public class BoardMeeting : TenantEntity
{
    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? TitleAm { get; set; }

    public DateOnly MeetingDate { get; set; }

    /// <summary>Start time of the meeting.</summary>
    public TimeOnly? StartTime { get; set; }

    /// <summary>End time of the meeting.</summary>
    public TimeOnly? EndTime { get; set; }

    public string? Location { get; set; }

    public string? LocationAm { get; set; }

    public MeetingStatus Status { get; set; } = MeetingStatus.Scheduled;

    /// <summary>The organization unit this meeting belongs to, if applicable.</summary>
    public Guid? OrganizationUnitId { get; set; }

    /// <summary>The committee this meeting belongs to, if applicable.</summary>
    public Guid? CommitteeId { get; set; }

    /// <summary>The person who called the meeting.</summary>
    public Guid? CalledByPersonId { get; set; }

    /// <summary>Meeting agenda or description.</summary>
    public string? Agenda { get; set; }

    /// <summary>Meeting minutes summary.</summary>
    public string? Minutes { get; set; }

    /// <summary>Number of attendees.</summary>
    public int AttendeeCount { get; set; }

    /// <summary>Number of decisions made at this meeting.</summary>
    public int DecisionCount { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Voting result for a meeting decision (Blueprint section 3).
/// </summary>
public enum VotingResult
{
    Unanimous = 0,
    Majority = 1,
    Consensus = 2,
    Tie = 3,
}

/// <summary>
/// A decision or resolution from a board meeting with voting results (Blueprint section 3).
/// Decisions are the formal outcomes of governance meetings and drive operational actions.
/// </summary>
public class MeetingDecision : TenantEntity
{
    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? TitleAm { get; set; }

    public Guid BoardMeetingId { get; set; }

    /// <summary>The sequence number of this decision within the meeting.</summary>
    public int Sequence { get; set; }

    public string? Description { get; set; }

    /// <summary>Full text of the decision or resolution.</summary>
    public string DecisionText { get; set; } = string.Empty;

    /// <summary>The voting result for this decision.</summary>
    public VotingResult VotingResult { get; set; }

    /// <summary>Number of votes in favor.</summary>
    public int VotesInFavor { get; set; }

    /// <summary>Number of votes against.</summary>
    public int VotesAgainst { get; set; }

    /// <summary>Number of abstentions.</summary>
    public int Abstentions { get; set; }

    /// <summary>The person who proposed this decision.</summary>
    public Guid? ProposedByPersonId { get; set; }

    /// <summary>The person who seconded this decision.</summary>
    public Guid? SecondedByPersonId { get; set; }

    /// <summary>Whether this decision requires follow-up action.</summary>
    public bool RequiresAction { get; set; }

    /// <summary>Assigned person for follow-up action, if applicable.</summary>
    public Guid? ActionAssignedToPersonId { get; set; }

    /// <summary>Due date for follow-up action.</summary>
    public DateOnly? ActionDueDate { get; set; }

    /// <summary>Whether the follow-up action has been completed.</summary>
    public bool ActionCompleted { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Status of a compliance record (Blueprint section 3).
/// </summary>
public enum ComplianceStatus
{
    NotStarted = 0,
    InProgress = 1,
    Compliant = 2,
    NonCompliant = 3,
    Waived = 4,
}

/// <summary>
/// Compliance tracking with audit evidence, due dates, and status (Blueprint section 3).
/// Compliance records ensure the church meets regulatory and internal governance requirements.
/// </summary>
public class ComplianceRecord : TenantEntity
{
    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? TitleAm { get; set; }

    /// <summary>The compliance requirement or regulation this record tracks.</summary>
    public string Requirement { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>The policy or regulation this compliance record references.</summary>
    public Guid? PolicyId { get; set; }

    /// <summary>The organization unit this compliance applies to, if specific.</summary>
    public Guid? OrganizationUnitId { get; set; }

    public ComplianceStatus Status { get; set; } = ComplianceStatus.NotStarted;

    /// <summary>The due date for compliance.</summary>
    public DateOnly DueDate { get; set; }

    /// <summary>The actual date compliance was achieved.</summary>
    public DateOnly? CompliedDate { get; set; }

    /// <summary>The person responsible for ensuring compliance.</summary>
    public Guid? ResponsiblePersonId { get; set; }

    /// <summary>The person who verified compliance.</summary>
    public Guid? VerifiedByPersonId { get; set; }

    /// <summary>When compliance was verified.</summary>
    public DateTimeOffset? VerifiedAtUtc { get; set; }

    /// <summary>Evidence or documentation supporting compliance.</summary>
    public string? Evidence { get; set; }

    /// <summary>Notes on non-compliance or remediation steps.</summary>
    public string? Notes { get; set; }

    /// <summary>Frequency of recurring compliance checks (e.g., Annually, Quarterly).</summary>
    public string? RecurrenceFrequency { get; set; }

    /// <summary>Next due date for recurring compliance.</summary>
    public DateOnly? NextDueDate { get; set; }

    public bool IsActive { get; set; } = true;
}

public enum CorrespondenceDirection
{
    Incoming = 0,
    Outgoing = 1,
}

public enum CorrespondenceStatus
{
    Draft = 0,
    Received = 1,
    Sent = 2,
    Archived = 3,
}

/// <summary>A registered item of incoming or outgoing church correspondence.</summary>
public class Correspondence : TenantEntity
{
    public string ReferenceNumber { get; set; } = string.Empty;

    public CorrespondenceDirection Direction { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string? Sender { get; set; }

    public string? Recipient { get; set; }

    public DateOnly CorrespondenceDate { get; set; }

    public CorrespondenceStatus Status { get; set; } = CorrespondenceStatus.Received;

    public Guid? OrganizationUnitId { get; set; }

    public Guid? AssignedToPersonId { get; set; }

    public string? Summary { get; set; }

    public string? DocumentReference { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Metadata for a governance record. Document content remains in the configured document store;
/// this entity keeps its church-scoped catalogue and storage reference.
/// </summary>
public class GovernanceRecord : TenantEntity
{
    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string RecordType { get; set; } = string.Empty;

    public DateOnly RecordDate { get; set; }

    public Guid? OrganizationUnitId { get; set; }

    public string? Description { get; set; }

    public string? StorageReference { get; set; }

    public DateOnly? RetentionUntilDate { get; set; }

    public bool IsRestricted { get; set; }

    public bool IsActive { get; set; } = true;
}
