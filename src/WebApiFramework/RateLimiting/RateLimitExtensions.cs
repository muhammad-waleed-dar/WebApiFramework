using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WebApiFramework.Extensions;

namespace WebApiFramework;

public static class RateLimitExtensions
{
    public static IServiceCollection AddFrameworkRateLimiting(this IServiceCollection s, FrameworkOptions o)
    {
        s.TryAddSingleton(o);

        s.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = 429;

            // One rule for the whole app, with a separate counter for each client IP
            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
            {
                if (!o.RateLimit.Enabled)
                    return RateLimitPartition.GetNoLimiter("off");

                var client = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                return RateLimitPartition.GetFixedWindowLimiter(client, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = o.RateLimit.PermitLimit,
                    Window = TimeSpan.FromSeconds(o.RateLimit.WindowSeconds),
                    QueueLimit = 0   // reject at once, do not queue
                });
            });

            // Runs when a request is rejected: add headers, then the standard error body
            limiter.OnRejected = async (context, token) =>
            {
                var http = context.HttpContext;

                // Seconds until the client can try again
                var retryAfter = o.RateLimit.WindowSeconds;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
                    retryAfter = (int)Math.Ceiling(wait.TotalSeconds);

                http.Response.Headers["Retry-After"] = retryAfter.ToString();
                http.Response.Headers["X-RateLimit-Limit"] = o.RateLimit.PermitLimit.ToString();
                http.Response.Headers["X-RateLimit-Remaining"] = "0";

                await ErrorWriter.WriteAsync(http, 429, "Too many requests. Please try again later.");
            };
        });

        return s;
    }

    public static IApplicationBuilder UseFrameworkRateLimiting(this IApplicationBuilder app)
        => app.UseRateLimiter();
}