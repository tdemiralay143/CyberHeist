using CyberHeist.Application.Abstractions.Engine;
using CyberHeist.Application.DTOs.Engine;
using CyberHeist.Application.DTOs.Heatmap;
using CyberHeist.Application.Engine;
using CyberHeist.Application.Engine.Models;
using CyberHeist.Domain.Constants;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.UnitTests;

public sealed class CyberHeistGameEngineTests
{
    [Theory]
    [InlineData("dc-alpha")]
    [InlineData("dc-beta")]
    [InlineData("dc-omega")]
    [InlineData("dc-nexus")]
    [InlineData("dc-vault")]
    [InlineData("dc-citadel")]
    public void DataCenterMapGenerator_AllTemplates_HaveFiveReachableServers(string mapKey)
    {
        var generator = new DataCenterMapGenerator(new AStarPathfinder());

        Assert.Equal(DataCenterMapGenerator.MaxLevel, generator.GetAvailableMaps().Count);

        var map = generator.Generate(mapKey);

        Assert.Equal(21, map.Width);
        Assert.Equal(15, map.Height);
        Assert.Equal(5, map.TotalServers);
        Assert.True(map.BotSpawns.Count >= 4);
        Assert.All(map.BotSpawns, spawn =>
            Assert.True(
                map.PlayerOneSpawn.ManhattanDistance(spawn) >= DataCenterMapGenerator.MinBotSpawnManhattanDistance,
                $"Harita '{mapKey}' içinde bot doğuş noktası {spawn} oyuncuya çok yakın."));

        int empCount = 0;
        int overclockCount = 0;
        int portalCount = 0;
        int laserCount = 0;

        for (int x = 0; x < map.Width; x++)
        {
            for (int y = 0; y < map.Height; y++)
            {
                switch (map.Tiles[x, y])
                {
                    case TileType.EmpPickup:
                        empCount++;
                        break;
                    case TileType.OverclockPickup:
                        overclockCount++;
                        break;
                    case TileType.Portal:
                        portalCount++;
                        break;
                    case TileType.LaserBarrier:
                        laserCount++;
                        break;
                }
            }
        }

        Assert.Equal(1, empCount);
        Assert.Equal(1, overclockCount);

        if (mapKey is "dc-omega" or "dc-nexus" or "dc-citadel")
        {
            Assert.Equal(2, portalCount);
        }

        if (mapKey is "dc-vault" or "dc-citadel")
        {
            Assert.True(laserCount > 0);
        }
    }

