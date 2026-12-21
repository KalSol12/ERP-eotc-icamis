using System.Data;
using System.Data.Common;
using EotcIcamis.Core.Abstractions;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Platform.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EotcIcamis.Infrastructure.Services;

/// <summary>
/// Gap-free document numbering (Blueprint section 13.1). The counter is advanced with a single
/// atomic <c>UPDATE … RETURNING</c> inside a transaction, so two concurrent callers cannot reserve
/// the same number and a rolled-back transaction does not consume one. The sequence is keyed by
/// church, document type and fiscal period, so numbering never continues across periods.
/// </summary>
public sealed class NumberSequenceService : INumberSequenceService
{
    /// <summary>Mirrors the column length configured for <c>NumberSequence.DocumentType</c>.</summary>
    private const int MaxDocumentTypeLength = 100;

    /// <summary>Mirrors the column length configured for <c>NumberSequence.Prefix</c>.</summary>
    private const int MaxPrefixLength = 50;

    /// <summary>The number a sequence issues first, before any caller has reserved one.</summary>
    private const int DefaultStartValue = 1;

    /// <summary>Zero-padding width of the numeric part when a sequence is created implicitly.</summary>
    private const int DefaultPadding = 4;

    private readonly PlatformDbContext _db;
    private readonly UnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public NumberSequenceService(PlatformDbContext db, UnitOfWork unitOfWork, IClock clock)
    {
        _db = db;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<string> NextAsync(
        Guid churchId,
        string documentType,
        Guid fiscalPeriodId,
        CancellationToken cancellationToken = default)
    {
        var period = await ResolvePeriodAsync(churchId, fiscalPeriodId, cancellationToken);
        if (!period.IsOpenForPosting)
        {
            throw new InvalidOperationException(
                $"Fiscal period '{period.Name}' is {period.State} and is not open for posting.");
        }

        // Inside a request the reservation joins the caller's transaction, so the number commits with
        // the document that uses it. Outside one (for example during seeding) the service owns the
        // transaction, so a later failure never leaves a consumed number behind.
        var ownsTransaction = !_unitOfWork.HasTransaction;
        if (ownsTransaction)
        {
            await _unitOfWork.BeginAsync(cancellationToken);
        }

        EnlistPlatformContext();

        try
        {
            // The row is created here rather than by a tracked Add, because two concurrent callers can
            // both find no row and try to insert; the second insert would violate the unique index and
            // surface as an error. INSERT … ON CONFLICT DO NOTHING makes the first use idempotent, so
            // both callers then advance the same row instead of colliding.
            await EnsureSequenceRowAsync(churchId, documentType, fiscalPeriodId, cancellationToken);

            var definition = await _db.NumberSequences
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstAsync(
                    x => x.ChurchId == churchId && x.DocumentType == documentType && x.FiscalPeriodId == fiscalPeriodId,
                    cancellationToken);

            var value = await IncrementAndReturnAsync(churchId, documentType, fiscalPeriodId, cancellationToken);

            if (ownsTransaction)
            {
                await _unitOfWork.CommitAsync(cancellationToken);
            }

            return definition.Format(value);
        }
        catch
        {
            if (ownsTransaction)
            {
                await _unitOfWork.RollbackAsync(cancellationToken);
            }

            throw;
        }
    }

    public async Task<string?> PeekAsync(
        Guid churchId,
        string documentType,
        Guid fiscalPeriodId,
        CancellationToken cancellationToken = default)
    {
        var period = await ResolvePeriodAsync(churchId, fiscalPeriodId, cancellationToken);
        if (!period.IsOpenForPosting)
        {
            throw new InvalidOperationException(
                $"Fiscal period '{period.Name}' is {period.State} and is not open for posting.");
        }

        var sequence = await _db.NumberSequences
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.ChurchId == churchId && x.DocumentType == documentType && x.FiscalPeriodId == fiscalPeriodId,
                cancellationToken);

        return sequence?.Format(sequence.NextValue);
    }

    public async Task ConfigureAsync(
        Guid churchId,
        string documentType,
        Guid fiscalPeriodId,
        string prefix,
        int padding,
        int startValue = 1,
        CancellationToken cancellationToken = default)
    {
        RequireText(documentType, nameof(documentType), MaxDocumentTypeLength);
        RequireText(prefix, nameof(prefix), MaxPrefixLength);

        if (padding < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(padding), "Padding must be at least 1.");
        }

