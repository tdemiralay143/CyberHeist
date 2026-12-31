using CyberHeist.Application.Engine;
using CyberHeist.Application.Engine.Models;
using CyberHeist.Domain.Constants;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.UnitTests;

public sealed class BotAiControllerTests
{
    [Fact]
    public void HasLineOfSight_BlockedByWall_ReturnsFalse()
    {
        var controller = new BotAiController(new AStarPathfinder());
        var grid = CreateOpenGrid(7, 3);
        grid[3, 1] = TileType.Wall;

        bool canSee = controller.HasLineOfSight(grid, new GridPosition(1, 1), new GridPosition(5, 1), maxRange: 6);

        Assert.False(canSee);
    }

    [Fact]
    public void HasLineOfSight_ClearCorridorWithinRange_ReturnsTrue()
    {
        var controller = new BotAiController(new AStarPathfinder());
        var grid = CreateOpenGrid(7, 3);

        bool canSee = controller.HasLineOfSight(grid, new GridPosition(1, 1), new GridPosition(5, 1), maxRange: 6);

        Assert.True(canSee);
    }

    [Fact]
    public void UpdateBot_TransitionsFromPatrolToSuspiciousToChaseAndBackOnVpn()
    {
        var controller = new BotAiController(new AStarPathfinder(), () => 0.99);
        var grid = CreateOpenGrid(9, 3);
        var config = DifficultyPresets.GetSecurityConfig(DifficultyLevel.Medium);

        var bot = new BotAgent
        {
            BotId = 1,
            Name = "SEC-BOT-01",
            Position = new GridPosition(1, 1),
            State = BotState.Patrol,
            PatrolRoute = [new GridPosition(1, 1), new GridPosition(7, 1)]
        };

        var player = new PlayerAgent
        {
            PlayerId = 1,
            Role = PlayerRole.EthicalHacker,
            Position = new GridPosition(8, 1), // Menzil (7) dışında değil ama duvar koyalım
            VpnRemainingSeconds = 0
        };
        grid[6, 1] = TileType.Wall; // Oyuncu duvar arkasında

        var footprints = new List<Footprint>
        {
            new() { Position = new GridPosition(4, 1), OwnerPlayerId = 1, RemainingSeconds = 5.0 }
        };

        // 1) Ayak izi görünce Patrol -> Suspicious
        controller.UpdateBot(bot, grid, [player], footprints, new Dictionary<GridPosition, int>(), config, shouldMoveThisTick: false);
        Assert.Equal(BotState.Suspicious, bot.State);
        Assert.Equal(new GridPosition(4, 1), bot.TargetPosition);

        // 2) Duvarı kaldır ve oyuncuyu görüşe sok -> Chase
        grid[6, 1] = TileType.Corridor;
        player.Position = new GridPosition(5, 1);
        controller.UpdateBot(bot, grid, [player], footprints, new Dictionary<GridPosition, int>(), config, shouldMoveThisTick: false);
        Assert.Equal(BotState.Chase, bot.State);
        Assert.Equal(new GridPosition(5, 1), bot.TargetPosition);
        Assert.NotEmpty(bot.CurrentPath);

        // 3) Oyuncu VPN açınca bot oyuncuyu kaybeder -> Suspicious (son görülen konuma gider)
        player.VpnRemainingSeconds = 4.0;
        footprints.Clear();
        controller.UpdateBot(bot, grid, [player], footprints, new Dictionary<GridPosition, int>(), config, shouldMoveThisTick: false);
        Assert.Equal(BotState.Suspicious, bot.State);
        Assert.Equal(new GridPosition(5, 1), bot.TargetPosition);
    }

    [Fact]
    public void UpdateBot_WithHistoricalHeatmap_SelectsHotspotDuringPatrol()
    {
        var controller = new BotAiController(new AStarPathfinder(), () => 0.0);
        var grid = CreateOpenGrid(9, 5);
        var config = DifficultyPresets.GetSecurityConfig(DifficultyLevel.Hard);

        var bot = new BotAgent
        {
            BotId = 1,
            Name = "SEC-BOT-01",
            Position = new GridPosition(1, 1),
            State = BotState.Patrol,
            PatrolRoute = [new GridPosition(1, 1), new GridPosition(1, 3)]
        };

        var hotspot = new GridPosition(7, 3);
        var heatmap = new Dictionary<GridPosition, int>
        {
            [hotspot] = 42
        };

        controller.UpdateBot(bot, grid, [], [], heatmap, config, shouldMoveThisTick: false);

        Assert.Equal(BotState.Patrol, bot.State);
        Assert.Equal(hotspot, bot.TargetPosition);
        Assert.NotEmpty(bot.CurrentPath);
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
