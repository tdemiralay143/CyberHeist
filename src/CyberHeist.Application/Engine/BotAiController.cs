using CyberHeist.Application.Abstractions.Engine;
using CyberHeist.Application.Engine.Models;
using CyberHeist.Domain.Constants;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.Engine;

public sealed class BotAiController : IBotAiController
{
    private const int DefaultChaseMemoryTicks = 12;
    private const int DefaultSuspiciousSearchTicks = 10;

    private readonly IPathfinder _pathfinder;
    private readonly Func<double> _randomDoubleProvider;

    public BotAiController(IPathfinder pathfinder, Func<double>? randomDoubleProvider = null)
    {
        _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
        _randomDoubleProvider = randomDoubleProvider ?? (() => Random.Shared.NextDouble());
    }

    public bool HasLineOfSight(TileType[,] grid, GridPosition from, GridPosition to, int maxRange)
    {
        ArgumentNullException.ThrowIfNull(grid);

        if (maxRange < 0 || from.ManhattanDistance(to) > maxRange)
        {
            return false;
        }

        int width = grid.GetLength(0);
        int height = grid.GetLength(1);

        int x0 = from.X;
        int y0 = from.Y;
        int x1 = to.X;
        int y1 = to.Y;

        int dx = Math.Abs(x1 - x0);
        int dy = Math.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx - dy;

        while (true)
        {
            if (x0 < 0 || x0 >= width || y0 < 0 || y0 >= height)
            {
                return false;
            }

            if ((x0 != from.X || y0 != from.Y) && grid[x0, y0] == TileType.Wall)
            {
                return false;
            }

            if (x0 == x1 && y0 == y1)
            {
                return true;
            }

            int e2 = 2 * err;
            if (e2 > -dy)
            {
                err -= dy;
                x0 += sx;
            }

            if (e2 < dx)
            {
                err += dx;
                y0 += sy;
            }
        }
    }

    public void UpdateBot(
        BotAgent bot,
        TileType[,] grid,
        IReadOnlyList<PlayerAgent> players,
        IReadOnlyList<Footprint> footprints,
        IReadOnlyDictionary<GridPosition, int> historicalHeatmap,
        DifficultyConfig config,
        bool shouldMoveThisTick,
        bool isLaserActive = false,
        bool isSpawnProtectionActive = false)
    {
        ArgumentNullException.ThrowIfNull(bot);
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(footprints);
        ArgumentNullException.ThrowIfNull(historicalHeatmap);
        ArgumentNullException.ThrowIfNull(config);

        if (bot.IsStunned)
        {
            bot.CurrentPath = [];
            return;
        }

        if (isSpawnProtectionActive)
        {
            if (bot.State == BotState.Chase)
            {
                bot.State = BotState.Patrol;
            }

            if (bot.State == BotState.Patrol && (bot.TargetPosition is null || bot.Position == bot.TargetPosition.Value))
            {
                bot.TargetPosition = SelectNextPatrolTarget(bot, grid, historicalHeatmap, config, isLaserActive);
            }
        }
        else
        {
            var visiblePlayer = FindClosestVisiblePlayer(bot.Position, grid, players, config.BotVisionRange);

            if (visiblePlayer is not null)
            {
                bot.State = BotState.Chase;
                bot.TargetPosition = visiblePlayer.Position;
                bot.SearchTicksRemaining = DefaultChaseMemoryTicks;
            }
            else
            {
                HandleNoVisiblePlayer(bot, grid, footprints, historicalHeatmap, config, isLaserActive);
            }
        }

        if (bot.TargetPosition is null)
        {
            bot.TargetPosition = SelectNextPatrolTarget(bot, grid, historicalHeatmap, config, isLaserActive);
        }

        var path = _pathfinder.FindPath(grid, bot.Position, bot.TargetPosition.Value, isLaserActive: isLaserActive);

        if (path.Count == 0 && bot.State == BotState.Patrol && bot.PatrolRoute.Count > 0)
        {
            bot.TargetPosition = AdvancePatrolWaypoint(bot);
            path = _pathfinder.FindPath(grid, bot.Position, bot.TargetPosition.Value, isLaserActive: isLaserActive);
        }

        bot.CurrentPath = path.Count > 1 ? [.. path.Skip(1)] : [];

        if (shouldMoveThisTick && path.Count > 1)
        {
            bot.Position = path[1];
            bot.CurrentPath = path.Count > 2 ? [.. path.Skip(2)] : [];
        }
    }

    private PlayerAgent? FindClosestVisiblePlayer(
        GridPosition botPos,
        TileType[,] grid,
        IReadOnlyList<PlayerAgent> players,
        int visionRange)
    {
        PlayerAgent? closest = null;
        int bestDistance = int.MaxValue;

        foreach (var player in players)
        {
            if (!player.IsActive || player.IsVpnActive || player.Role == PlayerRole.SecurityOperator)
            {
                continue;
            }

            int distance = botPos.ManhattanDistance(player.Position);
            if (distance > visionRange || distance >= bestDistance)
            {
                continue;
            }

            if (HasLineOfSight(grid, botPos, player.Position, visionRange))
            {
                bestDistance = distance;
                closest = player;
            }
        }

        return closest;
    }

