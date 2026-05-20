using LinkShortener.Application.Abstractions;
using LinkShortener.Application.DTOs;
using LinkShortener.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LinkShortener.Application.Auth;

public class AuthService : IAuthService
{
    private readonly IAppDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwt;

    public AuthService(IAppDbContext context, IPasswordHasher passwordHasher, IJwtTokenService jwt)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _jwt = jwt;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var exists = await _context.Users.AnyAsync(u => u.Email == email, cancellationToken);
        if (exists)
        {
            throw new InvalidOperationException("Email já cadastrado.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Credenciais inválidas.");
        }

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken = default)
    {
        var existing = await _context.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken, cancellationToken);

        if (existing is null || !existing.IsActive)
        {
            throw new UnauthorizedAccessException("Refresh token inválido ou expirado.");
        }

        var newRefresh = CreateRefreshTokenFor(existing.User);
        existing.RevokedAt = DateTime.UtcNow;
        existing.ReplacedByTokenId = newRefresh.Id;

        _context.RefreshTokens.Add(newRefresh);
        await _context.SaveChangesAsync(cancellationToken);

        var accessToken = _jwt.GenerateAccessToken(existing.User);
        return new AuthResponse(accessToken, newRefresh.Token, newRefresh.ExpiresAt);
    }

    private async Task<AuthResponse> IssueTokensAsync(User user, CancellationToken cancellationToken)
    {
        var refresh = CreateRefreshTokenFor(user);
        _context.RefreshTokens.Add(refresh);
        await _context.SaveChangesAsync(cancellationToken);

        var accessToken = _jwt.GenerateAccessToken(user);
        return new AuthResponse(accessToken, refresh.Token, refresh.ExpiresAt);
    }

    private RefreshToken CreateRefreshTokenFor(User user) => new()
    {
        Id = Guid.NewGuid(),
        UserId = user.Id,
        Token = _jwt.GenerateRefreshToken(),
        ExpiresAt = _jwt.GetRefreshTokenExpiration(),
        CreatedAt = DateTime.UtcNow
    };
}
