using LinkShortener.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LinkShortener.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Link> Links { get; }
    DbSet<ClickAnalytics> ClickAnalytics { get; }
    DbSet<User> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