    [Fact]
    public void DataCenterMapGenerator_AllOneHundredLevels_AreValidReachableAndHaveSafeBotSpawns()
    {
        var pathfinder = new AStarPathfinder();
        var generator = new DataCenterMapGenerator(pathfinder);

        Assert.Equal(100, DataCenterMapGenerator.MaxLevel);
        Assert.Equal(100, generator.GetAvailableMaps().Count);

        for (int level = 1; level <= 100; level++)
        {
            string expectedKey = DataCenterMapGenerator.GetLevelMapKey(level);
            var map = generator.Generate(expectedKey, level);
            var deterministicRepeat = generator.Generate(expectedKey, level);

            Assert.Equal(expectedKey, map.MapKey);
            Assert.False(string.IsNullOrWhiteSpace(map.MapName));
            Assert.Equal(21, map.Width);
            Assert.Equal(15, map.Height);
            Assert.Equal(5, map.TotalServers);
            Assert.Equal(map.ExitPosition, deterministicRepeat.ExitPosition);
            Assert.Equal(map.BotSpawns, deterministicRepeat.BotSpawns);

            // Dış çerçeve tamamen duvar olmalı
            for (int x = 0; x < map.Width; x++)
            {
                Assert.Equal(TileType.Wall, map.Tiles[x, 0]);
                Assert.Equal(TileType.Wall, map.Tiles[x, map.Height - 1]);
            }

            for (int y = 0; y < map.Height; y++)
            {
                Assert.Equal(TileType.Wall, map.Tiles[0, y]);
                Assert.Equal(TileType.Wall, map.Tiles[map.Width - 1, y]);
            }

            var servers = new List<GridPosition>();
            var bonusCaches = new List<GridPosition>();
            var alarmSensors = new List<GridPosition>();
            var slowZones = new List<GridPosition>();
            var shockTraps = new List<GridPosition>();
            int exitCount = 0;
            int vpnCount = 0;
            int empCount = 0;
            int overclockCount = 0;
            int portalCount = 0;
            int laserCount = 0;
            int interiorWallCount = 0;

            for (int x = 0; x < map.Width; x++)
            {
                for (int y = 0; y < map.Height; y++)
                {
                    Assert.Equal(map.Tiles[x, y], deterministicRepeat.Tiles[x, y]);

                    bool isInterior = x > 0 && x < map.Width - 1 && y > 0 && y < map.Height - 1;
                    if (isInterior && map.Tiles[x, y] == TileType.Wall)
                    {
                        interiorWallCount++;
                    }

                    switch (map.Tiles[x, y])
                    {
                        case TileType.DataServer:
                            servers.Add(new GridPosition(x, y));
                            break;
                        case TileType.ExitLocked:
                            exitCount++;
                            break;
                        case TileType.VpnPickup:
                            vpnCount++;
                            break;
                        case TileType.EmpPickup:
                            empCount++;
                            break;
                        case TileType.OverclockPickup:
                            overclockCount++;
                            break;
                        case TileType.Portal:
                            portalCount++;
                            break;
                        case TileType.LaserBarrier:
                            laserCount++;
                            break;
                        case TileType.BonusCache:
                            bonusCaches.Add(new GridPosition(x, y));
                            break;
                        case TileType.AlarmSensor:
                            alarmSensors.Add(new GridPosition(x, y));
                            break;
                        case TileType.SlowZone:
                            slowZones.Add(new GridPosition(x, y));
                            break;
                        case TileType.ShockTrap:
                            shockTraps.Add(new GridPosition(x, y));
                            break;
                    }
                }
            }

            Assert.Equal(5, servers.Count);
            Assert.Equal(1, exitCount);
            Assert.True(vpnCount >= 1, $"Seviye {level} en az 1 VPN içermelidir.");
            Assert.Equal(level >= 11 ? 2 : 1, empCount);
            Assert.Equal(1, overclockCount);

            if (level >= 7)
            {
                Assert.True(
                    interiorWallCount >= 45,
                    $"Seviye {level} haritası çok boş! İç duvar sayısı en az 45 olmalı (bulunan: {interiorWallCount}).");

                bool expectPortals = DataCenterMapGenerator.HasPortalsForLevel(level);
                Assert.Equal(expectPortals ? 2 : 0, portalCount);

                bool expectLasers = DataCenterMapGenerator.HasLasersForLevel(level);
                Assert.Equal(expectLasers, laserCount > 0);

                int expectedBonusCaches = DataCenterMapGenerator.GetBonusCacheCountForLevel(level);
                Assert.Equal(expectedBonusCaches, bonusCaches.Count);
                if (level >= 21)
                {
                    Assert.True(bonusCaches.Count >= 1, $"Bölge 3+ (Seviye {level}) en az 1 BonusCache içermelidir.");
                }

                int expectedAlarmSensors = DataCenterMapGenerator.GetAlarmSensorCountForLevel(level);
                int expectedSlowZones = DataCenterMapGenerator.GetSlowZoneCountForLevel(level);
                int expectedShockTraps = DataCenterMapGenerator.GetShockTrapCountForLevel(level);

                Assert.Equal(expectedAlarmSensors, alarmSensors.Count);
                Assert.Equal(expectedSlowZones, slowZones.Count);
                Assert.Equal(expectedShockTraps, shockTraps.Count);

                if (level >= 11)
                {
                    Assert.True(alarmSensors.Count >= 2, $"Bölge 2+ (Seviye {level}) en az 2 AlarmSensor içermelidir.");
                }

                if (level >= 21)
                {
                    Assert.True(slowZones.Count >= 2, $"Bölge 3+ (Seviye {level}) en az 2 SlowZone içermelidir.");
                }

                if (level >= 41)
                {
                    Assert.True(shockTraps.Count >= 2, $"Bölge 5+ (Seviye {level}) en az 2 ShockTrap içermelidir.");
                }

                foreach (var obstacle in alarmSensors.Concat(slowZones).Concat(shockTraps))
                {
                    int distance = map.PlayerOneSpawn.ManhattanDistance(obstacle);
                    Assert.True(
                        distance >= 4,
                        $"Seviye {level} içindeki engel karesi {obstacle} başlangıç noktasına çok yakın (mesafe: {distance}).");
                }
            }

            // Tüm sunucular, veri kasaları ve çıkış başlangıçtan erişilebilir olmalı
            foreach (var server in servers)
            {
                Assert.NotEmpty(pathfinder.FindPath(map.Tiles, map.PlayerOneSpawn, server, isLaserActive: false));
            }

            foreach (var bonusCache in bonusCaches)
            {
                Assert.NotEmpty(pathfinder.FindPath(map.Tiles, map.PlayerOneSpawn, bonusCache, isLaserActive: false));
            }

            Assert.NotEmpty(pathfinder.FindPath(map.Tiles, map.PlayerOneSpawn, map.ExitPosition, isLaserActive: false));

            // Tüm bot doğuş konumları Oyuncu 1 başlangıcından Manhattan >= 10 uzakta olmalı
            int expectedMinBots = level >= 7 ? 6 : 4;
            Assert.True(
                map.BotSpawns.Count >= expectedMinBots,
                $"Seviye {level} en az {expectedMinBots} bot başlangıç noktasına sahip olmalıdır (bulunan: {map.BotSpawns.Count}).");
            foreach (var botSpawn in map.BotSpawns)
            {
                int distance = map.PlayerOneSpawn.ManhattanDistance(botSpawn);
                Assert.True(
                    distance >= DataCenterMapGenerator.MinBotSpawnManhattanDistance,
                    $"Seviye {level} ({map.MapKey}) bot doğuşu {botSpawn} çok yakın (mesafe: {distance}).");
            }
        }
    }

    [Fact]
    public void DifficultyPresets_GetForLevel_ScalesDifficultyProgressively()
    {
        var easyLv1 = DifficultyPresets.GetForLevel(DifficultyLevel.Easy, 1);
        var easyLv25 = DifficultyPresets.GetForLevel(DifficultyLevel.Easy, 25);
        var easyLv45 = DifficultyPresets.GetForLevel(DifficultyLevel.Easy, 45);
        var easyLv80 = DifficultyPresets.GetForLevel(DifficultyLevel.Easy, 80);

        Assert.Equal(2, easyLv1.BotCount);
        Assert.Equal(3, easyLv25.BotCount);
        Assert.Equal(5, easyLv1.BotMoveIntervalTicks);
        Assert.Equal(4, easyLv45.BotMoveIntervalTicks);
        Assert.Equal(4, easyLv1.BotVisionRange);
        Assert.Equal(5, easyLv25.BotVisionRange);
        Assert.Equal(7, easyLv80.BotVisionRange);
        Assert.True(easyLv80.HeatmapPatrolWeight > easyLv1.HeatmapPatrolWeight);

        var mediumLv1 = DifficultyPresets.GetForLevel(DifficultyLevel.Medium, 1);
        var mediumLv60 = DifficultyPresets.GetForLevel(DifficultyLevel.Medium, 60);
        var mediumLv65 = DifficultyPresets.GetForLevel(DifficultyLevel.Medium, 65);

        Assert.Equal(3, mediumLv1.BotCount);
        Assert.Equal(4, mediumLv60.BotCount);
        Assert.Equal(5, mediumLv65.BotCount);
        Assert.Equal(3, mediumLv1.BotMoveIntervalTicks);
        Assert.Equal(2, mediumLv60.BotMoveIntervalTicks);

        var hardLv1 = DifficultyPresets.GetForLevel(DifficultyLevel.Hard, 1);
        var hardLv25 = DifficultyPresets.GetForLevel(DifficultyLevel.Hard, 25);
        var hardLv65 = DifficultyPresets.GetForLevel(DifficultyLevel.Hard, 65);
        var hardLv100 = DifficultyPresets.GetForLevel(DifficultyLevel.Hard, 100);

        Assert.Equal(4, hardLv1.BotCount);
        Assert.Equal(5, hardLv25.BotCount);
        Assert.Equal(6, hardLv65.BotCount);
        Assert.Equal(6, hardLv100.BotCount);
        Assert.Equal(10, hardLv100.BotVisionRange);
        Assert.Equal(0.85, hardLv100.HeatmapPatrolWeight);
    }

