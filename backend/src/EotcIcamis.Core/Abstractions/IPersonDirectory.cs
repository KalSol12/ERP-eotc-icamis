namespace EotcIcamis.Core.Abstractions;

/// <summary>Read-only access to person references owned by Identity.</summary>
public interface IPersonDirectory
{
    Task<bool> PersonExistsAsync(Guid personId, CancellationToken cancellationToken = default);
}
