namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// Gap-free document numbering (Blueprint section 13.1). Numbers are generated server-side inside
/// the transaction of the record they belong to, per church, per document type, per fiscal period.
/// </summary>
public interface INumberSequenceService
{
    /// <summary>Reserves and returns the next number, incrementing the sequence.</summary>
    Task<string> NextAsync(Guid churchId, string documentType, CancellationToken cancellationToken = default);

    /// <summary>Returns the next number without consuming it, for display only.</summary>
    Task<string?> PeekAsync(Guid churchId, string documentType, CancellationToken cancellationToken = default);

    /// <summary>Creates or updates the definition of a sequence.</summary>
    Task ConfigureAsync(
        Guid churchId,
        string documentType,
        string prefix,
        int padding,
        int startValue = 1,
        CancellationToken cancellationToken = default);
}
