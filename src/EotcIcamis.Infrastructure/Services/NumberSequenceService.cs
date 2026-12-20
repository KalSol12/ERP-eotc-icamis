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
/// the same number and a rolled-back transaction does not consume one.
/// </summary>
public sealed class NumberSequenceService : INumberSequenceService
{
    private readonly PlatformDbContext _db;
    private readonly IClock _clock;

    public NumberSequenceService(PlatformDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<string> NextAsync(Guid churchId, string documentType, CancellationToken cancellationToken = default)
    {
        var fiscalYear = await ResolveFiscalYearAsync(churchId, cancellationToken);

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var sequence = await _db.NumberSequences
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.ChurchId == churchId && x.DocumentType == documentType && x.FiscalYear == fiscalYear,
                cancellationToken);

        if (sequence is null)
        {
            sequence = new NumberSequence
            {
                ChurchId = churchId,
                DocumentType = documentType,
                FiscalYear = fiscalYear,
                Prefix = DefaultPrefix(documentType),
                Padding = 4,
                NextValue = 1,
            };

            _db.NumberSequences.Add(sequence);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var value = await IncrementAndReturnAsync(churchId, documentType, fiscalYear, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return sequence.Format(value);
    }

    public async Task<string?> PeekAsync(Guid churchId, string documentType, CancellationToken cancellationToken = default)
    {
        var fiscalYear = await ResolveFiscalYearAsync(churchId, cancellationToken);

        var sequence = await _db.NumberSequences
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.ChurchId == churchId && x.DocumentType == documentType && x.FiscalYear == fiscalYear,
                cancellationToken);

        return sequence?.Format(sequence.NextValue);
    }

    public async Task ConfigureAsync(
        Guid churchId,
        string documentType,
        string prefix,
        int padding,
        int startValue = 1,
        CancellationToken cancellationToken = default)
    {
        if (padding < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(padding), "Padding must be at least 1.");
        }

        var fiscalYear = await ResolveFiscalYearAsync(churchId, cancellationToken);

        var sequence = await _db.NumberSequences
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.ChurchId == churchId && x.DocumentType == documentType && x.FiscalYear == fiscalYear,
                cancellationToken);

        if (sequence is null)
        {
            _db.NumberSequences.Add(new NumberSequence
            {
                ChurchId = churchId,
                DocumentType = documentType,
                FiscalYear = fiscalYear,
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

    private async Task<string> ResolveFiscalYearAsync(Guid churchId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);

        var period = await _db.FiscalPeriods
            .IgnoreQueryFilters()
            .Where(period => period.ChurchId == churchId
                             && period.StartDate <= today
                             && period.EndDate >= today
                             && (period.State == FiscalPeriodState.Open || period.State == FiscalPeriodState.Closing))
            .OrderByDescending(period => period.StartDate)
            .FirstOrDefaultAsync(cancellationToken);

        // Falls back to the Gregorian year until the Ethiopian fiscal calendar lands with the
        // localization workstream (Blueprint section 8).
        return period?.FiscalYear ?? _clock.UtcNow.Year.ToString();
    }

    private async Task<long> IncrementAndReturnAsync(
        Guid churchId,
        string documentType,
        string fiscalYear,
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
            "WHERE \"ChurchId\" = @churchId AND \"DocumentType\" = @documentType AND \"FiscalYear\" = @fiscalYear " +
            "RETURNING \"NextValue\" - 1";

        AddParameter(command, "@churchId", churchId);
        AddParameter(command, "@documentType", documentType);
        AddParameter(command, "@fiscalYear", fiscalYear);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result is DBNull)
        {
            throw new InvalidOperationException(
                $"Number sequence for '{documentType}' in fiscal year '{fiscalYear}' was not found.");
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

    private static string DefaultPrefix(string documentType)
    {
        var letters = new string(documentType.Where(char.IsLetterOrDigit).Take(3).ToArray());
        return letters.Length == 0 ? "DOC-" : letters.ToUpperInvariant() + "-";
    }
}