        if (startValue < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(startValue), "The start value must be at least 1.");
        }

        await ResolvePeriodAsync(churchId, fiscalPeriodId, cancellationToken);

        var sequence = await _db.NumberSequences
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.ChurchId == churchId && x.DocumentType == documentType && x.FiscalPeriodId == fiscalPeriodId,
                cancellationToken);

        if (sequence is null)
        {
            _db.NumberSequences.Add(new NumberSequence
            {
                ChurchId = churchId,
                DocumentType = documentType,
                FiscalPeriodId = fiscalPeriodId,
                Prefix = prefix,
                Padding = padding,
                NextValue = startValue,
            });
        }
        else
        {
            // The definition may be changed; the counter is never reset.
            sequence.Prefix = prefix;
            sequence.Padding = padding;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Binds the platform context to the ambient transaction before the raw <c>UPDATE … RETURNING</c>
    /// runs, so that the reservation is part of the same transaction as the document that uses it.
    /// </summary>
    private void EnlistPlatformContext()
    {
        if (_unitOfWork.Transaction is { } transaction && _db.Database.CurrentTransaction is null)
        {
            _db.Database.UseTransaction(transaction);
        }
    }

    private async Task<FiscalPeriod> ResolvePeriodAsync(
        Guid churchId,
        Guid fiscalPeriodId,
        CancellationToken cancellationToken)
    {
        var period = await _db.FiscalPeriods
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                period => period.Id == fiscalPeriodId && period.ChurchId == churchId,
                cancellationToken);

        if (period is null)
        {
            throw new InvalidOperationException(
                $"Fiscal period '{fiscalPeriodId}' was not found for church '{churchId}'.");
        }

        return period;
    }

    private async Task EnsureSequenceRowAsync(
        Guid churchId,
        string documentType,
        Guid fiscalPeriodId,
        CancellationToken cancellationToken)
    {
        var connection = _db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.Transaction = _db.Database.CurrentTransaction?.GetDbTransaction();
        command.CommandText =
            "INSERT INTO platform.number_sequences " +
            "(\"Id\", \"DocumentType\", \"FiscalPeriodId\", \"Prefix\", \"NextValue\", \"Padding\", \"RowVersion\", \"ChurchId\", \"CreatedAtUtc\") " +
            "VALUES (@id, @documentType, @fiscalPeriodId, @prefix, @nextValue, @padding, 0, @churchId, @createdAtUtc) " +
            "ON CONFLICT (\"ChurchId\", \"DocumentType\", \"FiscalPeriodId\") DO NOTHING";

        AddParameter(command, "@id", Guid.CreateVersion7());
        AddParameter(command, "@documentType", documentType);
        AddParameter(command, "@fiscalPeriodId", fiscalPeriodId);
        AddParameter(command, "@prefix", DefaultPrefix(documentType));
        AddParameter(command, "@nextValue", DefaultStartValue);
        AddParameter(command, "@padding", DefaultPadding);
        AddParameter(command, "@churchId", churchId);
        AddParameter(command, "@createdAtUtc", _clock.UtcNow);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<long> IncrementAndReturnAsync(
        Guid churchId,
        string documentType,
        Guid fiscalPeriodId,
        CancellationToken cancellationToken)
    {
        var connection = _db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.Transaction = _db.Database.CurrentTransaction?.GetDbTransaction();
        command.CommandText =
            "UPDATE platform.number_sequences " +
            "SET \"NextValue\" = \"NextValue\" + 1 " +
            "WHERE \"ChurchId\" = @churchId AND \"DocumentType\" = @documentType AND \"FiscalPeriodId\" = @fiscalPeriodId " +
            "RETURNING \"NextValue\" - 1";

        AddParameter(command, "@churchId", churchId);
        AddParameter(command, "@documentType", documentType);
        AddParameter(command, "@fiscalPeriodId", fiscalPeriodId);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result is DBNull)
        {
            throw new InvalidOperationException(
                $"Number sequence for '{documentType}' in fiscal period '{fiscalPeriodId}' was not found.");
        }

        return Convert.ToInt64(result);
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    /// <summary>Rejects a value that is empty or would not fit the configured column length.</summary>
    private static void RequireText(string value, string name, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value must not be empty.", name);
        }

        if (value.Length > maxLength)
        {
            throw new ArgumentOutOfRangeException(name, value, $"Value must be at most {maxLength} characters.");
        }
    }

    private static string DefaultPrefix(string documentType)
    {
        var letters = new string(documentType.Where(char.IsLetterOrDigit).Take(3).ToArray());
        return letters.Length == 0 ? "DOC-" : letters.ToUpperInvariant() + "-";
    }
}
