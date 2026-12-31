using CyberHeist.Application.Abstractions.Engine;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.Engine;

public sealed class AStarPathfinder : IPathfinder
{
    private static readonly Direction[] AllDirections =
    [
        Direction.Up,
        Direction.Down,
        Direction.Left,
        Direction.Right
    ];

    public IReadOnlyList<GridPosition> FindPath(
        TileType[,] grid,
        GridPosition start,
        GridPosition goal,
        IReadOnlyDictionary<GridPosition, int>? extraTileCosts = null,
        bool isLaserActive = false)
    {
        ArgumentNullException.ThrowIfNull(grid);

        int width = grid.GetLength(0);
        int height = grid.GetLength(1);

        if (!IsWalkable(grid, width, height, start, isLaserActive) || !IsWalkable(grid, width, height, goal, isLaserActive))
        {
            return [];
        }

        if (start == goal)
        {
            return [start];
        }

        var openSet = new PriorityQueue<GridPosition, int>();
        var cameFrom = new Dictionary<GridPosition, GridPosition>();
        var gScore = new Dictionary<GridPosition, int>
        {
            [start] = 0
        };
        var closedSet = new HashSet<GridPosition>();

        openSet.Enqueue(start, start.ManhattanDistance(goal));

        while (openSet.Count > 0)
        {
            var current = openSet.Dequeue();

            if (current == goal)
            {
                return ReconstructPath(cameFrom, current);
            }

            if (!closedSet.Add(current))
            {
                continue;
            }

            int currentG = gScore[current];

            foreach (var direction in AllDirections)
            {
                var neighbor = current.Move(direction);

                if (!IsWalkable(grid, width, height, neighbor, isLaserActive) || closedSet.Contains(neighbor))
                {
                    continue;
                }

                int stepCost = 1;
                if (extraTileCosts is not null && extraTileCosts.TryGetValue(neighbor, out int extra) && extra > 0)
                {
                    stepCost += extra;
                }

                int tentativeG = currentG + stepCost;

                if (!gScore.TryGetValue(neighbor, out int existingG) || tentativeG < existingG)
                {
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;
                    int fScore = tentativeG + neighbor.ManhattanDistance(goal);
                    openSet.Enqueue(neighbor, fScore);
                }
            }
        }

        return [];
    }

    private static bool IsWalkable(TileType[,] grid, int width, int height, GridPosition pos, bool isLaserActive)
    {
        if (pos.X < 0 || pos.X >= width || pos.Y < 0 || pos.Y >= height)
        {
            return false;
        }

        var tile = grid[pos.X, pos.Y];
        if (tile == TileType.Wall)
        {
            return false;
        }

        if (isLaserActive && tile == TileType.LaserBarrier)
        {
            return false;
        }

        return true;
    }

    private static List<GridPosition> ReconstructPath(
        IReadOnlyDictionary<GridPosition, GridPosition> cameFrom,
        GridPosition current)
    {
        var path = new List<GridPosition> { current };

        while (cameFrom.TryGetValue(current, out var previous))
        {
            current = previous;
            path.Add(current);
        }

        path.Reverse();
        return path;
    }
}
