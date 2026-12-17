using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.OpenApi.Models;

namespace WebApiFramework;

public static class SwaggerExtensions
{
    public static IServiceCollection AddFrameworkSwagger(this IServiceCollection s, FrameworkOptions o)
    {
        s.TryAddSingleton(o);
        s.AddEndpointsApiExplorer();
        s.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo { Title = "DI322 Web API Framework", Version = "v1" });
            c.OperationFilter<EnvelopeOperationFilter>();

            // The "Authorize" button, only when auth is switched on
            if (o.Auth.Enabled)
            {
                c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
                {
                    Name = o.Auth.HeaderName,
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey,
                    Description = "Enter your API key"
                });
                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "ApiKey" }
                        },
                        new string[] { }
                    }
                });
            }
        });
        return s;
    }

    public static IApplicationBuilder UseFrameworkSwagger(this IApplicationBuilder app)
    {
        app.UseSwagger();
        app.UseSwaggerUI();   // the page is at /swagger
        return app;
    }
}