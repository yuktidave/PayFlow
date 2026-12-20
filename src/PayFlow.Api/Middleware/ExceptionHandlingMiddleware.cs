using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PayFlow.Api.Exceptions;

namespace PayFlow.Api.Middleware;

/// <summary>
/// Catches exceptions thrown by services and converts them into consistent
/// RFC 7807 "problem details" JSON responses with the right HTTP status code.
/// </summary>
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await WriteProblemAsync(context, ex);
        }
    }

    private async Task WriteProblemAsync(HttpContext context, Exception ex)
    {
        var (status, title, detail) = ex switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Resource not found", ex.Message),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict", ex.Message),
            BusinessRuleException => (StatusCodes.Status400BadRequest, "Business rule violated", ex.Message),
            AuthenticationFailedException => (StatusCodes.Status401Unauthorized, "Authentication failed", ex.Message),
            DbUpdateException => (StatusCodes.Status409Conflict, "Conflict", "The change conflicts with existing data."),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected server error", "An unexpected error occurred.")
        };

        if (status == StatusCodes.Status500InternalServerError || ex is DbUpdateException)
            logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        else
            logger.LogWarning("{Title}: {Detail}", title, detail);

        if (context.Response.HasStarted) throw ex;

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
