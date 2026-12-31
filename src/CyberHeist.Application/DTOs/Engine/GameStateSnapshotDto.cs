using CyberHeist.Domain.Enums;

namespace CyberHeist.Application.DTOs.Engine;

public sealed class GameStateSnapshotDto
{
    public int SchemaVersion { get; set; } = 1;
    public GameStatus Status { get; set; }
    public GameMode Mode { get; set; }
    public DifficultyLevel Difficulty { get; set; }
    public DifficultyLevel? RivalDifficulty { get; set; }
    public int LevelNumber { get; set; }
    public string MapKey { get; set; } = string.Empty;
    public string MapName { get; set; } = string.Empty;
    public int Width { get; set; }
    public int Height { get; set; }
    public int[] FlattenedTiles { get; set; } = [];
    public int ExitX { get; set; }
    public int ExitY { get; set; }
    public int TotalServers { get; set; }
    public int ServersHackedTotal { get; set; }
    public bool IsExitOpen { get; set; }
    public bool ShowAiPaths { get; set; }
    public bool ShowHeatmap { get; set; }
    public double ComboMultiplier { get; set; } = 1.0;
    public int AlertCount { get; set; }
    public bool IsLaserActive { get; set; }
    public double ElapsedSeconds { get; set; }
    public long TickCount { get; set; }
    public string? WinnerMessage { get; set; }
    public string? StatusMessage { get; set; }
    public string? SecondPlayerName { get; set; }
    public List<PlayerSnapshotDto> Players { get; set; } = [];
    public List<BotSnapshotDto> Bots { get; set; } = [];
    public List<FootprintSnapshotDto> Footprints { get; set; } = [];
    public List<HeatmapVisitSnapshotDto> SessionHeatmapVisits { get; set; } = [];
}

public sealed class PlayerSnapshotDto
{
    public int PlayerId { get; set; }
    public PlayerRole Role { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public bool IsAiControlled { get; set; }
    public double VpnRemainingSeconds { get; set; }
    public double OverclockRemainingSeconds { get; set; }
    public int ServersHacked { get; set; }
    public int Score { get; set; }
    public bool IsCaught { get; set; }
    public bool HasExited { get; set; }
    public int EmpCharges { get; set; }
}

public sealed class BotSnapshotDto
{
    public int BotId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int X { get; set; }
    public int Y { get; set; }
    public BotState State { get; set; }
    public int? TargetX { get; set; }
    public int? TargetY { get; set; }
    public int SearchTicksRemaining { get; set; }
    public int PatrolPointIndex { get; set; }
    public double StunRemainingSeconds { get; set; }
    public List<GridCoordSnapshotDto> PatrolRoute { get; set; } = [];
    public List<GridCoordSnapshotDto> CurrentPath { get; set; } = [];
}

public sealed class FootprintSnapshotDto
{
    public int X { get; set; }
    public int Y { get; set; }
    public int OwnerPlayerId { get; set; }
    public double RemainingSeconds { get; set; }
}

public sealed class HeatmapVisitSnapshotDto
{
    public int X { get; set; }
    public int Y { get; set; }
    public int VisitCount { get; set; }
}

public sealed class GridCoordSnapshotDto
{
    public int X { get; set; }
    public int Y { get; set; }
}
