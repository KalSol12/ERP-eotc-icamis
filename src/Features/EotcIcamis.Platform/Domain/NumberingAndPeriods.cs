using EotcIcamis.Core.Primitives;

namespace EotcIcamis.Platform.Domain;

/// <summary>
/// Gap-free numbering per church, per document type, per fiscal period (Blueprint section 13.1).
/// The counter lives in a table rather than in a database identity column, because identity columns
/// produce gaps on rollback and cannot be relied on for financial documents.
/// </summary>
public class NumberSequence : TenantEntity
{
    public string DocumentType { get; set; } = string.Empty;

    /// <summary>
    /// Fiscal period key the sequence resets on, for example "2026/27". Held as text so that the
    /// Ethiopian fiscal year (which begins on Hamle 1) can be represented without a date.
    /// </summary>
    public string FiscalYear { get; set; } = string.Empty;

    public string Prefix { get; set; } = string.Empty;

    /// <summary>The number that will be issued next. Incremented inside the record's transaction.</summary>
    public long NextValue { get; set; } = 1;

    /// <summary>Zero-padding width of the numeric part.</summary>
    public int Padding { get; set; } = 4;

    /// <summary>Optimistic concurrency guard, so two callers cannot reserve the same number.</summary>
    public uint RowVersion { get; set; }

    public string Format(long value) => $"{Prefix}{value.ToString().PadLeft(Padding, '0')}";
}

/// <summary>States of a fiscal period (Blueprint section 13.2).</summary>
public enum FiscalPeriodState
{
    Open = 0,
    Closing = 1,
    Locked = 2,
    Closed = 3,
}

/// <summary>
/// A fiscal period with an open, closing, locked or closed state (Blueprint sections 9.4 and 13.2).
/// No posting is permitted into a Locked or Closed period, and reopening is an explicit,
/// permission-gated and fully audited action.
/// </summary>
public class FiscalPeriod : TenantEntity
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Fiscal year key, for example "2026/27".</summary>
    public string FiscalYear { get; set; } = string.Empty;

    /// <summary>Gregorian start date. The Ethiopian fiscal year begins on Hamle 1.</summary>
    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public FiscalPeriodState State { get; set; } = FiscalPeriodState.Open;

    public DateTimeOffset? ClosedAtUtc { get; set; }

    public Guid? ClosedByUserId { get; set; }

    public bool IsOpenForPosting => State is FiscalPeriodState.Open or FiscalPeriodState.Closing;
}
