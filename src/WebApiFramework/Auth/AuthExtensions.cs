using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace WebApiFramework;

public static class AuthExtensions
{
    public static IServiceCollection AddFrameworkAuth(this IServiceCollection s, FrameworkOptions o)
    {
        s.TryAddSingleton(o);   // the middleware gets the options from here
        return s;
    }

    public static IApplicationBuilder UseFrameworkAuth(this IApplicationBuilder app)
        => app.UseMiddleware<ApiKeyMiddleware>();
}