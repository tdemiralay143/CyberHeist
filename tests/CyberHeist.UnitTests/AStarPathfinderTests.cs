using CyberHeist.Application.Engine;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.UnitTests;

public sealed class AStarPathfinderTests
{
    private readonly AStarPathfinder _pathfinder = new();

    [Fact]
    public void FindPath_WithWallObstacle_ReturnsShortestValidPathAroundWall()
    {
        var grid = CreateOpenGrid(5, 5);
        grid[2, 0] = TileType.Wall;
        grid[2, 1] = TileType.Wall;
        grid[2, 2] = TileType.Wall;

        var start = new GridPosition(0, 1);
        var goal = new GridPosition(4, 1);

        var path = _pathfinder.FindPath(grid, start, goal);

        Assert.NotEmpty(path);
        Assert.Equal(start, path[0]);
        Assert.Equal(goal, path[^1]);
        Assert.DoesNotContain(path, p => grid[p.X, p.Y] == TileType.Wall);

        for (int i = 1; i < path.Count; i++)
        {
            Assert.Equal(1, path[i - 1].ManhattanDistance(path[i]));
        }
    }

    [Fact]
    public void FindPath_WhenGoalIsUnreachable_ReturnsEmptyList()
    {
        var grid = CreateOpenGrid(5, 5);
        for (int y = 0; y < 5; y++)
        {
            grid[2, y] = TileType.Wall;
        }

        var path = _pathfinder.FindPath(grid, new GridPosition(0, 2), new GridPosition(4, 2));

        Assert.Empty(path);
    }

    [Fact]
    public void FindPath_WithExtraTileCosts_AvoidsHighCostTiles()
    {
        var grid = CreateOpenGrid(5, 3);
        var start = new GridPosition(0, 1);
        var goal = new GridPosition(4, 1);

        var extraCosts = new Dictionary<GridPosition, int>
        {
            [new GridPosition(2, 1)] = 50
        };

        var path = _pathfinder.FindPath(grid, start, goal, extraCosts);

        Assert.NotEmpty(path);
        Assert.Equal(goal, path[^1]);
        Assert.DoesNotContain(new GridPosition(2, 1), path);
    }

    [Fact]
    public void FindPath_WhenStartEqualsGoal_ReturnsSingleElement()
    {
        var grid = CreateOpenGrid(3, 3);
        var pos = new GridPosition(1, 1);

        var path = _pathfinder.FindPath(grid, pos, pos);

        Assert.Single(path);
        Assert.Equal(pos, path[0]);
    }

    private static TileType[,] CreateOpenGrid(int width, int height)
    {
        var grid = new TileType[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                grid[x, y] = TileType.Corridor;
            }
        }

        return grid;
    }
}
