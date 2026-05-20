namespace LinkShortener.Application.Geo;

public interface IGeoLocationService
{
    Task<GeoInfo?> LookupAsync(string ipAddress, CancellationToken cancellationToken = default);
}
