using CyberHeist.Application.Abstractions.Engine;
using CyberHeist.Application.DTOs.Engine;
using CyberHeist.Application.Engine;
using CyberHeist.Application.Engine.Models;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.UnitTests;

public sealed class CyberHeistGameEngineTests
{
    [Theory]
    [InlineData("dc-alpha")]
    [InlineData("dc-beta")]
    [InlineData("dc-omega")]
    public void DataCenterMapGenerator_AllTemplates_HaveFiveReachableServers(string mapKey)
    {
        var generator = new DataCenterMapGenerator(new AStarPathfinder());

        var map = generator.Generate(mapKey);

        Assert.Equal(21, map.Width);
        Assert.Equal(15, map.Height);
        Assert.Equal(5, map.TotalServers);
        Assert.True(map.BotSpawns.Count >= 4);
    }

    [Fact]
    public void StepTick_HackingAllFiveServers_OpensExitAndEnteringExitWinsGame()
    {
        var mapGenerator = new TestLinearMapGenerator();
        var engine = CreateEngine(mapGenerator);

        var state = engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-linear"));

        Assert.False(state.IsExitOpen);
        Assert.Equal(TileType.ExitLocked, state.Tiles[7, 1]);

        // 5 sunucuyu sırayla (2,1)..(6,1) değil: (2,1),(3,1),(4,1),(5,1),(6,1) sunucu, (7,1) çıkış
        for (int step = 0; step < 5; step++)
        {
            engine.QueuePlayerInput(1, Direction.Right);
            state = engine.StepTick(0.12);
        }

        Assert.Equal(5, state.ServersHackedTotal);
        Assert.True(state.IsExitOpen);
        Assert.Equal(TileType.ExitOpen, state.Tiles[7, 1]);
        Assert.Equal(GameStatus.Running, state.Status);

        // Çıkış karesine gir
        engine.QueuePlayerInput(1, Direction.Right);
        state = engine.StepTick(0.12);

        Assert.Equal(GameStatus.Won, state.Status);
        Assert.False(string.IsNullOrWhiteSpace(state.WinnerMessage));
    }

