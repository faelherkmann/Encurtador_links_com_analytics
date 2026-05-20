using LinkShortener.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LinkShortener.Infrastructure.Persistence.Configurations;

public class LinkConfiguration : IEntityTypeConfiguration<Link>
{
    public void Configure(EntityTypeBuilder<Link> builder)
    {
        builder.ToTable("Links");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.OriginalUrl)
            .HasMaxLength(2048)
            .IsRequired();

        builder.Property(l => l.ShortCode)
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(l => l.ShortCode).IsUnique();

        builder.Property(l => l.ClickCount).HasDefaultValue(0);
        builder.Property(l => l.CreatedAt).IsRequired();

        builder.HasMany(l => l.Analytics)
            .WithOne(a => a.Link)
            .HasForeignKey(a => a.LinkId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
