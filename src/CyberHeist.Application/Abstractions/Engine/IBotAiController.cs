using CyberHeist.Application.Engine.Models;
using CyberHeist.Domain.Constants;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.Abstractions.Engine;

public interface IBotAiController
{
    bool HasLineOfSight(TileType[,] grid, GridPosition from, GridPosition to, int maxRange);

    void UpdateBot(
        BotAgent bot,
        TileType[,] grid,
        IReadOnlyList<PlayerAgent> players,
        IReadOnlyList<Footprint> footprints,
        IReadOnlyDictionary<GridPosition, int> historicalHeatmap,
        DifficultyConfig config,
        bool shouldMoveThisTick,
        bool isLaserActive = false,
        bool isSpawnProtectionActive = false);
}
