using LinkShortener.Application.Dashboard;
using LinkShortener.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LinkShortener.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(SummaryResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
        => Ok(await _dashboard.GetSummaryAsync(cancellationToken));

    [HttpGet("clicks-per-day")]
    [ProducesResponseType(typeof(IReadOnlyList<ClicksPerDayPoint>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ClicksPerDay([FromQuery] int days = 30, CancellationToken cancellationToken = default)
        => Ok(await _dashboard.GetClicksPerDayAsync(days, cancellationToken));

    [HttpGet("top-links")]
    [ProducesResponseType(typeof(IReadOnlyList<TopLinkItem>), StatusCodes.Status200OK)]
    public async Task<IActionResult> TopLinks([FromQuery] int take = 10, CancellationToken cancellationToken = default)
        => Ok(await _dashboard.GetTopLinksAsync(take, cancellationToken));

    [HttpGet("browsers")]
    [ProducesResponseType(typeof(IReadOnlyList<BrowserItem>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Browsers(CancellationToken cancellationToken)
        => Ok(await _dashboard.GetBrowsersAsync(cancellationToken));

    [HttpGet("top-countries")]
    [ProducesResponseType(typeof(IReadOnlyList<CountryItem>), StatusCodes.Status200OK)]
    public async Task<IActionResult> TopCountries([FromQuery] int take = 10, CancellationToken cancellationToken = default)
        => Ok(await _dashboard.GetTopCountriesAsync(take, cancellationToken));
}
