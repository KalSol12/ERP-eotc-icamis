using EotcIcamis.Core.Abstractions;

namespace EotcIcamis.WebApi.Middleware;

/// <summary>
/// Commits the request's unit of work exactly once (Blueprint section 9.5). A write request opens a
/// single transaction that every module context and the audit context enlist in, so a business change
/// and the audit entry that describes it commit together. A successful request commits; a failed
/// request — or an unhandled exception — rolls back.
/// </summary>
public sealed class UnitOfWorkMiddleware
{
    private readonly RequestDelegate _next;

    public UnitOfWorkMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, IUnitOfWork unitOfWork)
    {
        var method = context.Request.Method;
        var isWrite = !HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && !HttpMethods.IsOptions(method);

        // Read requests never open a transaction; a write request opens one up front so that every
        // context it touches joins the same transaction.
        if (isWrite)
        {
            await unitOfWork.BeginAsync(context.RequestAborted);
        }

        await _next(context);

        if (!unitOfWork.HasTransaction)
        {
            return;
        }

        if (context.Response.StatusCode is >= StatusCodes.Status200OK and < StatusCodes.Status400BadRequest)
        {
            await unitOfWork.CommitAsync(context.RequestAborted);
        }
        else
        {
            await unitOfWork.RollbackAsync(context.RequestAborted);
        }
    }
}
