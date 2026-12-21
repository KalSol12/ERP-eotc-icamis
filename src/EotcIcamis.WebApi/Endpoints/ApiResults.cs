using EotcIcamis.Core.Primitives;
using Microsoft.AspNetCore.Http;

namespace EotcIcamis.WebApi.Endpoints;

/// <summary>
/// Maps <see cref="Result"/> onto HTTP responses so that services stay free of ASP.NET Core types.
/// A failed result becomes a ProblemDetails response whose title is the stable error code.
/// </summary>
internal static class ApiResults
{
    public static IResult FromResult(Result result) =>
        result.IsSuccess ? Results.NoContent() : Problem(result.Error);

    public static IResult FromResult<T>(Result<T> result, Func<T, IResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value!) : Problem(result.Error);

    private static IResult Problem(Error? error)
    {
        var current = error ?? Error.Unexpected();
        var status = current.Code switch
        {
            "not_found" => StatusCodes.Status404NotFound,
            "unauthorized" => StatusCodes.Status401Unauthorized,
            "forbidden" => StatusCodes.Status403Forbidden,
            "conflict" => StatusCodes.Status409Conflict,
            "unexpected" => StatusCodes.Status500InternalServerError,
            _ => StatusCodes.Status400BadRequest,
        };

        return Results.Problem(title: current.Code, detail: current.Message, statusCode: status);
    }
}
