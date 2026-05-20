namespace LinkShortener.Application.DTOs;

public record CreateLinkRequest(string OriginalUrl, DateTime? ExpiresAt = null);
