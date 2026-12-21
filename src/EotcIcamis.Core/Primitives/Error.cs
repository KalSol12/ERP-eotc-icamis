namespace EotcIcamis.Core.Primitives;

/// <summary>
/// A failure with a stable machine-readable code and a human-readable message. The code is the
/// contract the API layer maps onto an HTTP status; the message is for the caller.
/// </summary>
public readonly record struct Error(string Code, string Message)
{
    public static Error NotFound(string what) => new("not_found", $"{what} was not found.");

    public static Error Conflict(string message) => new("conflict", message);

    public static Error Validation(string message) => new("validation", message);

    public static Error Unauthorized(string message = "Authentication is required.") =>
        new("unauthorized", message);

    public static Error Forbidden(
        string message = "You do not have permission to perform this operation.") =>
        new("forbidden", message);

    public static Error Unexpected(string message = "An unexpected error occurred.") =>
        new("unexpected", message);
}
