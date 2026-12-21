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
    private readonly PlatformDbContext _db;
    private readonly UnitOfWork _unitOfWork;

    public NumberSequenceService(PlatformDbContext db, UnitOfWork unitOfWork)
    {
        _db = db;
        _unitOfWork = unitOfWork;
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
            var sequence = await _db.NumberSequences
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(
                    x => x.ChurchId == churchId && x.DocumentType == documentType && x.FiscalPeriodId == fiscalPeriodId,
                    cancellationToken);

            if (sequence is null)
            {
                sequence = new NumberSequence
                {
                    ChurchId = churchId,
                    DocumentType = documentType,
                    FiscalPeriodId = fiscalPeriodId,
                    Prefix = DefaultPrefix(documentType),
                    Padding = 4,
                    NextValue = 1,
                };

                _db.NumberSequences.Add(sequence);
                await _db.SaveChangesAsync(cancellationToken);
            }

            var value = await IncrementAndReturnAsync(churchId, documentType, fiscalPeriodId, cancellationToken);

            if (ownsTransaction)
            {
                await _unitOfWork.CommitAsync(cancellationToken);
            }

            return sequence.Format(value);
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
        await ResolvePeriodAsync(churchId, fiscalPeriodId, cancellationToken);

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
        if (padding < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(padding), "Padding must be at least 1.");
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

    private static string DefaultPrefix(string documentType)
    {
        var letters = new string(documentType.Where(char.IsLetterOrDigit).Take(3).ToArray());
        return letters.Length == 0 ? "DOC-" : letters.ToUpperInvariant() + "-";
    }
}
