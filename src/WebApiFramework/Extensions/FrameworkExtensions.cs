using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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

        // Member A adds the filters and services here in later phases.

        // MERGE: builder.Services.AddFrameworkAuth(options);
        // MERGE: builder.Services.AddFrameworkRateLimiting(options);
        // MERGE: builder.Services.AddFrameworkSwagger(options);

        return builder;
    }

    /// <summary>Activates the framework.
    /// Order: CorrelationId -> ErrorHandling -> RequestLogging -> Swagger -> RateLimiting -> Auth -> /health</summary>
    public static WebApplication UseFramework(this WebApplication app)
    {
        // Member A adds CorrelationId, ErrorHandling, RequestLogging and /health here in later phases.

        // MERGE: app.UseFrameworkSwagger();
        // MERGE: app.UseFrameworkRateLimiting();
        // MERGE: app.UseFrameworkAuth();

        return app;
    }
}
