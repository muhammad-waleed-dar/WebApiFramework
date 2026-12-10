using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using WebApiFramework.Extensions;

namespace WebApiFramework.Middleware;

/// <summary>
/// Logs one line for every request: method, path, status code and duration.
/// It sits OUTSIDE the error middleware, so it logs the final status the client really gets.
/// The query string is not logged on purpose (it could contain keys or secrets).
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await _next(ctx);
        }
        finally
        {
            stopwatch.Stop();
            _logger.LogInformation(
                "HTTP {Method} {Path} -> {StatusCode} in {ElapsedMs} ms | CorrelationId={CorrelationId}",
                ctx.Request.Method,
                ctx.Request.Path,
                ctx.Response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                ctx.GetCorrelationId());
        }
    }
}
