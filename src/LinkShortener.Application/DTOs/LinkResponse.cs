namespace LinkShortener.Application.DTOs;

public record LinkResponse(
    Guid Id,
    string OriginalUrl,
    string ShortCode,
    string ShortUrl,
    int ClickCount,
    DateTime CreatedAt,
    DateTime? ExpiresAt);
