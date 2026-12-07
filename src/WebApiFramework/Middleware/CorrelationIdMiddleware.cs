using Microsoft.AspNetCore.Http;

namespace WebApiFramework.Middleware;

/// <summary>
/// Gives every request an id. Uses the caller's X-Correlation-Id header if present,
/// otherwise creates a new one. The id is stored for the request and sent back in the response header.
/// </summary>
public class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";
    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var supplied = ctx.Request.Headers[HeaderName].FirstOrDefault();
        var id = !string.IsNullOrWhiteSpace(supplied) && supplied.Length <= 64
            ? supplied
            : Guid.NewGuid().ToString("N");

        ctx.Items["CorrelationId"] = id;
        ctx.Response.OnStarting(() =>
        {
            ctx.Response.Headers[HeaderName] = id;
            return Task.CompletedTask;
        });

        await _next(ctx);
    }
}
