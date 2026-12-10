using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WebApiFramework.Filters;
using WebApiFramework.Middleware;
using WebApiFramework.Models;

namespace WebApiFramework.Extensions;

/// <summary>
/// The two calls a developer needs:
///   builder.AddFramework();   // register
///   app.UseFramework();       // activate
/// </summary>
public static class FrameworkExtensions
{
    /// <summary>
    /// Registers all framework services and filters.
    /// Settings are read from the "Framework" section of appsettings.json.
    /// The optional lambda can override settings in code (it runs after the file is read).
    /// </summary>
    public static WebApplicationBuilder AddFramework(
        this WebApplicationBuilder builder, Action<FrameworkOptions>? configure = null)
    {
        var options = new FrameworkOptions();
        builder.Configuration.GetSection(FrameworkOptions.SectionName).Bind(options);
        configure?.Invoke(options);
        builder.Services.AddSingleton(options);

        // M2 envelope + M4 validation run as MVC filters.
        // ASP.NET's own automatic 400 is switched off so our ValidationFilter answers instead.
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

    /// <summary>
    /// Adds the framework to the request pipeline, in this order:
    /// CorrelationId -> RequestLogging -> ErrorHandling -> (Swagger, RateLimiting, Auth) -> endpoints.
    /// </summary>
    public static WebApplication UseFramework(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();   // 1. every request gets an id
        app.UseMiddleware<RequestLoggingMiddleware>();  // 2. logs the final result
        app.UseMiddleware<ErrorHandlingMiddleware>();   // 3. catches exceptions from everything below

        // MERGE: app.UseFrameworkSwagger();
        // MERGE: app.UseFrameworkRateLimiting();
        // MERGE: app.UseFrameworkAuth();

        app.MapGet("/health", (HttpContext ctx) => Results.Ok(new ApiResponse<object>
        {
            Data = new { status = "Healthy", timeUtc = DateTime.UtcNow },
            CorrelationId = ctx.GetCorrelationId()
        }));

        return app;
    }
}
