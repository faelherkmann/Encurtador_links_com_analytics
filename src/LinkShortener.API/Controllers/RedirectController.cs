using LinkShortener.Application.Links;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LinkShortener.API.Controllers;

[ApiController]
public class RedirectController : ControllerBase
{
    private readonly ILinkService _linkService;

    public RedirectController(ILinkService linkService)
    {
        _linkService = linkService;
    }

    [HttpGet("/{code}")]
    [EnableRateLimiting("redirect")]
    [ApiExplorerSettings(IgnoreApi = false)]
    public async Task<IActionResult> RedirectToOriginal(string code, CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();

        var link = await _linkService.ResolveAndTrackAsync(code, ip, userAgent, cancellationToken);
        if (link is null) return NotFound();

        return Redirect(link.OriginalUrl);
    }
}
