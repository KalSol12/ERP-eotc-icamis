namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// Gap-free document numbering (Blueprint section 13.1). Numbers are generated server-side inside
/// the transaction of the record they belong to, per church, per document type, per fiscal period.
/// The fiscal period is an explicit argument so that numbering never continues across periods.
/// </summary>
public interface INumberSequenceService
{
    /// <summary>Reserves and returns the next number for the period, incrementing the sequence.</summary>
    Task<string> NextAsync(
        Guid churchId,
        string documentType,
        Guid fiscalPeriodId,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the next number without consuming it, for display only.</summary>
    Task<string?> PeekAsync(
        Guid churchId,
        string documentType,
        Guid fiscalPeriodId,
        CancellationToken cancellationToken = default);

    /// <summary>Creates or updates the definition of a sequence for the period.</summary>
    Task ConfigureAsync(
        Guid churchId,
        string documentType,
        Guid fiscalPeriodId,
        string prefix,
        int padding,
        int startValue = 1,
        CancellationToken cancellationToken = default);
}
