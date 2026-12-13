using System.Data.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Web.Middleware;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug("Request {Method} {Path} was canceled by the client.",
                httpContext.Request.Method, httpContext.Request.Path);

            if (!httpContext.Response.HasStarted)
            {
                httpContext.Response.StatusCode = 499;
            }

            return true;
        }

        if (exception is BadHttpRequestException badRequest)
        {
            logger.LogWarning(badRequest, "Bad HTTP request ({StatusCode}) for {Method} {Path}.",
                badRequest.StatusCode, httpContext.Request.Method, httpContext.Request.Path);

            var status = badRequest.StatusCode is >= 400 and < 500
                ? badRequest.StatusCode
                : StatusCodes.Status400BadRequest;

            var title = status == StatusCodes.Status413PayloadTooLarge
                ? "Payload Too Large"
                : "Bad Request";

            var detail = status == StatusCodes.Status413PayloadTooLarge
                ? "The request payload exceeds the maximum allowed size."
                : "The request body or parameters are malformed.";

            await WriteProblemAsync(httpContext, status, title, detail, "Request.BadRequest", cancellationToken);
            return true;
        }

        var sqlState = FindDbSqlState(exception);
        if (sqlState == "23505")
        {
            logger.LogWarning(exception, "Unique constraint violation while processing {Method} {Path}.",
                httpContext.Request.Method, httpContext.Request.Path);

            await WriteProblemAsync(
                httpContext,
                StatusCodes.Status409Conflict,
                "Conflict",
                "A resource with the same unique value already exists.",
                "Database.Conflict",
                cancellationToken);
            return true;
        }

        if (sqlState == "23503")
        {
            logger.LogWarning(exception, "Foreign key constraint violation while processing {Method} {Path}.",
                httpContext.Request.Method, httpContext.Request.Path);

            await WriteProblemAsync(
                httpContext,
                StatusCodes.Status409Conflict,
                "Conflict",
                "The operation conflicts with existing related records.",
                "Database.ReferenceConflict",
                cancellationToken);
            return true;
        }

        logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
            httpContext.Request.Method, httpContext.Request.Path);

        await WriteProblemAsync(
            httpContext,
            StatusCodes.Status500InternalServerError,
            "Internal Server Error",
            "An unexpected error occurred. Please try again later.",
            "Server.InternalError",
            cancellationToken);

        return true;
    }

    private static string? FindDbSqlState(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbException dbEx && !string.IsNullOrWhiteSpace(dbEx.SqlState))
            {
                return dbEx.SqlState;
            }
        }

        return null;
    }

    private static async Task WriteProblemAsync(
        HttpContext httpContext,
        int statusCode,
        string title,
        string detail,
        string code,
        CancellationToken cancellationToken)
    {
        if (httpContext.Response.HasStarted)
        {
            return;
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail
        };
        problemDetails.Extensions["code"] = code;

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
    }
}
