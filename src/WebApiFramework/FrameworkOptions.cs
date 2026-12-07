namespace WebApiFramework;

/// <summary>All framework settings. Bound from the "Framework" section of appsettings.json.</summary>
public class FrameworkOptions
{
    public const string SectionName = "Framework";

    public AuthOptions Auth { get; set; } = new();
    public RateLimitOptions RateLimit { get; set; } = new();
    public PagingOptions Paging { get; set; } = new();
}

public class AuthOptions
{
    public bool Enabled { get; set; } = true;
    public string HeaderName { get; set; } = "X-Api-Key";
    public List<string> ApiKeys { get; set; } = new();
}

public class RateLimitOptions
{
    public bool Enabled { get; set; } = true;
    public int PermitLimit { get; set; } = 10;
    public int WindowSeconds { get; set; } = 60;
}

public class PagingOptions
{
    public int DefaultPageSize { get; set; } = 10;
    public int MaxPageSize { get; set; } = 100;
}
