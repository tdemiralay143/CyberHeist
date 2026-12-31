using CyberHeist.Domain.Enums;

namespace CyberHeist.Application.DTOs.Engine;

public sealed record GameStateDto(
    GameStatus Status,
    GameMode Mode,
    DifficultyLevel Difficulty,
    DifficultyLevel? RivalDifficulty,
    int LevelNumber,
    string MapKey,
    string MapName,
    int Width,
    int Height,
    TileType[,] Tiles,
    IReadOnlyList<PlayerRenderDto> Players,
    IReadOnlyList<BotRenderDto> Bots,
    IReadOnlyList<FootprintRenderDto> Footprints,
    int ServersHackedTotal,
    int TotalServers,
    bool IsExitOpen,
    bool ShowAiPaths,
    double ElapsedSeconds,
    long TickCount,
    string? WinnerMessage,
    string? StatusMessage);
