using Microsoft.AspNetCore.Http;
using WebApiFramework.Extensions;

namespace WebApiFramework;

public class ApiKeyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly FrameworkOptions _options;

    public ApiKeyMiddleware(RequestDelegate next, FrameworkOptions options)
    {
        _next = next;
        _options = options;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        var auth = _options.Auth;

        // Auth is switched off in config, or the path is public: let the request through
        if (!auth.Enabled || IsPublicPath(ctx.Request.Path))
        {
            await _next(ctx);
            return;
        }

        // Read the key from the configured header and compare it with the allowed keys
        var hasKey = ctx.Request.Headers.TryGetValue(auth.HeaderName, out var key);
        if (!hasKey || !auth.ApiKeys.Contains(key.ToString()))
        {
            await ErrorWriter.WriteAsync(ctx, 401, "Missing or invalid API key.");
            return;   // stop here, do not call the next step
        }

        await _next(ctx);
    }

    // /health and /swagger never need a key
    private static bool IsPublicPath(PathString path) =>
        path.StartsWithSegments("/health") || path.StartsWithSegments("/swagger");
}