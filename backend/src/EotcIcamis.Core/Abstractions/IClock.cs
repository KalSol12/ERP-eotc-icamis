namespace EotcIcamis.Core.Abstractions;

/// <summary>Abstracts the clock so that audit timestamps are testable.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
