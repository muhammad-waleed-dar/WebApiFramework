namespace WebApiFramework.Models;

/// <summary>One field problem, for example Field = "Name", Message = "Name is required".</summary>
public class FieldError
{
    public string Field { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public class ErrorBody
{
    public string Message { get; set; } = string.Empty;
    public List<FieldError> Fields { get; set; } = new();
}

/// <summary>Standard error response. Every error (400, 401, 403, 404, 429, 500) uses this shape.</summary>
public class ApiError
{
    public bool Success { get; set; } = false;
    public ErrorBody Error { get; set; } = new();
    public string CorrelationId { get; set; } = string.Empty;
}
