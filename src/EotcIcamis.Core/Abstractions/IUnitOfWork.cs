namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// The unit of work for a single request (Blueprint sections 9.4, 9.5 and 10.1). One physical
/// connection and one transaction span every module context and the audit context, so a business
/// change and the audit entry that describes it commit together or not at all — a financial change
/// can never be committed without its audit trail.
/// </summary>
/// <remarks>
/// The interface stays persistence-ignorant: it exposes only transaction semantics. The connection
/// and the underlying transaction are an implementation detail of the infrastructure layer, which is
/// where the module contexts bind to them.
/// </remarks>
public interface IUnitOfWork
{
    /// <summary>True once a transaction has been started for this request.</summary>
    bool HasTransaction { get; }

    /// <summary>Opens the shared connection and starts the transaction if it has not begun yet.</summary>
    Task BeginAsync(CancellationToken cancellationToken = default);

    /// <summary>Commits the transaction. A no-op when no transaction has been started.</summary>
    Task CommitAsync(CancellationToken cancellationToken = default);

    /// <summary>Rolls the transaction back. A no-op when no transaction has been started or it is done.</summary>
    Task RollbackAsync(CancellationToken cancellationToken = default);
}
