using LinkShortener.Application.Abstractions;
using LinkShortener.Application.Auth;
using LinkShortener.Application.Common;
using LinkShortener.Application.DTOs;
using LinkShortener.Application.Qr;
using LinkShortener.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LinkShortener.Application.Links;

public class LinkService : ILinkService
{
    private const int MaxCodeGenerationAttempts = 5;

    private readonly IAppDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IQrCodeGenerator _qrCode;

    public LinkService(IAppDbContext context, ICurrentUserService currentUser, IQrCodeGenerator qrCode)
    {
        _context = context;
        _currentUser = currentUser;
        _qrCode = qrCode;
    }

    public async Task<LinkResponse> CreateAsync(CreateLinkRequest request, string baseUrl, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(request.OriginalUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("OriginalUrl deve ser uma URL http(s) absoluta.", nameof(request));
        }

        if (request.ExpiresAt is not null && request.ExpiresAt <= DateTime.UtcNow)
        {
            throw new ArgumentException("ExpiresAt deve estar no futuro.", nameof(request));
        }

        var shortCode = await GenerateUniqueShortCodeAsync(cancellationToken);

        var link = new Link
        {
            Id = Guid.NewGuid(),
            OriginalUrl = request.OriginalUrl,
            ShortCode = shortCode,
            ClickCount = 0,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = request.ExpiresAt,
            UserId = _currentUser.UserId
        };

        _context.Links.Add(link);
        await _context.SaveChangesAsync(cancellationToken);

        return ToResponse(link, baseUrl);
    }

    public async Task<IReadOnlyList<LinkResponse>> ListAsync(string baseUrl, CancellationToken cancellationToken = default)
    {
        var query = _context.Links.AsNoTracking().AsQueryable();

        if (_currentUser.UserId is { } userId)
        {
            query = query.Where(l => l.UserId == userId);
        }

        var links = await query
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync(cancellationToken);

        return links.Select(l => ToResponse(l, baseUrl)).ToList();
    }

    public async Task<Link?> ResolveAndTrackAsync(string shortCode, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default)
    {
        var link = await _context.Links.FirstOrDefaultAsync(l => l.ShortCode == shortCode, cancellationToken);
        if (link is null) return null;
        if (link.ExpiresAt is not null && link.ExpiresAt < DateTime.UtcNow) return null;

        link.ClickCount++;

        _context.ClickAnalytics.Add(new ClickAnalytics
        {
            Id = Guid.NewGuid(),
            LinkId = link.Id,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            ClickedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync(cancellationToken);
        return link;
    }

    public async Task<byte[]?> GenerateQrCodePngAsync(Guid linkId, int pixelsPerModule, string baseUrl, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var link = await _context.Links
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == linkId && l.UserId == userId, cancellationToken);

        if (link is null) return null;

        var shortUrl = $"{baseUrl.TrimEnd('/')}/{link.ShortCode}";
        return _qrCode.GeneratePng(shortUrl, pixelsPerModule);
    }

    private async Task<string> GenerateUniqueShortCodeAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < MaxCodeGenerationAttempts; attempt++)
        {
            var candidate = Base62Encoder.Generate();
            var exists = await _context.Links.AnyAsync(l => l.ShortCode == candidate, cancellationToken);
            if (!exists) return candidate;
        }
        throw new InvalidOperationException("Não foi possível gerar um short code único após várias tentativas.");
    }

    private static LinkResponse ToResponse(Link link, string baseUrl) => new(
        link.Id,
        link.OriginalUrl,
        link.ShortCode,
        $"{baseUrl.TrimEnd('/')}/{link.ShortCode}",
        link.ClickCount,
        link.CreatedAt,
        link.ExpiresAt);
}
