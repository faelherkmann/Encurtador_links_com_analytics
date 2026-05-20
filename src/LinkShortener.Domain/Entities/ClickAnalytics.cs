namespace LinkShortener.Domain.Entities;

public class ClickAnalytics
{
    public Guid Id { get; set; }
    public Guid LinkId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? Country { get; set; }
    public string? CountryCode { get; set; }
    public string? City { get; set; }
    public DateTime ClickedAt { get; set; }

    public Link Link { get; set; } = null!;
}