    [Fact]
    public void StepTick_VpnPickup_DisablesFootprintsAndCountsDownDuration()
    {
        var mapGenerator = new TestVpnMapGenerator();
        var engine = CreateEngine(mapGenerator);

        engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Medium,
            MapKey: "test-vpn"));

        // (1,1) -> (2,1) VPN karesine git
        engine.QueuePlayerInput(1, Direction.Right);
        var state = engine.StepTick(0.12);

        Assert.True(state.Players[0].IsVpnActive);
        Assert.InRange(state.Players[0].VpnRemainingSeconds, 3.8, 4.0);

        // VPN aktifken adım atınca yeni ayak izi bırakmamalı
        int footprintsBefore = state.Footprints.Count;
        engine.QueuePlayerInput(1, Direction.Right);
        state = engine.StepTick(0.12);
        Assert.Equal(footprintsBefore, state.Footprints.Count);

        // 4 saniyeden fazla geçince VPN bitmeli ve ayak izi TTL sönümlenmeli
        for (int i = 0; i < 65; i++)
        {
            state = engine.StepTick(0.12);
        }

        Assert.False(state.Players[0].IsVpnActive);
        Assert.Empty(state.Footprints);
    }

    [Fact]
    public void CreateSnapshot_AndRestoreFromSnapshot_PreservesGameState()
    {
        var pathfinder = new AStarPathfinder();
        var engine = new CyberHeistGameEngine(
            new DataCenterMapGenerator(pathfinder),
            new BotAiController(pathfinder),
            new RivalAiController(pathfinder));

        engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Medium,
            MapKey: "dc-alpha"));

        engine.ToggleShowAiPaths();
        engine.QueuePlayerInput(1, Direction.Right);
        var beforeSnapshot = engine.StepTick(0.12);

        var snapshot = engine.CreateSnapshot();

        var restoredEngine = new CyberHeistGameEngine(
            new DataCenterMapGenerator(pathfinder),
            new BotAiController(pathfinder),
            new RivalAiController(pathfinder));

        var restoredState = restoredEngine.RestoreFromSnapshot(snapshot);

        Assert.Equal(beforeSnapshot.MapKey, restoredState.MapKey);
        Assert.Equal(beforeSnapshot.TickCount, restoredState.TickCount);
        Assert.Equal(beforeSnapshot.ShowAiPaths, restoredState.ShowAiPaths);
        Assert.Equal(beforeSnapshot.Players[0].Position, restoredState.Players[0].Position);
        Assert.Equal(beforeSnapshot.Bots.Count, restoredState.Bots.Count);
    }

    [Fact]
    public void Modes_LocalTwoPlayerAndVsAi_InitializeAndStepProperly()
    {
        var pathfinder = new AStarPathfinder();
        var engine = new CyberHeistGameEngine(
            new DataCenterMapGenerator(pathfinder),
            new BotAiController(pathfinder),
            new RivalAiController(pathfinder));

        var twoPlayerState = engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.LocalTwoPlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "dc-alpha"));

        Assert.Equal(2, twoPlayerState.Players.Count);
        Assert.All(twoPlayerState.Players, p => Assert.False(p.IsAiControlled));

        var vsAiState = engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.VsAi,
            Difficulty: DifficultyLevel.Easy,
            RivalDifficulty: DifficultyLevel.Hard,
            MapKey: "dc-beta"));

        Assert.Equal(2, vsAiState.Players.Count);
        Assert.False(vsAiState.Players[0].IsAiControlled);
        Assert.True(vsAiState.Players[1].IsAiControlled);

        var initialRivalPos = vsAiState.Players[1].Position;
        var afterTick = engine.StepTick(0.12);
        Assert.NotEqual(initialRivalPos, afterTick.Players[1].Position);
    }

    [Fact]
    public void RestoreFromSnapshot_WithInvalidTileOrOutOfBoundsPlayer_ThrowsDomainException()
    {
        var pathfinder = new AStarPathfinder();
        var engine = new CyberHeistGameEngine(
            new DataCenterMapGenerator(pathfinder),
            new BotAiController(pathfinder),
            new RivalAiController(pathfinder));

        engine.InitializeNewGame(new NewGameRequestDto(GameMode.SinglePlayer, DifficultyLevel.Easy, MapKey: "dc-alpha"));
        var snapshot = engine.CreateSnapshot();

        snapshot.FlattenedTiles[0] = 999;
        Assert.Throws<CyberHeist.Domain.Exceptions.DomainException>(() => engine.RestoreFromSnapshot(snapshot));

        snapshot.FlattenedTiles[0] = (int)TileType.Wall;
        snapshot.Players[0].X = 999;
        Assert.Throws<CyberHeist.Domain.Exceptions.DomainException>(() => engine.RestoreFromSnapshot(snapshot));
    }

    private static CyberHeistGameEngine CreateEngine(IMapGenerator mapGenerator)
    {
        var pathfinder = new AStarPathfinder();
        return new CyberHeistGameEngine(
            mapGenerator,
            new BotAiController(pathfinder),
            new RivalAiController(pathfinder));
    }

    private sealed class TestLinearMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-linear", "Test Linear", "Test")];

        public GeneratedMap Generate(string mapKey, int levelNumber = 1)
        {
            var tiles = new TileType[9, 3];
            for (int x = 0; x < 9; x++)
            {
                for (int y = 0; y < 3; y++)
                {
                    tiles[x, y] = (x == 0 || x == 8 || y == 0 || y == 2)
                        ? TileType.Wall
                        : TileType.Corridor;
                }
            }

            tiles[2, 1] = TileType.DataServer;
            tiles[3, 1] = TileType.DataServer;
            tiles[4, 1] = TileType.DataServer;
            tiles[5, 1] = TileType.DataServer;
            tiles[6, 1] = TileType.DataServer;
            tiles[7, 1] = TileType.ExitLocked;

            return new GeneratedMap(
                "test-linear",
                "Test Linear",
                9,
                3,
                tiles,
                new GridPosition(1, 1),
                new GridPosition(1, 1),
                new GridPosition(7, 1),
                [],
                [],
                5);
        }
    }

    private sealed class TestVpnMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-vpn", "Test VPN", "Test")];

        public GeneratedMap Generate(string mapKey, int levelNumber = 1)
        {
            var tiles = new TileType[8, 3];
            for (int x = 0; x < 8; x++)
            {
                for (int y = 0; y < 3; y++)
                {
                    tiles[x, y] = (x == 0 || x == 7 || y == 0 || y == 2)
                        ? TileType.Wall
                        : TileType.Corridor;
                }
            }

            tiles[2, 1] = TileType.VpnPickup;
            tiles[6, 1] = TileType.ExitLocked;

            return new GeneratedMap(
                "test-vpn",
                "Test VPN",
                8,
                3,
                tiles,
                new GridPosition(1, 1),
                new GridPosition(1, 1),
                new GridPosition(6, 1),
                [],
                [],
                5);
        }
    }
}
