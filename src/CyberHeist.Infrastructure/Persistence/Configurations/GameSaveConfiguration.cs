using CyberHeist.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberHeist.Infrastructure.Persistence.Configurations;

public sealed class GameSaveConfiguration : IEntityTypeConfiguration<GameSave>
{
    public void Configure(EntityTypeBuilder<GameSave> builder)
    {
        builder.ToTable("GameSaves");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(e => e.SlotName)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(e => e.MapKey)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(e => e.SerializedStateJson)
            .IsRequired();

        builder.HasIndex(e => new { e.UserId, e.UpdatedAtUtc })
            .HasDatabaseName("IX_GameSaves_UserId_UpdatedAtUtc");

        builder.HasIndex(e => new { e.UserId, e.SlotName })
            .HasDatabaseName("IX_GameSaves_UserId_SlotName");
    }
}
