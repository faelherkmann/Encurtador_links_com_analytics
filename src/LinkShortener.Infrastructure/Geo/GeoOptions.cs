namespace LinkShortener.Infrastructure.Geo;

public class GeoOptions
{
    public const string SectionName = "Geo";

    public string Provider { get; set; } = "none";
    public int TimeoutSeconds { get; set; } = 2;

    /// <summary>
    /// Em dev, troca IPs locais (loopback ou RFC1918 privados) por um IP público
    /// na hora do lookup — permite testar geo localmente ou via docker compose.
    /// </summary>
    public bool SpoofLocalIps { get; set; }

    public string SpoofLoopbackIp { get; set; } = "8.8.8.8";
    public string IpApiBaseUrl { get; set; } = "http://ip-api.com";
    public int BackgroundIntervalSeconds { get; set; } = 30;
    public int BackgroundBatchSize { get; set; } = 10;
    public int BackgroundMaxAgeHours { get; set; } = 24;
}
