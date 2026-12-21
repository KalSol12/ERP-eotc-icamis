namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// The default clock. It has no infrastructure dependency, so it lives with its abstraction in Core.
/// </summary>
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
