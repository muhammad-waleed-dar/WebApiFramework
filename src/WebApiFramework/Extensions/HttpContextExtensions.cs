using Microsoft.AspNetCore.Http;

namespace WebApiFramework.Extensions;

public static class HttpContextExtensions
{
    /// <summary>Returns the correlation id of this request (set by CorrelationIdMiddleware).</summary>
    public static string GetCorrelationId(this HttpContext ctx)
    {
        if (ctx.Items.TryGetValue("CorrelationId", out var value)
            && value is string id
            && !string.IsNullOrEmpty(id))
        {
            return id;
        }
        return ctx.TraceIdentifier;
    }
}
