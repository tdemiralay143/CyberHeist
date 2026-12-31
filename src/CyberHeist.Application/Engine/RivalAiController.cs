using CyberHeist.Application.Abstractions.Engine;
using CyberHeist.Application.Engine.Models;
using CyberHeist.Domain.Constants;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.Engine;

public sealed class RivalAiController : IRivalAiController
{
    private readonly IPathfinder _pathfinder;

    public RivalAiController(IPathfinder pathfinder)
    {
        _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
    }

    public Direction? DecideNextMove(
        PlayerAgent rival,
        TileType[,] grid,
        IReadOnlyList<BotAgent> bots,
        GridPosition exitPosition,
        bool isExitOpen,
        RivalDifficultyConfig config,
        bool isLaserActive = false)
    {
        ArgumentNullException.ThrowIfNull(rival);
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(bots);
        ArgumentNullException.ThrowIfNull(config);

        if (!rival.IsActive)
        {
            return null;
        }

        var extraCosts = BuildBotAvoidanceCosts(grid, bots, config.BotAvoidancePenalty);

        IReadOnlyList<GridPosition> chosenPath;

        if (isExitOpen)
        {
            chosenPath = _pathfinder.FindPath(grid, rival.Position, exitPosition, extraCosts, isLaserActive);
        }
        else
        {
            chosenPath = FindBestObjectivePath(rival, grid, extraCosts, config, isLaserActive);
        }

        if (chosenPath.Count < 2)
        {
            return null;
        }

        return ResolveDirection(rival.Position, chosenPath[1]);
    }

    private IReadOnlyList<GridPosition> FindBestObjectivePath(
        PlayerAgent rival,
        TileType[,] grid,
        IReadOnlyDictionary<GridPosition, int>? extraCosts,
        RivalDifficultyConfig config,
        bool isLaserActive)
    {
        var servers = FindTilesOfType(grid, TileType.DataServer);

        if (config.PrioritizeVpn && !rival.IsVpnActive)
        {
            var vpns = FindTilesOfType(grid, TileType.VpnPickup);
            var bestVpnPath = FindLowestCostPath(rival.Position, vpns, grid, extraCosts, isLaserActive);
            if (bestVpnPath.Count > 1 && bestVpnPath.Count <= 8)
            {
                return bestVpnPath;
            }
        }

        if (servers.Count == 0)
        {
            return [];
        }

        return FindLowestCostPath(rival.Position, servers, grid, extraCosts, isLaserActive);
    }

    private IReadOnlyList<GridPosition> FindLowestCostPath(
        GridPosition start,
        IReadOnlyList<GridPosition> targets,
        TileType[,] grid,
        IReadOnlyDictionary<GridPosition, int>? extraCosts,
        bool isLaserActive)
    {
        IReadOnlyList<GridPosition> bestPath = [];
        int bestCost = int.MaxValue;

        foreach (var target in targets)
        {
            var path = _pathfinder.FindPath(grid, start, target, extraCosts, isLaserActive);
            if (path.Count < 2)
            {
                continue;
            }

            int pathCost = CalculatePathCost(path, extraCosts);
            if (pathCost < bestCost)
            {
                bestCost = pathCost;
                bestPath = path;
            }
        }

        return bestPath;
    }

    private static int CalculatePathCost(
        IReadOnlyList<GridPosition> path,
        IReadOnlyDictionary<GridPosition, int>? extraCosts)
    {
        int total = path.Count - 1;
        if (extraCosts is null || extraCosts.Count == 0)
        {
            return total;
        }

        for (int i = 1; i < path.Count; i++)
        {
            if (extraCosts.TryGetValue(path[i], out int extra))
            {
                total += extra;
            }
        }

        return total;
    }

    private static Dictionary<GridPosition, int>? BuildBotAvoidanceCosts(
        TileType[,] grid,
        IReadOnlyList<BotAgent> bots,
        int basePenalty)
    {
        if (basePenalty <= 0 || bots.Count == 0)
        {
            return null;
        }

        int width = grid.GetLength(0);
        int height = grid.GetLength(1);
        var costs = new Dictionary<GridPosition, int>();

        foreach (var bot in bots)
        {
            for (int dx = -2; dx <= 2; dx++)
            {
                for (int dy = -2; dy <= 2; dy++)
                {
                    int distance = Math.Abs(dx) + Math.Abs(dy);
                    if (distance > 2)
                    {
                        continue;
                    }

                    int nx = bot.Position.X + dx;
                    int ny = bot.Position.Y + dy;

                    if (nx < 0 || nx >= width || ny < 0 || ny >= height || grid[nx, ny] == TileType.Wall)
                    {
                        continue;
                    }

                    int penalty = distance switch
                    {
                        0 => basePenalty * 3,
                        1 => basePenalty * 2,
                        _ => basePenalty
                    };

                    var pos = new GridPosition(nx, ny);
                    costs[pos] = costs.TryGetValue(pos, out int existing)
                        ? existing + penalty
                        : penalty;
                }
            }
        }

        return costs;
    }

    private static List<GridPosition> FindTilesOfType(TileType[,] grid, TileType targetType)
    {
        var results = new List<GridPosition>();
        int width = grid.GetLength(0);
        int height = grid.GetLength(1);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (grid[x, y] == targetType)
                {
                    results.Add(new GridPosition(x, y));
                }
            }
        }

        return results;
    }

    private static Direction? ResolveDirection(GridPosition from, GridPosition to)
    {
        int dx = to.X - from.X;
        int dy = to.Y - from.Y;

        return (dx, dy) switch
        {
            (0, -1) => Direction.Up,
            (0, 1) => Direction.Down,
            (-1, 0) => Direction.Left,
            (1, 0) => Direction.Right,
            _ => null
        };
    }
}
