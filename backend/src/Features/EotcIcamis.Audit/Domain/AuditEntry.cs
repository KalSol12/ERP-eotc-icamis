using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Audit.Domain;

/// <summary>
/// An append-only audit record (Blueprint sections 5.2 and 9.4): actor, timestamp, action, entity,
/// and old and new values, with a link to the workflow instance when the change came from one.
/// Financial records, audit entries and register entries are never hard-deleted (section 9.5).
/// </summary>
public class AuditEntry : TenantEntity
{
    /// <summary>Verb, for example Created, Updated, Deactivated or Login.</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Logical entity name, for example OrganizationUnit.</summary>
    public string EntityName { get; set; } = string.Empty;

    /// <summary>Identifier of the affected record, as text so non-GUID keys also work.</summary>
    public string EntityId { get; set; } = string.Empty;

    public Guid? ActorUserId { get; set; }

    public string? ActorUserName { get; set; }

    public string? IpAddress { get; set; }

    /// <summary>Serialized prior values. Null for a creation.</summary>
    public string? OldValues { get; set; }

    /// <summary>Serialized new values. Null for a deletion or deactivation.</summary>
    public string? NewValues { get; set; }

    public Guid? WorkflowInstanceId { get; set; }

    public DateTimeOffset OccurredAtUtc { get; set; }
}