    private void HandleNoVisiblePlayer(
        BotAgent bot,
        TileType[,] grid,
        IReadOnlyList<Footprint> footprints,
        IReadOnlyDictionary<GridPosition, int> historicalHeatmap,
        DifficultyConfig config,
        bool isLaserActive)
    {
        if (bot.State == BotState.Chase)
        {
            bot.State = BotState.Suspicious;
            bot.SearchTicksRemaining = Math.Max(bot.SearchTicksRemaining, DefaultSuspiciousSearchTicks);
        }

        var visibleFootprint = FindFreshestVisibleFootprint(bot.Position, grid, footprints, config.BotVisionRange);
        if (visibleFootprint is not null)
        {
            bot.State = BotState.Suspicious;
            bot.TargetPosition = visibleFootprint.Position;
            bot.SearchTicksRemaining = DefaultSuspiciousSearchTicks;
            return;
        }

        if (bot.State == BotState.Suspicious)
        {
            bot.SearchTicksRemaining--;
            bool reachedLastKnown = bot.TargetPosition.HasValue && bot.Position == bot.TargetPosition.Value;

            if (reachedLastKnown || bot.SearchTicksRemaining <= 0)
            {
                bot.State = BotState.Patrol;
                bot.TargetPosition = SelectNextPatrolTarget(bot, grid, historicalHeatmap, config, isLaserActive);
            }

            return;
        }

        if (bot.TargetPosition is null || bot.Position == bot.TargetPosition.Value)
        {
            bot.TargetPosition = SelectNextPatrolTarget(bot, grid, historicalHeatmap, config, isLaserActive);
        }
    }

    private Footprint? FindFreshestVisibleFootprint(
        GridPosition botPos,
        TileType[,] grid,
        IReadOnlyList<Footprint> footprints,
        int visionRange)
    {
        Footprint? best = null;

        foreach (var footprint in footprints)
        {
            if (footprint.RemainingSeconds <= 0 || footprint.Position == botPos)
            {
                continue;
            }

            if (!HasLineOfSight(grid, botPos, footprint.Position, visionRange))
            {
                continue;
            }

            if (best is null || footprint.RemainingSeconds > best.RemainingSeconds)
            {
                best = footprint;
            }
        }

        return best;
    }

    private GridPosition SelectNextPatrolTarget(
        BotAgent bot,
        TileType[,] grid,
        IReadOnlyDictionary<GridPosition, int> historicalHeatmap,
        DifficultyConfig config,
        bool isLaserActive)
    {
        if (historicalHeatmap.Count > 0 && _randomDoubleProvider() < config.HeatmapPatrolWeight)
        {
            var heatmapTarget = SelectWeightedHeatmapTarget(bot.Position, grid, historicalHeatmap, isLaserActive);
            if (heatmapTarget.HasValue)
            {
                return heatmapTarget.Value;
            }
        }

        return AdvancePatrolWaypoint(bot);
    }

    private GridPosition? SelectWeightedHeatmapTarget(
        GridPosition botPos,
        TileType[,] grid,
        IReadOnlyDictionary<GridPosition, int> historicalHeatmap,
        bool isLaserActive)
    {
        int width = grid.GetLength(0);
        int height = grid.GetLength(1);

        var candidates = historicalHeatmap
            .Where(kvp =>
                kvp.Value > 0 &&
                kvp.Key != botPos &&
                kvp.Key.X >= 0 && kvp.Key.X < width &&
                kvp.Key.Y >= 0 && kvp.Key.Y < height &&
                grid[kvp.Key.X, kvp.Key.Y] != TileType.Wall &&
                !(isLaserActive && grid[kvp.Key.X, kvp.Key.Y] == TileType.LaserBarrier))
            .OrderByDescending(kvp => kvp.Value)
            .Take(8)
            .ToList();

        if (candidates.Count == 0)
        {
            return null;
        }

        int totalWeight = candidates.Sum(c => c.Value);
        double roll = _randomDoubleProvider() * totalWeight;
        double cumulative = 0;

        foreach (var candidate in candidates)
        {
            cumulative += candidate.Value;
            if (roll <= cumulative)
            {
                return candidate.Key;
            }
        }

        return candidates[0].Key;
    }

    private static GridPosition AdvancePatrolWaypoint(BotAgent bot)
    {
        if (bot.PatrolRoute.Count == 0)
        {
            return bot.Position;
        }

        for (int attempt = 0; attempt < bot.PatrolRoute.Count; attempt++)
        {
            bot.PatrolPointIndex = (bot.PatrolPointIndex + 1) % bot.PatrolRoute.Count;
            var waypoint = bot.PatrolRoute[bot.PatrolPointIndex];
            if (waypoint != bot.Position)
            {
                return waypoint;
            }
        }

        return bot.PatrolRoute[0];
    }
}
