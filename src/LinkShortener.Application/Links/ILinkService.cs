using LinkShortener.Application.DTOs;
using LinkShortener.Domain.Entities;

namespace LinkShortener.Application.Links;

public interface ILinkService
{
    Task<LinkResponse> CreateAsync(CreateLinkRequest request, string baseUrl, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LinkResponse>> ListAsync(string baseUrl, CancellationToken cancellationToken = default);
    Task<Link?> ResolveAndTrackAsync(string shortCode, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<byte[]?> GenerateQrCodePngAsync(Guid linkId, int pixelsPerModule, string baseUrl, CancellationToken cancellationToken = default);
}
