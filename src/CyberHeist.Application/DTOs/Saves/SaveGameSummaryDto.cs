using CyberHeist.Domain.Enums;

namespace CyberHeist.Application.DTOs.Saves;

public sealed record SaveGameSummaryDto(
    Guid Id,
    string SlotName,
    GameMode GameMode,
    DifficultyLevel Difficulty,
    DifficultyLevel? RivalDifficulty,
    int LevelNumber,
    string MapKey,
    DateTime UpdatedAtUtc);
