using CyberHeist.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberHeist.Infrastructure.Persistence.Configurations;

public sealed class HeatmapEntryConfiguration : IEntityTypeConfiguration<HeatmapEntry>
{
    public void Configure(EntityTypeBuilder<HeatmapEntry> builder)
    {
        builder.ToTable("HeatmapEntries");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(e => e.MapKey)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(e => new { e.UserId, e.MapKey, e.X, e.Y })
            .IsUnique()
            .HasDatabaseName("UX_HeatmapEntries_UserId_MapKey_X_Y");
    }
}
