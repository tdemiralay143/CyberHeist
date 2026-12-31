using CyberHeist.Domain.Enums;

namespace CyberHeist.Domain.Entities;

public sealed class GameSave
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = string.Empty;
    public string SlotName { get; set; } = string.Empty;
    public GameMode GameMode { get; set; }
    public DifficultyLevel Difficulty { get; set; }
    public DifficultyLevel? RivalDifficulty { get; set; }
    public int LevelNumber { get; set; } = 1;
    public string MapKey { get; set; } = string.Empty;
    public string SerializedStateJson { get; set; } = string.Empty;
    public int SchemaVersion { get; set; } = 1;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; }
}
