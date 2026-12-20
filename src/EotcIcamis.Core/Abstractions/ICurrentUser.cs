namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// The authenticated caller for the current request.
/// ChurchId is the church boundary of the active request (Blueprint section 5.1). It is carried
/// explicitly rather than inferred from the user's home church, so that a user who belongs to
/// more than one church operates on one church at a time.
/// </summary>
public interface ICurrentUser
{
    Guid? UserId { get; }

    Guid? ChurchId { get; }

    string? UserName { get; }

    bool IsAuthenticated { get; }
}

/// <summary>Abstracts the clock so that audit timestamps are testable.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

/// <inheritdoc />
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

/// <summary>
/// Commits pending changes. Exposed so that application services do not depend on EF Core.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
