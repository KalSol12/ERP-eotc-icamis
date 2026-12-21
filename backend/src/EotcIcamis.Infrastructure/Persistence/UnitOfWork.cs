using System.Data;
using System.Data.Common;
using EotcIcamis.Core.Abstractions;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace EotcIcamis.Infrastructure.Persistence;

/// <summary>
/// The request's unit of work: one physical PostgreSQL connection and one transaction that every
/// module context and the audit context enlist in (Blueprint sections 9.5 and 10.1).
/// </summary>
/// <remarks>
/// The module schemas stay separate — each context owns its own schema and migration chain — but they
/// share this connection and transaction, so a business change and its audit entry commit or roll
/// back together. The connection is opened here rather than by EF Core, which is what lets several
/// contexts use it without one context closing it out from under another.
/// </remarks>
public sealed class UnitOfWork : IUnitOfWork, IAsyncDisposable
{
    private readonly string _connectionString;

    private NpgsqlConnection? _connection;
    private DbTransaction? _transaction;
    private bool _completed;

    public UnitOfWork(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");
    }

    /// <summary>The shared connection every module context binds to.</summary>
    public DbConnection Connection => _connection ??= new NpgsqlConnection(_connectionString);

    /// <summary>The ambient transaction, or <c>null</c> when none has been started.</summary>
    public DbTransaction? Transaction => _transaction;

    public bool HasTransaction => _transaction is not null;

    public async Task BeginAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is not null)
        {
            return;
        }

        if (Connection.State != ConnectionState.Open)
        {
            await Connection.OpenAsync(cancellationToken);
        }

        _transaction = await Connection.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null || _completed)
        {
            return;
        }

        await _transaction.CommitAsync(cancellationToken);
        _completed = true;
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null || _completed)
        {
            return;
        }

        await _transaction.RollbackAsync(cancellationToken);
        _completed = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            if (!_completed)
            {
                try
                {
                    await _transaction.RollbackAsync();
                }
                catch
                {
                    // The request is already ending; a rollback failure must not mask its outcome.
                }
            }

            await _transaction.DisposeAsync();
            _transaction = null;
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
    }
}
