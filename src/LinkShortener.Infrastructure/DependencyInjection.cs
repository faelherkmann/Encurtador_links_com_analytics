using LinkShortener.Application.Abstractions;
using LinkShortener.Application.Auth;
using LinkShortener.Application.Geo;
using LinkShortener.Application.Qr;
using LinkShortener.Infrastructure.Auth;
using LinkShortener.Infrastructure.Geo;
using LinkShortener.Infrastructure.Persistence;
using LinkShortener.Infrastructure.Qr;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LinkShortener.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection não configurada.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IQrCodeGenerator, QrCodeGenerator>();

        AddGeo(services, configuration);

        return services;
    }

    private static void AddGeo(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(GeoOptions.SectionName);
        services.Configure<GeoOptions>(section);
        var options = section.Get<GeoOptions>() ?? new GeoOptions();

        if (string.Equals(options.Provider, "ipapi", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<IGeoLocationService, IpApiGeoLocationService>(client =>
            {
                client.BaseAddress = new Uri(options.IpApiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(Math.Max(1, options.TimeoutSeconds));
            });
            services.AddHostedService<GeoEnrichmentBackgroundService>();
        }
        else
        {
            services.AddSingleton<IGeoLocationService, NullGeoLocationService>();
        }
    }
}
