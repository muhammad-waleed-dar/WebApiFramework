using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using WebApiFramework.Extensions;
using WebApiFramework.Models;

namespace WebApiFramework.Filters;

/// <summary>
/// Runs BEFORE the controller action. If the input is invalid, the action never runs.
/// Returns 400 with a list of field names and reasons, using the standard error shape.
/// </summary>
public class ValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.ModelState.IsValid)
        {
            await next();
            return;
        }

        var paramNames = context.ActionDescriptor.Parameters
            .Select(p => p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // "The request field is required." is binder noise that appears when the body could not be read.
        bool IsBinderNoise(string key, ModelError e) =>
            paramNames.Contains(key) &&
            e.ErrorMessage.EndsWith("field is required.", StringComparison.OrdinalIgnoreCase);

        var hasRealFieldErrors = context.ModelState.Any(entry =>
            entry.Value is not null &&
            entry.Value.Errors.Any(e => !IsBinderNoise(entry.Key, e)));

        var fields = new List<FieldError>();
        foreach (var entry in context.ModelState)
        {
            if (entry.Value is null) continue;
            foreach (var error in entry.Value.Errors)
            {
                if (IsBinderNoise(entry.Key, error))
                {
                    // Skip it when real field errors are already listed. Otherwise say the body is missing.
                    if (hasRealFieldErrors) continue;
                    fields.Add(new FieldError { Field = "body", Message = "Request body is required." });
                    continue;
                }

                fields.Add(new FieldError
                {
                    Field = ToFieldName(entry.Key),
                    Message = CleanMessage(error)
                });
            }
        }

        await ErrorWriter.WriteAsync(context.HttpContext, 400, "Validation failed", fields);
        context.Result = new EmptyResult(); // response is already written, stop here
    }

    private static string ToFieldName(string key)
    {
        var name = key.TrimStart('$', '.');
        if (name.Length == 0) return "body";
        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    // Do not leak internal type names or JSON parser details to the client.
    private static string CleanMessage(ModelError error)
    {
        var msg = error.ErrorMessage;
        if (string.IsNullOrWhiteSpace(msg) || msg.Contains("JSON", StringComparison.OrdinalIgnoreCase))
            return "Invalid value or format.";
        return msg;
    }
}
