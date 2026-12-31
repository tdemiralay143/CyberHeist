using CyberHeist.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CyberHeist.Infrastructure.Persistence.Configurations;

public sealed class GameScoreConfiguration : IEntityTypeConfiguration<GameScore>
{
    public void Configure(EntityTypeBuilder<GameScore> builder)
    {
        builder.ToTable("GameScores");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(e => e.SecondPlayerName)
            .HasMaxLength(50);

        builder.HasIndex(e => new { e.GameMode, e.Difficulty, e.Score })
            .HasDatabaseName("IX_GameScores_Mode_Difficulty_Score");

        builder.HasIndex(e => e.UserId)
            .HasDatabaseName("IX_GameScores_UserId");
    }
}
