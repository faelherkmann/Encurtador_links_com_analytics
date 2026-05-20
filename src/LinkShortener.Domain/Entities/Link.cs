namespace LinkShortener.Domain.Entities;

public class Link
{
    public Guid Id { get; set; }
    public string OriginalUrl { get; set; } = string.Empty;
    public string ShortCode { get; set; } = string.Empty;
    public int ClickCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public Guid? UserId { get; set; }

    public ICollection<ClickAnalytics> Analytics { get; set; } = new List<ClickAnalytics>();
}
