using LinkShortener.Application.Geo;
using LinkShortener.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LinkShortener.Infrastructure.Geo;

public class GeoEnrichmentBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly GeoOptions _options;
    private readonly ILogger<GeoEnrichmentBackgroundService> _logger;

    public GeoEnrichmentBackgroundService(
        IServiceScopeFactory scopeFactory,
        IOptions<GeoOptions> options,
        ILogger<GeoEnrichmentBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(5, _options.BackgroundIntervalSeconds));
        using var timer = new PeriodicTimer(interval);

        _logger.LogInformation(
            "GeoEnrichmentBackgroundService iniciado (interval={Interval}s, batch={Batch}).",
            interval.TotalSeconds, _options.BackgroundBatchSize);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await EnrichBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro no enrichment batch.");
            }
        }
    }

    private async Task EnrichBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var geo = scope.ServiceProvider.GetRequiredService<IGeoLocationService>();

        var cutoff = DateTime.UtcNow.AddHours(-_options.BackgroundMaxAgeHours);

        var batch = await db.ClickAnalytics
            .Where(a => a.Country == null && a.IpAddress != null && a.ClickedAt >= cutoff)
            .OrderByDescending(a => a.ClickedAt)
            .Take(_options.BackgroundBatchSize)
            .ToListAsync(cancellationToken);

        if (batch.Count == 0) return;

        foreach (var click in batch)
        {
            var info = await geo.LookupAsync(click.IpAddress!, cancellationToken);
            if (info is null) continue;

            click.Country = info.Country;
            click.CountryCode = info.CountryCode;
            click.City = info.City;
        }

        await db.SaveChangesAsync(cancellationToken);
        _logger.LogDebug("Geo enrichment: processados {Count} cliques.", batch.Count);
    }
}
