namespace LinkShortener.Application.DTOs;

public record SummaryResponse(
    int TotalLinks,
    int ActiveLinks,
    int TotalClicks,
    int ClicksToday,
    int ClicksLast7Days);

public record ClicksPerDayPoint(DateOnly Date, int Count);

public record TopLinkItem(
    Guid Id,
    string ShortCode,
    string OriginalUrl,
    int ClickCount,
    DateTime CreatedAt);

public record BrowserItem(string Browser, int Count);

public record CountryItem(string Country, string? CountryCode, int Count);

public record LinkAnalyticsResponse(
    Guid Id,
    string ShortCode,
    string OriginalUrl,
    int ClickCount,
    DateTime CreatedAt,
    DateTime? ExpiresAt,
    IReadOnlyList<ClicksPerDayPoint> ClicksPerDay,
    IReadOnlyList<BrowserItem> Browsers);
