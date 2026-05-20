using LinkShortener.Application.Auth;
using LinkShortener.Application.Dashboard;
using LinkShortener.Application.Links;
using Microsoft.Extensions.DependencyInjection;

namespace LinkShortener.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ILinkService, LinkService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
