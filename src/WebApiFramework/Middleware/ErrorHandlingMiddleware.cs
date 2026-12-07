using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using WebApiFramework.Extensions;

namespace WebApiFramework.Middleware;

/// <summary>
/// Catches any exception from the rest of the pipeline. The client gets the standard error shape
/// with no stack trace. The full exception is logged together with the correlation id.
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
    }
}
