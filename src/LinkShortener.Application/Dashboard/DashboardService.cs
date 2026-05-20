using LinkShortener.Application.Abstractions;
using LinkShortener.Application.Analytics;
using LinkShortener.Application.Auth;
using LinkShortener.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace LinkShortener.Application.Dashboard;

public class DashboardService : IDashboardService
{
    private const int MaxWindowDays = 365;

    private readonly IAppDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public DashboardService(IAppDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<SummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        var now = DateTime.UtcNow;
        var startOfToday = DateTime.UtcNow.Date;
        var sevenDaysAgo = now.AddDays(-7);

        var linksQuery = _context.Links.AsNoTracking().Where(l => l.UserId == userId);
        var clicksQuery = _context.ClickAnalytics.AsNoTracking().Where(a => a.Link.UserId == userId);

        var totalLinks = await linksQuery.CountAsync(cancellationToken);
        var activeLinks = await linksQuery.CountAsync(l => l.ExpiresAt == null || l.ExpiresAt > now, cancellationToken);
        var totalClicks = await clicksQuery.CountAsync(cancellationToken);
        var clicksToday = await clicksQuery.CountAsync(a => a.ClickedAt >= startOfToday, cancellationToken);
        var clicksLast7Days = await clicksQuery.CountAsync(a => a.ClickedAt >= sevenDaysAgo, cancellationToken);

        return new SummaryResponse(totalLinks, activeLinks, totalClicks, clicksToday, clicksLast7Days);
    }

    public async Task<IReadOnlyList<ClicksPerDayPoint>> GetClicksPerDayAsync(int days, CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        var window = ClampDays(days);
        var since = DateTime.UtcNow.Date.AddDays(-(window - 1));

        var grouped = await _context.ClickAnalytics
            .AsNoTracking()
            .Where(a => a.Link.UserId == userId && a.ClickedAt >= since)
            .GroupBy(a => a.ClickedAt.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var dict = grouped.ToDictionary(g => g.Day, g => g.Count);
        var result = new List<ClicksPerDayPoint>(window);
        for (var i = 0; i < window; i++)
        {
            var date = since.AddDays(i);
            result.Add(new ClicksPerDayPoint(DateOnly.FromDateTime(date), dict.GetValueOrDefault(date, 0)));
        }
        return result;
    }

    public async Task<IReadOnlyList<TopLinkItem>> GetTopLinksAsync(int take, CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        var n = Math.Clamp(take, 1, 100);

        var top = await _context.Links
            .AsNoTracking()
            .Where(l => l.UserId == userId)
            .OrderByDescending(l => l.ClickCount)
            .ThenByDescending(l => l.CreatedAt)
            .Take(n)
            .Select(l => new TopLinkItem(l.Id, l.ShortCode, l.OriginalUrl, l.ClickCount, l.CreatedAt))
            .ToListAsync(cancellationToken);

        return top;
    }

    public async Task<IReadOnlyList<BrowserItem>> GetBrowsersAsync(CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();

        var rawAgents = await _context.ClickAnalytics
            .AsNoTracking()
            .Where(a => a.Link.UserId == userId)
            .Select(a => a.UserAgent)
            .ToListAsync(cancellationToken);

        return rawAgents
            .GroupBy(ua => UserAgentClassifier.Classify(ua))
            .Select(g => new BrowserItem(g.Key, g.Count()))
            .OrderByDescending(b => b.Count)
            .ToList();
    }

    public async Task<IReadOnlyList<CountryItem>> GetTopCountriesAsync(int take, CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        var n = Math.Clamp(take, 1, 100);

        return await _context.ClickAnalytics
            .AsNoTracking()
            .Where(a => a.Link.UserId == userId && a.Country != null)
            .GroupBy(a => new { a.Country, a.CountryCode })
            .OrderByDescending(g => g.Count())
            .Take(n)
            .Select(g => new CountryItem(g.Key.Country!, g.Key.CountryCode, g.Count()))
            .ToListAsync(cancellationToken);
    }

    public async Task<LinkAnalyticsResponse?> GetLinkAnalyticsAsync(Guid linkId, int days, CancellationToken cancellationToken = default)
    {
        var userId = RequireUser();
        var window = ClampDays(days);
        var since = DateTime.UtcNow.Date.AddDays(-(window - 1));

        var link = await _context.Links
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == linkId && l.UserId == userId, cancellationToken);

        if (link is null) return null;

        var grouped = await _context.ClickAnalytics
            .AsNoTracking()
            .Where(a => a.LinkId == linkId && a.ClickedAt >= since)
            .GroupBy(a => a.ClickedAt.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var dict = grouped.ToDictionary(g => g.Day, g => g.Count);
        var perDay = new List<ClicksPerDayPoint>(window);
        for (var i = 0; i < window; i++)
        {
            var date = since.AddDays(i);
            perDay.Add(new ClicksPerDayPoint(DateOnly.FromDateTime(date), dict.GetValueOrDefault(date, 0)));
        }

        var rawAgents = await _context.ClickAnalytics
            .AsNoTracking()
            .Where(a => a.LinkId == linkId)
            .Select(a => a.UserAgent)
            .ToListAsync(cancellationToken);

        var browsers = rawAgents
            .GroupBy(ua => UserAgentClassifier.Classify(ua))
            .Select(g => new BrowserItem(g.Key, g.Count()))
            .OrderByDescending(b => b.Count)
            .ToList();

        return new LinkAnalyticsResponse(
            link.Id, link.ShortCode, link.OriginalUrl, link.ClickCount,
            link.CreatedAt, link.ExpiresAt, perDay, browsers);
    }

    private Guid RequireUser() =>
        _currentUser.UserId ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

    private static int ClampDays(int days) => Math.Clamp(days, 1, MaxWindowDays);
}
