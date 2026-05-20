using System.Net;
using System.Net.Http.Json;
using LinkShortener.Application.Geo;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LinkShortener.Infrastructure.Geo;

public class IpApiGeoLocationService : IGeoLocationService
{
    private readonly HttpClient _http;
    private readonly GeoOptions _options;
    private readonly ILogger<IpApiGeoLocationService> _logger;

    public IpApiGeoLocationService(HttpClient http, IOptions<GeoOptions> options, ILogger<IpApiGeoLocationService> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<GeoInfo?> LookupAsync(string ipAddress, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ipAddress)) return null;

        var queryIp = ipAddress;
        if (_options.SpoofLocalIps && IsLocal(ipAddress))
        {
            queryIp = _options.SpoofLoopbackIp;
            _logger.LogDebug("Spoofing local IP {Original} as {Spoof} for geo lookup.", ipAddress, queryIp);
        }

        try
        {
            var response = await _http.GetFromJsonAsync<IpApiResponse>(
                $"/json/{queryIp}?fields=status,country,countryCode,city,message",
                cancellationToken);

            if (response is null || !string.Equals(response.Status, "success", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug("Geo lookup for {Ip} returned non-success: {Message}", queryIp, response?.Message);
                return null;
            }

            return new GeoInfo(response.Country, response.CountryCode, response.City);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Geo lookup failed for IP {Ip}.", queryIp);
            return null;
        }
    }

    private static bool IsLocal(string ip)
    {
        if (!IPAddress.TryParse(ip, out var parsed)) return false;
        if (IPAddress.IsLoopback(parsed)) return true;

        var bytes = parsed.GetAddressBytes();
        if (bytes.Length != 4) return false;

        // RFC1918 private IPv4
        return bytes[0] == 10
            || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
            || (bytes[0] == 192 && bytes[1] == 168);
    }
}
