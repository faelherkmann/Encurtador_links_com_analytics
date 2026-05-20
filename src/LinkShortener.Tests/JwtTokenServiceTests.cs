using System.IdentityModel.Tokens.Jwt;
using LinkShortener.Domain.Entities;
using LinkShortener.Infrastructure.Auth;
using Microsoft.Extensions.Options;
using Xunit;

namespace LinkShortener.Tests;

public class JwtTokenServiceTests
{
    private static JwtTokenService BuildService() => new(Options.Create(new JwtOptions
    {
        Issuer = "TestIssuer",
        Audience = "TestAudience",
        Secret = "this-is-a-test-secret-with-at-least-32-chars-123",
        AccessTokenMinutes = 15,
        RefreshTokenDays = 7
    }));

    [Fact]
    public void GenerateAccessToken_IncludesSubAndEmailClaims()
    {
        var service = BuildService();
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "alice@example.com",
            PasswordHash = "irrelevant"
        };

        var token = service.GenerateAccessToken(user);
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal(user.Id.ToString(), parsed.Subject);
        Assert.Contains(parsed.Claims, c => c.Type == JwtRegisteredClaimNames.Email && c.Value == user.Email);
        Assert.Equal("TestIssuer", parsed.Issuer);
        Assert.Contains("TestAudience", parsed.Audiences);
    }

    [Fact]
    public void GenerateRefreshToken_ReturnsBase64StringOfReasonableLength()
    {
        var token = BuildService().GenerateRefreshToken();
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.True(token.Length >= 40);
    }

    [Fact]
    public void Constructor_WithShortSecret_Throws()
    {
        var options = Options.Create(new JwtOptions { Secret = "too-short" });
        Assert.Throws<InvalidOperationException>(() => new JwtTokenService(options));
    }
}
