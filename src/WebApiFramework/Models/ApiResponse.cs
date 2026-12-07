namespace WebApiFramework.Models;

/// <summary>Standard success response. Every successful endpoint returns this shape.</summary>
public class ApiResponse<T>
{
    public bool Success { get; set; } = true;
    public T? Data { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
}
