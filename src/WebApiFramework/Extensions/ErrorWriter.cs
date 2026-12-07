using System.Text.Json;
using Microsoft.AspNetCore.Http;
using WebApiFramework.Models;

namespace WebApiFramework.Extensions;

/// <summary>The ONE place that writes error JSON. Every module must use this.</summary>
public static class ErrorWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task WriteAsync(
        HttpContext ctx, int statusCode, string message, List<FieldError>? fields = null)
    {
        var body = new ApiError
        {
            Error = new ErrorBody { Message = message, Fields = fields ?? new() },
            CorrelationId = ctx.GetCorrelationId()
        };

        ctx.Response.StatusCode = statusCode;
        ctx.Response.ContentType = "application/json";
        await ctx.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
    }
}
