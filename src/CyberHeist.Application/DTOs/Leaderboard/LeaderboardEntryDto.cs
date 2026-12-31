using CyberHeist.Domain.Enums;

namespace CyberHeist.Application.DTOs.Leaderboard;

public sealed record LeaderboardEntryDto(
    Guid Id,
    string UserId,
    string PlayerDisplayName,
    GameMode GameMode,
    DifficultyLevel Difficulty,
    DifficultyLevel? RivalDifficulty,
    int LevelNumber,
    int Score,
    double ElapsedSeconds,
    int ServersHacked,
    bool IsVictory,
    DateTime PlayedAtUtc,
    string? SecondPlayerName = null);