    [Fact]
    public void CyberHeistGameEngine_HighLevels_UseDynamicLaserCycleAndScaledBotCount()
    {
        var pathfinder = new AStarPathfinder();
        var engine = new CyberHeistGameEngine(
            new DataCenterMapGenerator(pathfinder),
            new BotAiController(pathfinder),
            new RivalAiController(pathfinder));

        var lv100State = engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Hard,
            MapKey: DataCenterMapGenerator.GetLevelMapKey(100),
            LevelNumber: 100));

        Assert.Equal(100, lv100State.LevelNumber);
        Assert.Equal(6, lv100State.Bots.Count);
        Assert.True(lv100State.IsLaserActive);

        // Seviye >= 60 için lazer periyodu 16 tick -> Tick 16'da lazer kapanmalı
        for (int i = 0; i < 16; i++)
        {
            lv100State = engine.StepTick(0.12);
        }

        Assert.Equal(16, lv100State.TickCount);
        Assert.False(lv100State.IsLaserActive);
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
        Assert.InRange(state.Players[0].VpnRemainingSeconds, 4.8, 5.0);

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

    [Fact]
    public void TriggerEmp_StunsNearbyBot_DoesNotAffectFarBot_AndStunnedBotDoesNotCatchPlayer()
    {
        var engine = CreateEngine(new TestEmpMapGenerator());
        var state = engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-emp"));

        Assert.Equal(1, state.Players[0].EmpCharges);
        Assert.Equal(2, state.Bots.Count);

        engine.TriggerEmp(0);
        state = engine.CurrentState;

        Assert.Equal(0, state.Players[0].EmpCharges);
        Assert.Contains("emp", state.TickSoundCues);
        Assert.True(state.Bots[0].IsStunned);
        Assert.InRange(state.Bots[0].StunRemainingSeconds, 2.9, 3.0);
        Assert.False(state.Bots[1].IsStunned);

        // Oyuncu sersemlemiş Bot 1'in (3,1) karesine yürür -> yakalanmamalı ve bot hareket etmemeli
        var botOnePos = state.Bots[0].Position;
        engine.QueuePlayerInput(1, Direction.Right); // (2,1)
        state = engine.StepTick(0.12);
        engine.QueuePlayerInput(1, Direction.Right); // (3,1) - bot ile aynı kare
        state = engine.StepTick(0.12);

        Assert.Equal(botOnePos, state.Bots[0].Position);
        Assert.Equal(botOnePos, state.Players[0].Position);
        Assert.False(state.Players[0].IsCaught);
        Assert.Equal(GameStatus.Running, state.Status);

        // 3 saniyeden fazla süre geçince sersemlik bitmeli
        for (int i = 0; i < 30; i++)
        {
            state = engine.StepTick(0.12);
        }

        Assert.False(state.Bots[0].IsStunned);
    }

    [Fact]
    public void LocalAsymmetricMode_BotCountsMatchDifficulty_AndOperatorCatchesHackerEvenWithVpn()
    {
        var pathfinder = new AStarPathfinder();
        var stdEngine = new CyberHeistGameEngine(
            new DataCenterMapGenerator(pathfinder),
            new BotAiController(pathfinder),
            new RivalAiController(pathfinder));

        Assert.Empty(stdEngine.InitializeNewGame(new NewGameRequestDto(GameMode.LocalAsymmetric, DifficultyLevel.Easy, MapKey: "dc-alpha")).Bots);
        Assert.Single(stdEngine.InitializeNewGame(new NewGameRequestDto(GameMode.LocalAsymmetric, DifficultyLevel.Medium, MapKey: "dc-alpha")).Bots);
        Assert.Equal(2, stdEngine.InitializeNewGame(new NewGameRequestDto(GameMode.LocalAsymmetric, DifficultyLevel.Hard, MapKey: "dc-alpha")).Bots.Count);

        var engine = CreateEngine(new TestAsymmetricMapGenerator());
        var state = engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.LocalAsymmetric,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-asym"));

        Assert.Equal(2, state.Players.Count);
        Assert.Equal(PlayerRole.EthicalHacker, state.Players[0].Role);
        Assert.Equal(PlayerRole.SecurityOperator, state.Players[1].Role);

        // Hacker (1,1)->(2,1) VPN alır, Operatör (4,1)->(3,1) yaklaşır
        engine.QueuePlayerInput(1, Direction.Right);
        engine.QueuePlayerInput(2, Direction.Left);
        state = engine.StepTick(0.12);
        Assert.True(state.Players[0].IsVpnActive);

        // Operatör (3,1)->(2,1) Hacker'ın üzerine yürür -> VPN açık olsa bile yakalar!
        engine.QueuePlayerInput(2, Direction.Left);
        state = engine.StepTick(0.12);

        Assert.True(state.Players[0].IsCaught);
        Assert.Equal(GameStatus.Lost, state.Status);
        Assert.Contains("Güvenlik Operatörü", state.WinnerMessage);
    }

    [Fact]
    public void ComboMultiplier_MissionRank_TerminalEvents_AndShowHeatmap_WorkProperly()
    {
        var engine = CreateEngine(new TestLinearMapGenerator());
        var historical = new List<HeatmapCellDto> { new(5, 1, 10) };

        var state = engine.InitializeNewGame(
            new NewGameRequestDto(GameMode.SinglePlayer, DifficultyLevel.Easy, MapKey: "test-linear"),
            historical);

        Assert.False(state.ShowHeatmap);
        engine.ToggleShowHeatmap(true);
        state = engine.CurrentState;
        Assert.True(state.ShowHeatmap);
        Assert.Contains(state.ActiveHeatmap, c => c.X == 5 && c.Y == 1 && c.VisitCount == 10);

        Assert.Equal(1.0, state.ComboMultiplier);
        Assert.Equal("-", state.MissionRank);

        // 5 sunucuyu alarmsız hackle
        for (int step = 0; step < 5; step++)
        {
            engine.QueuePlayerInput(1, Direction.Right);
            state = engine.StepTick(0.12);
            Assert.Contains("hack", state.TickSoundCues);
        }

        Assert.Equal(3.0, state.ComboMultiplier);
        Assert.Equal(0, state.AlertCount);
        Assert.Contains("exit_open", state.TickSoundCues);
        Assert.NotEmpty(state.TerminalEvents);
        Assert.True(state.TerminalEvents.Count <= 8);

        // Çıkışa gir -> S+ rütbe ve win ses ipucu
        engine.QueuePlayerInput(1, Direction.Right);
        state = engine.StepTick(0.12);

        Assert.Equal(GameStatus.Won, state.Status);
        Assert.Equal("S+", state.MissionRank);
        Assert.Contains("win", state.TickSoundCues);
        Assert.Contains(state.ActiveHeatmap, c => c.X == 5 && c.Y == 1 && c.VisitCount == 11);
    }

    [Fact]
    public void BotChase_ResetsCombo_IncrementsAlertCount_AndSetsIsRedAlert()
    {
        var engine = CreateEngine(new TestChaseMapGenerator());
        engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-chase"));

        // 1 sunucu hackle -> Combo 1.5
        engine.QueuePlayerInput(1, Direction.Right);
        var state = engine.StepTick(0.12);

        // İlk 3 saniye başlangıç koruması aktif olduğu için bot Patrol modunda kalmalı
        Assert.False(state.IsRedAlert);
        Assert.Equal(0, state.AlertCount);
        Assert.Equal(1.5, state.ComboMultiplier);

        // 3 saniyelik başlangıç koruması dolunca bot (6,1) oyuncuyu (2,1) görüş menzilinde (mesafe 4 <= 4) görüp Chase'e geçer -> Combo 1.0'a sıfırlanır
        bool alertCueObserved = false;
        for (int i = 0; i < 30 && !state.IsRedAlert; i++)
        {
            state = engine.StepTick(0.12);
            if (state.TickSoundCues.Contains("alert"))
            {
                alertCueObserved = true;
            }
        }

        Assert.True(state.IsRedAlert);
        Assert.Equal(1, state.AlertCount);
        Assert.Equal(1.0, state.ComboMultiplier);
        Assert.True(alertCueObserved);
    }

    [Fact]
    public void Snapshot_PreservesV2Fields_EmpStunComboAlertAndHeatmap()
    {
        var engine = CreateEngine(new TestEmpMapGenerator());
        engine.InitializeNewGame(new NewGameRequestDto(GameMode.SinglePlayer, DifficultyLevel.Easy, MapKey: "test-emp"));
        engine.ToggleShowHeatmap(true);
        engine.TriggerEmp(0);
        var before = engine.CurrentState;

        var snapshot = engine.CreateSnapshot();
        var restored = CreateEngine(new TestEmpMapGenerator()).RestoreFromSnapshot(snapshot);

        Assert.Equal(before.ShowHeatmap, restored.ShowHeatmap);
        Assert.Equal(before.ComboMultiplier, restored.ComboMultiplier);
        Assert.Equal(before.AlertCount, restored.AlertCount);
        Assert.Equal(before.Players[0].EmpCharges, restored.Players[0].EmpCharges);
        Assert.Equal(before.Bots[0].StunRemainingSeconds, restored.Bots[0].StunRemainingSeconds, precision: 3);
    }

    [Fact]
    public void StepTick_CyberPortal_TeleportsPlayerOnceWithCueAndEvent()
    {
        var engine = CreateEngine(new TestPortalMapGenerator());
        engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-portal"));

        // (1,1) -> (2,1) Portal A'ya gir -> (6,1) Portal B'ye ışınlanmalı
        engine.QueuePlayerInput(1, Direction.Right);
        var state = engine.StepTick(0.12);

        Assert.Equal(new GridPosition(6, 1), state.Players[0].Position);
        Assert.Contains("portal", state.TickSoundCues);
        Assert.Contains(state.TerminalEvents, e => e.Message.Contains("Siber Portal ile ışınlandı!"));

        // Bir sonraki tick'te girdi yoksa geri ışınlanmamalı
        state = engine.StepTick(0.12);
        Assert.Equal(new GridPosition(6, 1), state.Players[0].Position);
    }

    [Fact]
    public void StepTick_PeriodicLaserBarrier_BlocksWhenActiveAndAllowsWhenInactive()
    {
        var engine = CreateEngine(new TestLaserMapGenerator());
        var state = engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-laser"));

        // Tick 0..19 arası lazer aktif -> (1,1) -> (2,1) engellenmeli
        Assert.True(state.IsLaserActive);
        engine.QueuePlayerInput(1, Direction.Right);
        state = engine.StepTick(0.12);

        Assert.True(state.IsLaserActive);
        Assert.Equal(new GridPosition(1, 1), state.Players[0].Position);

        // Bot (4,1) de lazer aktifken (2,1) üzerinden geçememeli
        Assert.True(state.Bots[0].Position.X > 2);

        // Tick 20'ye ulaş -> lazer kapanmalı ((20 / 20) % 2 == 1 -> false)
        for (int i = 0; i < 19; i++)
        {
            state = engine.StepTick(0.12);
        }

        Assert.Equal(20, state.TickCount);
        Assert.False(state.IsLaserActive);

        // Lazer kapalıyken oyuncu (2,1) karesine serbestçe geçebilmeli ve "step" ses ipucu üretmeli
        engine.QueuePlayerInput(1, Direction.Right);
        state = engine.StepTick(0.12);

        Assert.False(state.IsLaserActive);
        Assert.Equal(new GridPosition(2, 1), state.Players[0].Position);
        Assert.Contains("step", state.TickSoundCues);
    }

    [Fact]
    public void StepTick_OverclockPickup_GrantsScoreComboDurationAndPreservesInSnapshot()
    {
        var engine = CreateEngine(new TestOverclockMapGenerator());
        engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-overclock"));

        // (1,1) -> (2,1) OverclockPickup karesine gir
        engine.QueuePlayerInput(1, Direction.Right);
        var state = engine.StepTick(0.12);

        Assert.Equal(TileType.Corridor, state.Tiles[2, 1]);
        Assert.True(state.Players[0].IsOverclockActive);
        Assert.Equal(5.0, state.Players[0].OverclockRemainingSeconds, precision: 3);
        Assert.Equal(200, state.Players[0].Score);
        Assert.Equal(1.5, state.ComboMultiplier, precision: 1);
        Assert.Contains("overclock", state.TickSoundCues);
        Assert.Contains(state.TerminalEvents, e => e.Message.Contains("Turbo Overclock"));

        // Snapshot geriye uyumlu şekilde OverclockRemainingSeconds ve IsLaserActive değerlerini korumalı
        var snapshot = engine.CreateSnapshot();
        var restored = CreateEngine(new TestOverclockMapGenerator()).RestoreFromSnapshot(snapshot);
        Assert.Equal(state.Players[0].OverclockRemainingSeconds, restored.Players[0].OverclockRemainingSeconds, precision: 3);
        Assert.Equal(state.IsLaserActive, restored.IsLaserActive);

        // Süre geçtikçe Overclock geri saymalı ve 5 sn sonra bitmeli
        for (int i = 0; i < 45; i++)
        {
            state = engine.StepTick(0.12);
        }

        Assert.False(state.Players[0].IsOverclockActive);
        Assert.Equal(0.0, state.Players[0].OverclockRemainingSeconds, precision: 3);
    }

    [Theory]
    [InlineData(GameMode.LocalTwoPlayer, "  CyberGhost  ", "CyberGhost")]
    [InlineData(GameMode.LocalAsymmetric, "  SecOps_01  ", "SecOps_01")]
    public void CyberHeistGameEngine_LocalTwoPlayerModes_PreservesTrimmedSecondPlayerNameInStateAndSnapshot(
        GameMode mode,
        string rawSecondPlayerName,
        string expectedName)
    {
        var pathfinder = new AStarPathfinder();
        var engine = CreateEngine(new DataCenterMapGenerator(pathfinder));

        var state = engine.InitializeNewGame(new NewGameRequestDto(
            Mode: mode,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "dc-alpha",
            LevelNumber: 1,
            SecondPlayerName: rawSecondPlayerName));

        Assert.Equal(expectedName, state.SecondPlayerName);
        Assert.Equal(2, state.Players.Count);
        Assert.Equal(expectedName, state.Players[1].DisplayName);

        var snapshot = engine.CreateSnapshot();
        Assert.Equal(expectedName, snapshot.SecondPlayerName);

        var restoredEngine = CreateEngine(new DataCenterMapGenerator(pathfinder));
        var restoredState = restoredEngine.RestoreFromSnapshot(snapshot);

        Assert.Equal(expectedName, restoredState.SecondPlayerName);
        Assert.Equal(expectedName, restoredState.Players[1].DisplayName);
    }

    [Fact]
    public void CyberHeistGameEngine_LocalAsymmetric_UsesCustomSecondPlayerNameInCaptureAndWinnerMessages()
    {
        var engine = CreateEngine(new TestAsymmetricMapGenerator());

        engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.LocalAsymmetric,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-asym",
            LevelNumber: 1,
            SecondPlayerName: "  NeonWarden  "));

        // Oyuncu 1 (1,1), Operatör (4,1) -> 3 adım sola giderek yakala
        GameStateDto state = engine.CurrentState;
        for (int i = 0; i < 3 && state.Status == GameStatus.Running; i++)
        {
            engine.QueuePlayerInput(2, Direction.Left);
            state = engine.StepTick(0.12);
        }

        Assert.Equal(GameStatus.Lost, state.Status);
        Assert.Equal("NeonWarden", state.SecondPlayerName);
        Assert.NotNull(state.WinnerMessage);
        Assert.Contains("NeonWarden", state.WinnerMessage);
        Assert.Contains(state.TerminalEvents, e => e.Message.Contains("NeonWarden", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(GameMode.LocalTwoPlayer, "Oyuncu 2")]
    [InlineData(GameMode.LocalAsymmetric, "Güvenlik Operatörü")]
    public void CyberHeistGameEngine_LocalTwoPlayerModes_BlankSecondPlayerName_UsesDefaultDisplayName(
        GameMode mode,
        string expectedDefaultDisplayName)
    {
        var engine = CreateEngine(new DataCenterMapGenerator(new AStarPathfinder()));

        var state = engine.InitializeNewGame(new NewGameRequestDto(
            Mode: mode,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "dc-alpha",
            LevelNumber: 1,
            SecondPlayerName: "   "));

        Assert.Null(state.SecondPlayerName);
        Assert.Equal(expectedDefaultDisplayName, state.Players[1].DisplayName);
    }

    [Fact]
    public void StepTick_BonusCache_GrantsScoreMiniVpnSoundCueAndTerminalEvent()
    {
        Assert.Equal('♦', GridSymbols.FromTileType(TileType.BonusCache));

        var engine = CreateEngine(new TestBonusCacheMapGenerator());
        var initialState = engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-bonus-cache",
            LevelNumber: 21));

        Assert.Equal(3, initialState.ChapterNumber);

        // Snapshot içinde BonusCache geçerli tile olarak korunmalı
        var snapshotWithCache = engine.CreateSnapshot();
        var restoredWithCache = CreateEngine(new TestBonusCacheMapGenerator()).RestoreFromSnapshot(snapshotWithCache);
        Assert.Equal(TileType.BonusCache, restoredWithCache.Tiles[2, 1]);

        // (1,1) -> (2,1) BonusCache karesine gir
        engine.QueuePlayerInput(1, Direction.Right);
        var state = engine.StepTick(0.12);

        Assert.Equal(TileType.Corridor, state.Tiles[2, 1]);
        Assert.Equal(350, state.Players[0].Score);
        Assert.True(state.Players[0].IsVpnActive);
        Assert.Equal(1.5, state.Players[0].VpnRemainingSeconds, precision: 3);
        Assert.Contains("bonus_cache", state.TickSoundCues);
        Assert.Contains(state.TerminalEvents, e => e.Message == "💎 Şifreli Veri Kasası kırıldı (+350 puan)!");
    }

    [Fact]
    public void StepTick_ChapterScoreMultiplier_ScalesServerHackScorePerChapter()
    {
        var engine = CreateEngine(new TestLinearMapGenerator());
        var initialState = engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-linear",
            LevelNumber: 21));

        Assert.Equal(3, initialState.ChapterNumber);

        // Bölge 3 çarpanı: 1.0 + (3 - 1) * 0.10 = 1.20 -> ilk sunucu: 250 * 1.0 * 1.20 = 300 puan
        engine.QueuePlayerInput(1, Direction.Right);
        var state = engine.StepTick(0.12);

        Assert.Equal(300, state.Players[0].Score);
    }

    [Fact]
    public void StepTick_AlarmSensor_TriggersAlertWithoutVpn_AndIsSafeWithVpn()
    {
        Assert.Equal('!', GridSymbols.FromTileType(TileType.AlarmSensor));

        // 1. VPN kapalıyken AlarmSensor'e gir -> alarm tetiklenir, kombo sıfırlanır, en yakın bot Suspicious olur
        var engineWithoutVpn = CreateEngine(new TestAlarmSensorMapGenerator());
        engineWithoutVpn.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-alarm-sensor"));

        // (1,1) -> (2,1) sunucu hackle (kombo 1.5 olsun), sonra (3,1) AlarmSensor'e gir
        engineWithoutVpn.QueuePlayerInput(1, Direction.Right);
        var afterServer = engineWithoutVpn.StepTick(0.12);
        Assert.Equal(1.5, afterServer.ComboMultiplier, precision: 1);

        engineWithoutVpn.QueuePlayerInput(1, Direction.Right);
        var afterSensor = engineWithoutVpn.StepTick(0.12);

        Assert.Equal(1, afterSensor.AlertCount);
        Assert.Equal(1.0, afterSensor.ComboMultiplier, precision: 1);
        Assert.Contains("alert", afterSensor.TickSoundCues);
        Assert.Contains(
            afterSensor.TerminalEvents,
            e => e.Message == "📷 Hareket sensörü tetiklendi! En yakın bot bölgeye yöneldi.");
        Assert.Equal(BotState.Suspicious, afterSensor.Bots[0].State);
        Assert.Equal(new GridPosition(3, 1), afterSensor.Bots[0].TargetPosition);

        // 2. VPN aktifken AlarmSensor'e gir -> güvenle geçilir
        var engineWithVpn = CreateEngine(new TestAlarmSensorWithVpnMapGenerator());
        engineWithVpn.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-alarm-sensor-vpn"));

        // (1,1) -> (2,1) VPN al
        engineWithVpn.QueuePlayerInput(1, Direction.Right);
        var afterVpn = engineWithVpn.StepTick(0.12);
        Assert.True(afterVpn.Players[0].IsVpnActive);
        Assert.Equal(
            DifficultyPresets.GetForLevel(DifficultyLevel.Easy, 1).VpnDurationSeconds,
            afterVpn.MaxVpnDurationSeconds,
            precision: 3);

        // (2,1) -> (3,1) AlarmSensor'e VPN aktifken gir
        engineWithVpn.QueuePlayerInput(1, Direction.Right);
        var afterSafeSensor = engineWithVpn.StepTick(0.12);

        Assert.Equal(new GridPosition(3, 1), afterSafeSensor.Players[0].Position);
        Assert.Equal(0, afterSafeSensor.AlertCount);
        Assert.DoesNotContain("alert", afterSafeSensor.TickSoundCues);
        Assert.Equal(BotState.Patrol, afterSafeSensor.Bots[0].State);
    }

    [Fact]
    public void StepTick_SlowZone_SlowsWithoutOverclock_AndIsIgnoredWithOverclock()
    {
        Assert.Equal('%', GridSymbols.FromTileType(TileType.SlowZone));

        // 1. Overclock kapalıyken SlowZone -> sonraki 1 hareket tick'inde yavaşlar
        var engine = CreateEngine(new TestSlowZoneMapGenerator());
        engine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-slow-zone"));

        // (1,1) -> (2,1) SlowZone'a gir
        engine.QueuePlayerInput(1, Direction.Right);
        var enteredSlow = engine.StepTick(0.12);
        Assert.Equal(new GridPosition(2, 1), enteredSlow.Players[0].Position);
        Assert.Contains(enteredSlow.TerminalEvents, e => e.Message.Contains("Firewall yavaşlatma ağı"));

        // Sonraki hareket tick'i yavaşlama nedeniyle atlanmalı (hala (2,1))
        engine.QueuePlayerInput(1, Direction.Right);
        var slowedTick = engine.StepTick(0.12);
        Assert.Equal(new GridPosition(2, 1), slowedTick.Players[0].Position);

        // Bir sonraki hareket tick'inde normal ilerleyebilmeli ((3,1))
        engine.QueuePlayerInput(1, Direction.Right);
        var resumedTick = engine.StepTick(0.12);
        Assert.Equal(new GridPosition(3, 1), resumedTick.Players[0].Position);

        // 2. Overclock aktifken SlowZone -> hiç yavaşlamaz
        var overclockEngine = CreateEngine(new TestSlowZoneWithOverclockMapGenerator());
        overclockEngine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-slow-zone-overclock"));

        // (1,1) -> (2,1) Overclock al
        overclockEngine.QueuePlayerInput(1, Direction.Right);
        var afterOverclock = overclockEngine.StepTick(0.12);
        Assert.True(afterOverclock.Players[0].IsOverclockActive);

        // (2,1) -> (3,1) SlowZone'a gir
        overclockEngine.QueuePlayerInput(1, Direction.Right);
        var onSlowWithOverclock = overclockEngine.StepTick(0.12);
        Assert.Equal(new GridPosition(3, 1), onSlowWithOverclock.Players[0].Position);

        // Sonraki tick'te hemen (4,1)'e ilerleyebilmeli
        overclockEngine.QueuePlayerInput(1, Direction.Right);
        var afterSlowWithOverclock = overclockEngine.StepTick(0.12);
        Assert.Equal(new GridPosition(4, 1), afterSlowWithOverclock.Players[0].Position);
    }

    [Fact]
    public void StepTick_ShockTrap_PenalizesAndFreezesWhenActive_AndIsSafeWhenInactive()
    {
        Assert.Equal('^', GridSymbols.FromTileType(TileType.ShockTrap));

        // 1. Lazer aktifken (IsShockActive == false) -> ShockTrap güvenle geçilir
        var safeEngine = CreateEngine(new TestShockTrapMapGenerator());
        var initialState = safeEngine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-shock-trap"));

        Assert.True(initialState.IsLaserActive);
        Assert.False(initialState.IsShockActive);

        // (1,1) -> (2,1) sunucu hackle (+250 puan)
        safeEngine.QueuePlayerInput(1, Direction.Right);
        var afterServer = safeEngine.StepTick(0.12);
        Assert.Equal(250, afterServer.Players[0].Score);

        // (2,1) -> (3,1) ShockTrap kapalıyken geç -> puan düşmez, sonraki tick hareket edebilir
        safeEngine.QueuePlayerInput(1, Direction.Right);
        var safeStep = safeEngine.StepTick(0.12);
        Assert.Equal(new GridPosition(3, 1), safeStep.Players[0].Position);
        Assert.Equal(250, safeStep.Players[0].Score);
        Assert.DoesNotContain("emp", safeStep.TickSoundCues);

        safeEngine.QueuePlayerInput(1, Direction.Right);
        var nextSafeStep = safeEngine.StepTick(0.12);
        Assert.Equal(new GridPosition(4, 1), nextSafeStep.Players[0].Position);

        // 2. Lazer kapalıyken (IsShockActive == true) -> -150 puan + 1 sn şok
        var activeEngine = CreateEngine(new TestShockTrapMapGenerator());
        activeEngine.InitializeNewGame(new NewGameRequestDto(
            Mode: GameMode.SinglePlayer,
            Difficulty: DifficultyLevel.Easy,
            MapKey: "test-shock-trap"));

        // (1,1) -> (2,1) sunucu hackle (+250 puan)
        activeEngine.QueuePlayerInput(1, Direction.Right);
        var state = activeEngine.StepTick(0.12);
        Assert.Equal(250, state.Players[0].Score);

        // Tick 20'ye kadar bekle -> IsLaserActive == false, IsShockActive == true
        while (!state.IsShockActive)
        {
            state = activeEngine.StepTick(0.12);
        }

        Assert.False(state.IsLaserActive);
        Assert.True(state.IsShockActive);

        // (2,1) -> (3,1) aktif ShockTrap'e bas -> 250 - 150 = 100 puan, 1 sn şok
        activeEngine.QueuePlayerInput(1, Direction.Right);
        var shockedState = activeEngine.StepTick(0.12);

        Assert.Equal(new GridPosition(3, 1), shockedState.Players[0].Position);
        Assert.Equal(100, shockedState.Players[0].Score);
        Assert.Contains("emp", shockedState.TickSoundCues);
        Assert.Contains(
            shockedState.TerminalEvents,
            e => e.Message == "⚡ Elektro-şok tuzağı! (-150 puan, 1 sn şok)");

        // Şok altındayken hemen hareket edememeli
        activeEngine.QueuePlayerInput(1, Direction.Right);
        var frozenState = activeEngine.StepTick(0.12);
        Assert.Equal(new GridPosition(3, 1), frozenState.Players[0].Position);

        // 1 saniye (9 * 0.12 = 1.08 sn) geçtikten sonra hareket edebilmeli
        for (int i = 0; i < 8; i++)
        {
            activeEngine.StepTick(0.12);
        }

        activeEngine.QueuePlayerInput(1, Direction.Right);
        var unfrozenState = activeEngine.StepTick(0.12);
        Assert.Equal(new GridPosition(4, 1), unfrozenState.Players[0].Position);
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

    private sealed class TestEmpMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-emp", "Test EMP", "Test")];

        public GeneratedMap Generate(string mapKey, int levelNumber = 1)
        {
            var tiles = new TileType[10, 5];
            for (int x = 0; x < 10; x++)
            {
                for (int y = 0; y < 5; y++)
                {
                    tiles[x, y] = (x == 0 || x == 9 || y == 0 || y == 4 || y == 2)
                        ? TileType.Wall
                        : TileType.Corridor;
                }
            }

            tiles[8, 1] = TileType.ExitLocked;

            return new GeneratedMap(
                "test-emp",
                "Test EMP",
                10,
                5,
                tiles,
                new GridPosition(1, 1),
                new GridPosition(1, 1),
                new GridPosition(8, 1),
                [new GridPosition(3, 1), new GridPosition(7, 3)],
                [new GridPosition(3, 1), new GridPosition(7, 3)],
                5);
        }
    }

    private sealed class TestAsymmetricMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-asym", "Test Asymmetric", "Test")];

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
                "test-asym",
                "Test Asymmetric",
                8,
                3,
                tiles,
                new GridPosition(1, 1),
                new GridPosition(4, 1),
                new GridPosition(6, 1),
                [],
                [],
                5);
        }
    }

    private sealed class TestChaseMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-chase", "Test Chase", "Test")];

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
            tiles[7, 1] = TileType.ExitLocked;

            return new GeneratedMap(
                "test-chase",
                "Test Chase",
                9,
                3,
                tiles,
                new GridPosition(1, 1),
                new GridPosition(1, 1),
                new GridPosition(7, 1),
                [new GridPosition(6, 1)],
                [new GridPosition(6, 1)],
                5);
        }
    }

    private sealed class TestPortalMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-portal", "Test Portal", "Test")];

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

            tiles[2, 1] = TileType.Portal;
            tiles[6, 1] = TileType.Portal;
            tiles[7, 1] = TileType.ExitLocked;

            return new GeneratedMap(
                "test-portal",
                "Test Portal",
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

    private sealed class TestLaserMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-laser", "Test Laser", "Test")];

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

            tiles[2, 1] = TileType.LaserBarrier;
            tiles[6, 1] = TileType.ExitLocked;

            return new GeneratedMap(
                "test-laser",
                "Test Laser",
                8,
                3,
                tiles,
                new GridPosition(1, 1),
                new GridPosition(1, 1),
                new GridPosition(6, 1),
                [new GridPosition(4, 1)],
                [new GridPosition(1, 1), new GridPosition(5, 1)],
                5);
        }
    }

    private sealed class TestOverclockMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-overclock", "Test Overclock", "Test")];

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

            tiles[2, 1] = TileType.OverclockPickup;
            tiles[6, 1] = TileType.ExitLocked;

            return new GeneratedMap(
                "test-overclock",
                "Test Overclock",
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

    private sealed class TestBonusCacheMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-bonus-cache", "Test Bonus Cache", "Test")];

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

            tiles[2, 1] = TileType.BonusCache;
            tiles[6, 1] = TileType.ExitLocked;

            return new GeneratedMap(
                "test-bonus-cache",
                "Test Bonus Cache",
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

    private sealed class TestAlarmSensorMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-alarm-sensor", "Test Alarm Sensor", "Test")];

        public GeneratedMap Generate(string mapKey, int levelNumber = 1)
        {
            var tiles = new TileType[10, 3];
            for (int x = 0; x < 10; x++)
            {
                for (int y = 0; y < 3; y++)
                {
                    tiles[x, y] = (x == 0 || x == 9 || y == 0 || y == 2)
                        ? TileType.Wall
                        : TileType.Corridor;
                }
            }

            tiles[2, 1] = TileType.DataServer;
            tiles[3, 1] = TileType.AlarmSensor;
            tiles[8, 1] = TileType.ExitLocked;

            return new GeneratedMap(
                "test-alarm-sensor",
                "Test Alarm Sensor",
                10,
                3,
                tiles,
                new GridPosition(1, 1),
                new GridPosition(1, 1),
                new GridPosition(8, 1),
                [new GridPosition(7, 1)],
                [new GridPosition(7, 1)],
                5);
        }
    }

    private sealed class TestAlarmSensorWithVpnMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-alarm-sensor-vpn", "Test Alarm Sensor VPN", "Test")];

        public GeneratedMap Generate(string mapKey, int levelNumber = 1)
        {
            var tiles = new TileType[10, 3];
            for (int x = 0; x < 10; x++)
            {
                for (int y = 0; y < 3; y++)
                {
                    tiles[x, y] = (x == 0 || x == 9 || y == 0 || y == 2)
                        ? TileType.Wall
                        : TileType.Corridor;
                }
            }

            tiles[2, 1] = TileType.VpnPickup;
            tiles[3, 1] = TileType.AlarmSensor;
            tiles[8, 1] = TileType.ExitLocked;

            return new GeneratedMap(
                "test-alarm-sensor-vpn",
                "Test Alarm Sensor VPN",
                10,
                3,
                tiles,
                new GridPosition(1, 1),
                new GridPosition(1, 1),
                new GridPosition(8, 1),
                [new GridPosition(7, 1)],
                [new GridPosition(7, 1)],
                5);
        }
    }

    private sealed class TestSlowZoneMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-slow-zone", "Test Slow Zone", "Test")];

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

            tiles[2, 1] = TileType.SlowZone;
            tiles[6, 1] = TileType.ExitLocked;

            return new GeneratedMap(
                "test-slow-zone",
                "Test Slow Zone",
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

    private sealed class TestSlowZoneWithOverclockMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-slow-zone-overclock", "Test Slow Zone Overclock", "Test")];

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

            tiles[2, 1] = TileType.OverclockPickup;
            tiles[3, 1] = TileType.SlowZone;
            tiles[6, 1] = TileType.ExitLocked;

            return new GeneratedMap(
                "test-slow-zone-overclock",
                "Test Slow Zone Overclock",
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

    private sealed class TestShockTrapMapGenerator : IMapGenerator
    {
        public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
            [new MapTemplateInfo("test-shock-trap", "Test Shock Trap", "Test")];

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

            tiles[2, 1] = TileType.DataServer;
            tiles[3, 1] = TileType.ShockTrap;
            tiles[6, 1] = TileType.ExitLocked;

            return new GeneratedMap(
                "test-shock-trap",
                "Test Shock Trap",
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
