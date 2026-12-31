using CyberHeist.Domain.Enums;

namespace CyberHeist.Application.DTOs.Leaderboard;

public sealed record LevelProgressDto(
    GameMode GameMode,
    DifficultyLevel Difficulty,
    int HighestCompletedLevel);
