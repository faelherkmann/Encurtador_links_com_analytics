namespace LinkShortener.API.RateLimiting;

public class RateLimitOptions
{
    public const string SectionName = "RateLimits";

    public RateLimitPolicy Auth { get; set; } = new() { PermitLimit = 5, WindowSeconds = 60 };
    public RateLimitPolicy Redirect { get; set; } = new() { PermitLimit = 100, WindowSeconds = 60 };
}

public class RateLimitPolicy
{
    public int PermitLimit { get; set; }
    public int WindowSeconds { get; set; }
}
