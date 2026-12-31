using CyberHeist.Domain.Enums;

namespace CyberHeist.Application.DTOs.Engine;

public sealed record NewGameRequestDto(
    GameMode Mode = GameMode.SinglePlayer,
    DifficultyLevel Difficulty = DifficultyLevel.Medium,
    DifficultyLevel? RivalDifficulty = DifficultyLevel.Medium,
    int LevelNumber = 1,
    string MapKey = "dc-alpha",
    string? SecondPlayerName = null);
