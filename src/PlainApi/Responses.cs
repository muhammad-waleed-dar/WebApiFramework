using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace PlainApi;

public record FieldErr(string Field, string Message);
public record ErrBody(string Message, List<FieldErr> Fields);
public record ApiErr(bool Success, ErrBody Error, string CorrelationId);
public record ApiOk(bool Success, object? Data, string CorrelationId);

public static class Errors
{
    private static readonly JsonSerializerOptions Opts = new(JsonSerializerDefaults.Web);

    public static Task Write(HttpContext ctx, int status, string message, List<FieldErr>? fields = null)
    {
        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/json";
        var id = ctx.Items["CorrelationId"]?.ToString() ?? ctx.TraceIdentifier;
        var body = new ApiErr(false, new ErrBody(message, fields ?? new()), id);
        return ctx.Response.WriteAsync(JsonSerializer.Serialize(body, Opts));
    }
}

// Wraps successful controller results in { success, data, correlationId }
public class WrapFilter : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext c)
    {
        if (c.Result is ObjectResult o && (o.StatusCode ?? 200) is >= 200 and < 300)
            o.Value = new ApiOk(true, o.Value, c.HttpContext.Items["CorrelationId"]?.ToString() ?? "");
    }

    public void OnResultExecuted(ResultExecutedContext c) { }
}
