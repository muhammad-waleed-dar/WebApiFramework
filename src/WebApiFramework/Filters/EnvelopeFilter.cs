using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using WebApiFramework.Attributes;
using WebApiFramework.Extensions;
using WebApiFramework.Models;

namespace WebApiFramework.Filters;

/// <summary>
/// Wraps every successful (2xx) controller result in ApiResponse:
/// { success, data, correlationId }. Controllers just return plain objects.
/// </summary>
public class EnvelopeFilter : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        // Escape hatch: endpoint has [SkipEnvelope]
        if (context.ActionDescriptor.EndpointMetadata.OfType<SkipEnvelopeAttribute>().Any())
            return;

        var correlationId = context.HttpContext.GetCorrelationId();

        if (context.Result is ObjectResult obj)
        {
            var status = obj.StatusCode ?? 200;
            if (status < 200 || status >= 300) return;   // only wrap success
            if (IsAlreadyWrapped(obj.Value)) return;     // do not wrap twice

            obj.Value = new ApiResponse<object?> { Data = obj.Value, CorrelationId = correlationId };
            obj.DeclaredType = typeof(ApiResponse<object?>);
        }
        else if (context.Result is OkResult)
        {
            // Ok() with no body: still return the envelope, with data = null
            context.Result = new ObjectResult(new ApiResponse<object?> { Data = null, CorrelationId = correlationId })
            {
                StatusCode = 200,
                DeclaredType = typeof(ApiResponse<object?>)
            };
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }

    private static bool IsAlreadyWrapped(object? value)
    {
        if (value is null) return false;
        if (value is ApiError) return true;
        var type = value.GetType();
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ApiResponse<>);
    }
}
