using CyberHeist.Application.DTOs.Heatmap;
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
    string? StatusMessage,
    bool ShowHeatmap,
    IReadOnlyList<HeatmapCellDto> ActiveHeatmap,
    double ComboMultiplier,
    int AlertCount,
    bool IsRedAlert,
    string MissionRank,
    IReadOnlyList<TerminalEventDto> TerminalEvents,
    IReadOnlyList<string> TickSoundCues,
    bool IsLaserActive = false,
    string? SecondPlayerName = null,
    double MaxVpnDurationSeconds = 5.0,
    bool IsShockActive = false)
{
    public int ChapterNumber => ((Math.Max(1, LevelNumber) - 1) / 10) + 1;
}
