using LinkShortener.Application.Dashboard;
using LinkShortener.Application.DTOs;
using LinkShortener.Application.Links;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LinkShortener.API.Controllers;

[ApiController]
[Route("api/links")]
[Authorize]
public class LinksController : ControllerBase
{
    private readonly ILinkService _linkService;
    private readonly IDashboardService _dashboard;

    public LinksController(ILinkService linkService, IDashboardService dashboard)
    {
        _linkService = linkService;
        _dashboard = dashboard;
    }

    [HttpPost]
    [ProducesResponseType(typeof(LinkResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateLinkRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _linkService.CreateAsync(request, GetBaseUrl(), cancellationToken);
            return CreatedAtAction(nameof(GetAll), new { }, response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<LinkResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var links = await _linkService.ListAsync(GetBaseUrl(), cancellationToken);
        return Ok(links);
    }

    [HttpGet("{id:guid}/analytics")]
    [ProducesResponseType(typeof(LinkAnalyticsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAnalytics(Guid id, [FromQuery] int days = 30, CancellationToken cancellationToken = default)
    {
        var result = await _dashboard.GetLinkAnalyticsAsync(id, days, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("{id:guid}/qrcode")]
    [Produces("image/png")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetQrCode(Guid id, [FromQuery] int pixelsPerModule = 20, CancellationToken cancellationToken = default)
    {
        var png = await _linkService.GenerateQrCodePngAsync(id, pixelsPerModule, GetBaseUrl(), cancellationToken);
        return png is null ? NotFound() : File(png, "image/png");
    }

    private string GetBaseUrl() => $"{Request.Scheme}://{Request.Host}";
}
