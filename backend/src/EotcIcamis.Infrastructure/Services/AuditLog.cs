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
    // Mirror the column lengths declared in AuditEntryConfiguration, so an over-long value fails
    // here with a clear message instead of as a database truncation error.
    private const int MaxActionLength = 100;
    private const int MaxEntityNameLength = 200;
    private const int MaxEntityIdLength = 100;
    private const int MaxActorUserNameLength = 256;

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
        ArgumentNullException.ThrowIfNull(record);
        Require(record.Action, nameof(record.Action));
        Require(record.EntityName, nameof(record.EntityName));
        Require(record.EntityId, nameof(record.EntityId));

        RequireWithin(record.Action, nameof(record.Action), MaxActionLength);
        RequireWithin(record.EntityName, nameof(record.EntityName), MaxEntityNameLength);
        RequireWithin(record.EntityId, nameof(record.EntityId), MaxEntityIdLength);
        if (record.ActorUserName is { } actorUserName)
        {
            RequireWithin(actorUserName, nameof(record.ActorUserName), MaxActorUserNameLength);
        }

        // An authenticated caller may only write audit for the church it is operating in; otherwise
        // one church's user could file records under another church's id. Pre-login events (sign-in
        // and sign-out) run with no ambient church and carry an explicit, already-validated ChurchId.
        if (_currentUser.ChurchId is { } ambientChurchId
            && record.ChurchId is { } explicitChurchId
            && explicitChurchId != ambientChurchId)
        {
            throw new InvalidOperationException(
                "An audit record cannot be written for a church other than the caller's own.");
        }

        // Never fall back to Guid.Empty: an entry that cannot be tied to a church is a bug, not a
        // system event. Callers record out-of-band events with an explicit ChurchId.
        var churchId = record.ChurchId
            ?? _currentUser.ChurchId
            ?? throw new InvalidOperationException(
                "An audit record requires a church id: pass ChurchId or write inside an authenticated church context.");

        _db.AuditEntries.Add(new AuditEntry
        {
            ChurchId = churchId,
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

    private static void Require(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"An audit record requires a non-empty {name}.", name);
        }
    }

    private static void RequireWithin(string value, string name, int maxLength)
    {
        if (value.Length > maxLength)
        {
            throw new ArgumentException(
                $"An audit record {name} cannot exceed {maxLength} characters.", name);
        }
    }
}
