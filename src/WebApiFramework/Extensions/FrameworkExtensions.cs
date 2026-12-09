using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WebApiFramework.Filters;
using WebApiFramework.Middleware;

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

        // Controllers + our filters. We switch off ASP.NET's own automatic 400 response,
        // so that our ValidationFilter gives the standard error shape instead.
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

    /// <summary>Activates the framework.</summary>
    public static WebApplication UseFramework(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<ErrorHandlingMiddleware>();

        // Member A adds RequestLogging and /health here in a later phase.

        // MERGE: app.UseFrameworkSwagger();
        // MERGE: app.UseFrameworkRateLimiting();
        // MERGE: app.UseFrameworkAuth();

        return app;
    }
}
