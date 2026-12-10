using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WebApiFramework.Filters;
using WebApiFramework.Middleware;
using WebApiFramework.Models;

namespace WebApiFramework.Extensions;

public static class FrameworkExtensions
{
    /// <summary>Registers the framework. Options come from appsettings.json, then the optional lambda.</summary>
    public static WebApplicationBuilder AddFramework(
        this WebApplicationBuilder builder, Action<FrameworkOptions>? configure = null)
    {
        var options = new FrameworkOptions();
        builder.Configuration.GetSection(FrameworkOptions.SectionName).Bind(options);
        configure?.Invoke(options);
        builder.Services.AddSingleton(options);

        builder.Services.AddControllers(o =>
        {
            o.Filters.Add<EnvelopeFilter>();
            o.Filters.Add<ValidationFilter>();
        })
        .ConfigureApiBehaviorOptions(o => o.SuppressModelStateInvalidFilter = true);

        // MERGE: builder.Services.AddFrameworkAuth(options);
        // MERGE: builder.Services.AddFrameworkRateLimiting(options);
        // MERGE: builder.Services.AddFrameworkSwagger(options);

        return builder;
    }

    /// <summary>Activates the framework.
    /// Order: CorrelationId -> RequestLogging -> ErrorHandling -> (Swagger, RateLimiting, Auth) -> endpoints.
    /// Logging wraps error handling, so the log shows the final status code the client receives.</summary>
    public static WebApplication UseFramework(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<RequestLoggingMiddleware>();
        app.UseMiddleware<ErrorHandlingMiddleware>();

        // MERGE: app.UseFrameworkSwagger();
        // MERGE: app.UseFrameworkRateLimiting();
        // MERGE: app.UseFrameworkAuth();

        // Health endpoint, free on install.
        app.MapGet("/health", (HttpContext ctx) => Results.Ok(new ApiResponse<object>
        {
            Data = new { status = "Healthy", timeUtc = DateTime.UtcNow },
            CorrelationId = ctx.GetCorrelationId()
        }));

        return app;
    }
}
