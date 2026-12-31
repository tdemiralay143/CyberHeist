using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.Engine.Models;

public sealed record MapTemplateInfo(string MapKey, string MapName, string Description);

public sealed record GeneratedMap(
    string MapKey,
    string MapName,
    int Width,
    int Height,
    TileType[,] Tiles,
    GridPosition PlayerOneSpawn,
    GridPosition PlayerTwoSpawn,
    GridPosition ExitPosition,
    IReadOnlyList<GridPosition> BotSpawns,
    IReadOnlyList<GridPosition> PatrolWaypoints,
    int TotalServers);
