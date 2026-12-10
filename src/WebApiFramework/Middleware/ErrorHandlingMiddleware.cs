using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using WebApiFramework.Extensions;

namespace WebApiFramework.Middleware;

/// <summary>
/// Catches any exception from the rest of the pipeline. The client gets the standard error shape
/// with no stack trace. The full exception is logged together with the correlation id.
/// Also gives empty 4xx responses (unknown route, wrong method) the same standard error shape.
/// </summary>
public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (Exception ex) when (!ctx.Response.HasStarted)
        {
            var id = ctx.GetCorrelationId();

            var (status, message) = ex switch
            {
                KeyNotFoundException => (404, ex.Message),
                _ => (500, "An unexpected error occurred.")
            };

            if (status == 500)
                _logger.LogError(ex, "Unhandled exception. CorrelationId={CorrelationId} Path={Path}", id, ctx.Request.Path);
            else
                _logger.LogWarning("Handled error {Status}: {Message}. CorrelationId={CorrelationId} Path={Path}", status, ex.Message, id, ctx.Request.Path);

            await ErrorWriter.WriteAsync(ctx, status, message);
        }

        // A 4xx with no body and no content type (for example an unknown route) gets the standard shape too.
        if (!ctx.Response.HasStarted && ctx.Response.StatusCode >= 400 && ctx.Response.ContentType is null)
        {
            var message = ctx.Response.StatusCode switch
            {
                401 => "Authentication is required.",
                403 => "Access is denied.",
                404 => "Resource not found.",
                405 => "Method not allowed.",
                415 => "Unsupported media type.",
                429 => "Too many requests.",
                _ => "The request could not be completed."
            };
            await ErrorWriter.WriteAsync(ctx, ctx.Response.StatusCode, message);
        }
    }
}
