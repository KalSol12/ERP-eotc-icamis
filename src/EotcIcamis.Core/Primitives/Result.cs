namespace EotcIcamis.Core.Primitives;

/// <summary>
/// A failure with a stable machine-readable code and a human-readable message.
/// </summary>
public readonly record struct Error(string Code, string Message)
{
    public static Error NotFound(string what) => new("not_found", $"{what} was not found.");

    public static Error Conflict(string message) => new("conflict", message);

    public static Error Validation(string message) => new("validation", message);

    public static Error Forbidden(string message) => new("forbidden", message);
}

/// <summary>
/// Explicit success/failure result. Services return this rather than throwing for expected
/// outcomes, so that authorization and validation failures map cleanly onto HTTP status codes.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, Error? error)
    {
        if (isSuccess && error is not null)
        {
            throw new InvalidOperationException("A successful result cannot carry an error.");
        }

        if (!isSuccess && error is null)
        {
            throw new InvalidOperationException("A failed result must carry an error.");
        }

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public Error? Error { get; }

    public static Result Success() => new(true, null);

    public static Result Failure(Error error) => new(false, error);

    public static Result<T> Success<T>(T value) => new(value, true, null);

    public static Result<T> Failure<T>(Error error) => new(default, false, error);
}

/// <inheritdoc />
public sealed class Result<T> : Result
{
    internal Result(T? value, bool isSuccess, Error? error)
        : base(isSuccess, error)
    {
        Value = value;
    }

    public T? Value { get; }

    public T ValueOrThrow() => IsSuccess
        ? Value!
        : throw new InvalidOperationException($"The result is a failure: {Error?.Code}.");
}
