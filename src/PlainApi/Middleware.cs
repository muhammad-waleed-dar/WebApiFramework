using System.Diagnostics;

namespace PlainApi;

public static class PlainPipeline
{
    public static void UsePlainPipeline(this WebApplication app, string apiKey)
    {
        var log = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Request");

        // 1. correlation id
        app.Use(async (ctx, next) =>
        {
            var id = ctx.Request.Headers["X-Correlation-Id"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(id) || id.Length > 64) id = Guid.NewGuid().ToString("N");
            ctx.Items["CorrelationId"] = id;
            ctx.Response.OnStarting(() => { ctx.Response.Headers["X-Correlation-Id"] = id; return Task.CompletedTask; });
            await next();
        });

        // 2. request logging
        app.Use(async (ctx, next) =>
        {
            var sw = Stopwatch.StartNew();
            try { await next(); }
            finally
            {
                log.LogInformation("HTTP {Method} {Path} -> {Status} in {Ms} ms | CorrelationId={Id}",
                    ctx.Request.Method, ctx.Request.Path, ctx.Response.StatusCode, sw.ElapsedMilliseconds, ctx.Items["CorrelationId"]);
            }
        });

        // 3. error handling
        app.Use(async (ctx, next) =>
        {
            try { await next(); }
            catch (KeyNotFoundException ex) when (!ctx.Response.HasStarted)
            {
                await Errors.Write(ctx, 404, ex.Message);
            }
            catch (Exception ex) when (!ctx.Response.HasStarted)
            {
                log.LogError(ex, "Unhandled exception. CorrelationId={Id}", ctx.Items["CorrelationId"]);
                await Errors.Write(ctx, 500, "An unexpected error occurred.");
            }
            if (!ctx.Response.HasStarted && ctx.Response.StatusCode >= 400 && ctx.Response.ContentType is null)
                await Errors.Write(ctx, ctx.Response.StatusCode, "Resource not found.");
        });

        // 4. rate limiting
        app.UseRateLimiter();

        // 5. api key
        app.Use(async (ctx, next) =>
        {
            if (ctx.Request.Headers["X-Api-Key"] != apiKey)
            {
                await Errors.Write(ctx, 401, "Missing or invalid API key.");
                return;
            }
            await next();
        });
    }
}
