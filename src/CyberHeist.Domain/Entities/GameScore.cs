using CyberHeist.Domain.Enums;

namespace CyberHeist.Domain.Entities;

public sealed class GameScore
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = string.Empty;
    public string? SecondPlayerName { get; set; }
    public GameMode GameMode { get; set; }
    public DifficultyLevel Difficulty { get; set; }
    public DifficultyLevel? RivalDifficulty { get; set; }
    public int LevelNumber { get; set; } = 1;
    public int Score { get; set; }
    public double ElapsedSeconds { get; set; }
    public int ServersHacked { get; set; }
    public bool IsVictory { get; set; }
    public DateTime PlayedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; }
}
