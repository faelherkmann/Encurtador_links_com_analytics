using System.Text.Json.Serialization;

namespace LinkShortener.Infrastructure.Geo;

internal class IpApiResponse
{
    [JsonPropertyName("status")] public string? Status { get; set; }
    [JsonPropertyName("country")] public string? Country { get; set; }
    [JsonPropertyName("countryCode")] public string? CountryCode { get; set; }
    [JsonPropertyName("city")] public string? City { get; set; }
    [JsonPropertyName("message")] public string? Message { get; set; }
}
