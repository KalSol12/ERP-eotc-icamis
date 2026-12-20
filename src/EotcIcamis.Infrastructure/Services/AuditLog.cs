using EotcIcamis.Audit.Domain;
using EotcIcamis.Core.Abstractions;
using EotcIcamis.Infrastructure.Persistence;

namespace EotcIcamis.Infrastructure.Services;

/// <summary>
/// Appends audit entries. The log is append-only: entries are written and never updated or deleted
/// (Blueprint sections 5.2 and 9.5).
/// </summary>
public sealed class AuditLog : IAuditLog
{
    private readonly AuditDbContext _db;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public AuditLog(AuditDbContext db, IClock clock, ICurrentUser currentUser)
    {
        _db = db;
        _clock = clock;
        _currentUser = currentUser;
    }

    public async Task WriteAsync(AuditRecord record, CancellationToken cancellationToken = default)
    {
        _db.AuditEntries.Add(new AuditEntry
        {
            ChurchId = record.ChurchId ?? _currentUser.ChurchId ?? Guid.Empty,
            Action = record.Action,
            EntityName = record.EntityName,
            EntityId = record.EntityId,
            ActorUserId = record.ActorUserId ?? _currentUser.UserId,
            ActorUserName = record.ActorUserName ?? _currentUser.UserName,
            OldValues = record.OldValues,
            NewValues = record.NewValues,
            WorkflowInstanceId = record.WorkflowInstanceId,
            OccurredAtUtc = record.TimestampUtc ?? _clock.UtcNow,
        });

        await _db.SaveChangesAsync(cancellationToken);
    }
}
