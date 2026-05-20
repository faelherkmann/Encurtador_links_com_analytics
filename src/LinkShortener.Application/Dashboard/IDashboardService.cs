using LinkShortener.Application.DTOs;

namespace LinkShortener.Application.Dashboard;

public interface IDashboardService
{
    Task<SummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ClicksPerDayPoint>> GetClicksPerDayAsync(int days, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TopLinkItem>> GetTopLinksAsync(int take, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BrowserItem>> GetBrowsersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CountryItem>> GetTopCountriesAsync(int take, CancellationToken cancellationToken = default);
    Task<LinkAnalyticsResponse?> GetLinkAnalyticsAsync(Guid linkId, int days, CancellationToken cancellationToken = default);
}
