namespace EotcIcamis.Core.Primitives;

/// <summary>
/// Explicit success/failure result. Services return this rather than throwing for expected
/// outcomes, so that authorization and validation failures map cleanly onto HTTP status codes.
/// A result is always exactly one of the two: a success carries no error, a failure carries one.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, Error? error)
    {
        if (isSuccess && error is not null)
        {
            throw new InvalidOperationException("A successful result cannot contain an error.");
        }

        if (!isSuccess && error is null)
        {
            throw new InvalidOperationException("A failed result must contain an error.");
        }

        if (error is { } value
            && (string.IsNullOrWhiteSpace(value.Code) || string.IsNullOrWhiteSpace(value.Message)))
        {
            throw new ArgumentException("An error must have a valid code and message.", nameof(error));
        }

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public Error? Error { get; }

    /// <summary>Creates a successful result that carries no value.</summary>
    public static Result Success() => new(true, null);

    /// <summary>Creates a failed result that carries the given error.</summary>
    public static Result Failure(Error error) => new(false, error);

    /// <summary>
    /// Creates a successful result carrying <paramref name="value"/>. A successful result never
    /// wraps a null value, so a null is rejected here rather than surfacing later at the call site.
    /// </summary>
    public static Result<T> Success<T>(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Result<T>(value, true, null);
    }

    /// <summary>Creates a failed result of the given payload type.</summary>
    public static Result<T> Failure<T>(Error error) => new(default, false, error);
}

/// <inheritdoc />
public sealed class Result<T> : Result
{
    internal Result(T? value, bool isSuccess, Error? error)
        : base(isSuccess, error)
    {
        if (isSuccess && value is null)
        {
            throw new ArgumentNullException(nameof(value), "A successful result must contain a value.");
        }

        // Value types always hold a value (their default), so a non-null payload on a failure is
        // only meaningful — and only a bug — for reference types.
        if (!isSuccess && !typeof(T).IsValueType && value is not null)
        {
            throw new ArgumentException("A failed result cannot contain a value.", nameof(value));
        }

        Value = value;
    }

    /// <summary>The payload, meaningful only when the operation succeeded.</summary>
    public T? Value { get; }

    /// <summary>Returns the payload, or throws when the operation failed.</summary>
    public T ValueOrThrow() => IsSuccess
        ? Value!
        : throw new InvalidOperationException($"The result is a failure: {Error?.Code}.");
}
