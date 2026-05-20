using LinkShortener.Application.Geo;

namespace LinkShortener.Infrastructure.Geo;

public class NullGeoLocationService : IGeoLocationService
{
    public Task<GeoInfo?> LookupAsync(string ipAddress, CancellationToken cancellationToken = default)
        => Task.FromResult<GeoInfo?>(null);
}
