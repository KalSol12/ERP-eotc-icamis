namespace EotcIcamis.Core.Abstractions;

/// <summary>An audit record to be appended (Blueprint sections 5.2 and 9.4).</summary>
public sealed record AuditRecord(
    string Action,
    string EntityName,
    string EntityId,
    Guid? ChurchId,
    Guid? ActorUserId,
    string? ActorUserName,
    string? OldValues,
    string? NewValues,
    Guid? WorkflowInstanceId = null,
    DateTimeOffset? TimestampUtc = null);

/// <summary>
/// The audit module's write API. Append-only: audit entries are never updated or deleted
/// (Blueprint section 9.5).
/// </summary>
public interface IAuditLog
{
    Task WriteAsync(AuditRecord record, CancellationToken cancellationToken = default);
}
