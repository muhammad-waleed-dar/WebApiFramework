using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using WebApiFramework.Models;

namespace WebApiFramework;

// Changes what Swagger shows for every endpoint so it matches the real responses
public class EnvelopeOperationFilter : IOperationFilter
{
    private readonly FrameworkOptions _options;
    public EnvelopeOperationFilter(FrameworkOptions options) => _options = options;

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        // 1. Success responses: show ApiResponse<T> instead of plain T
        foreach (var rt in context.ApiDescription.SupportedResponseTypes)
        {
            if (rt.StatusCode < 200 || rt.StatusCode > 299) continue;
            if (rt.Type == null || rt.Type == typeof(void)) continue;
            if (!operation.Responses.TryGetValue(rt.StatusCode.ToString(), out var response)) continue;

            var wrapped = typeof(ApiResponse<>).MakeGenericType(rt.Type);
            var schema = context.SchemaGenerator.GenerateSchema(wrapped, context.SchemaRepository);
            foreach (var media in response.Content.Values)
                media.Schema = schema;
        }

        // 2. Error responses: all of them use the ApiError shape
        var errorSchema = context.SchemaGenerator.GenerateSchema(typeof(ApiError), context.SchemaRepository);
        var method = context.ApiDescription.HttpMethod;

        if (method == "POST" || method == "PUT")
            AddError(operation, "400", "Validation failed", errorSchema);
        if (_options.Auth.Enabled)
            AddError(operation, "401", "Missing or invalid API key", errorSchema);
        if (_options.RateLimit.Enabled)
            AddError(operation, "429", "Too many requests", errorSchema);
        AddError(operation, "500", "Unexpected server error", errorSchema);
    }

    private static void AddError(OpenApiOperation op, string code, string description, OpenApiSchema schema)
    {
        if (op.Responses.ContainsKey(code)) return;   // do not overwrite an existing entry

        // Example shown in Swagger: success must be false for errors
        var example = new OpenApiObject
        {
            ["success"] = new OpenApiBoolean(false),
            ["error"] = new OpenApiObject
            {
                ["message"] = new OpenApiString(description),
                ["fields"] = new OpenApiArray()
            },
            ["correlationId"] = new OpenApiString("string")
        };

        op.Responses[code] = new OpenApiResponse
        {
            Description = description,
            Content =
            {
                ["application/json"] = new OpenApiMediaType { Schema = schema, Example = example }
            }
        };
    }
}