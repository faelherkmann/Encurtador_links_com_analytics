using LinkShortener.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LinkShortener.Infrastructure.Persistence.Configurations;

public class ClickAnalyticsConfiguration : IEntityTypeConfiguration<ClickAnalytics>
{
    public void Configure(EntityTypeBuilder<ClickAnalytics> builder)
    {
        builder.ToTable("ClickAnalytics");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.IpAddress).HasMaxLength(100);
        builder.Property(a => a.UserAgent).HasMaxLength(500);
        builder.Property(a => a.Country).HasMaxLength(100);
        builder.Property(a => a.CountryCode).HasMaxLength(2);
        builder.Property(a => a.City).HasMaxLength(100);
        builder.Property(a => a.ClickedAt).IsRequired();

        builder.HasIndex(a => a.LinkId);
    }
}
