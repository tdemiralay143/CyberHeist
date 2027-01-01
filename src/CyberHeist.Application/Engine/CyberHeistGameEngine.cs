using CyberHeist.Application.Abstractions.Engine;
using CyberHeist.Application.DTOs.Engine;
using CyberHeist.Application.DTOs.Heatmap;
using CyberHeist.Application.Engine.Models;
using CyberHeist.Domain.Constants;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.Exceptions;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.Engine;

public sealed class CyberHeistGameEngine : IGameEngine
{
    private const int ServerHackScore = 250;
    private const int VpnPickupScore = 100;
    private const int EmpPickupScore = 100;
    private const int OverclockPickupScore = 200;
    private const int BonusCacheScore = 350;
    private const int ExitEscapeBonus = 500;
    private const int EmpRangeManhattan = 3;
    private const double EmpStunDurationSeconds = 3.0;
    private const double OverclockDurationSeconds = 5.0;
    private const double BonusCacheMiniVpnSeconds = 1.5;
    private const int ShockTrapPenaltyScore = 150;
    private const double ShockTrapFreezeDurationSeconds = 1.0;
    private const int AlarmSensorSearchTicks = 12;
    private const int MaxTerminalEvents = 8;
    private const double MinComboMultiplier = 1.0;
    private const double MaxComboMultiplier = 3.0;
    private const double ComboStep = 0.5;
    private const double SpawnProtectionSeconds = 3.0;
    private const int SupportedSchemaVersion = 1;

    private readonly IMapGenerator _mapGenerator;
    private readonly IBotAiController _botAiController;
    private readonly IRivalAiController _rivalAiController;

    private TileType[,] _tiles = new TileType[0, 0];
    private int _width;
    private int _height;
    private string _mapKey = "dc-alpha";
    private string _mapName = "Alfa Sunucu Salonu";
    private int _levelNumber = 1;
    private GameMode _mode = GameMode.SinglePlayer;
    private DifficultyLevel _difficulty = DifficultyLevel.Medium;
    private DifficultyLevel? _rivalDifficulty;
    private DifficultyConfig _securityConfig = DifficultyPresets.GetSecurityConfig(DifficultyLevel.Medium);
    private RivalDifficultyConfig _rivalConfig = DifficultyPresets.GetRivalConfig(DifficultyLevel.Medium);

    private GameStatus _status = GameStatus.Ready;
    private GridPosition _exitPosition;
    private int _totalServers;
    private int _serversHackedTotal;
    private bool _isExitOpen;
    private bool _showAiPaths;
    private bool _showHeatmap;
    private double _comboMultiplier = MinComboMultiplier;
    private int _alertCount;
    private double _elapsedSeconds;
    private long _tickCount;
    private string? _winnerMessage;
    private string? _statusMessage;
    private string? _secondPlayerName;

    private int CurrentChapter => DataCenterMapGenerator.GetChapterNumber(_levelNumber);
    private double ChapterScoreMultiplier => 1.0 + ((CurrentChapter - 1) * 0.10);
    private long CurrentLaserCycleTicks => _levelNumber >= 60 ? 16 : (_levelNumber >= 30 ? 18 : 20);
    private bool IsLaserActive => (_tickCount / CurrentLaserCycleTicks) % 2 == 0;
    private bool IsShockTrapActive => !IsLaserActive;

    private readonly List<PlayerAgent> _players = [];
    private readonly List<BotAgent> _bots = [];
    private readonly List<Footprint> _footprints = [];
    private readonly Dictionary<int, Direction?> _queuedInputs = [];
    private readonly Dictionary<GridPosition, int> _historicalHeatmap = [];
    private readonly Dictionary<GridPosition, int> _sessionHeatmapVisits = [];
    private readonly List<TerminalEventDto> _terminalEvents = [];
    private readonly List<string> _tickSoundCues = [];

    public CyberHeistGameEngine(
        IMapGenerator mapGenerator,
        IBotAiController botAiController,
        IRivalAiController rivalAiController)
    {
        _mapGenerator = mapGenerator ?? throw new ArgumentNullException(nameof(mapGenerator));
        _botAiController = botAiController ?? throw new ArgumentNullException(nameof(botAiController));
        _rivalAiController = rivalAiController ?? throw new ArgumentNullException(nameof(rivalAiController));

        CurrentState = BuildStateDto();
    }

    public GameStateDto CurrentState { get; private set; }

    public GameStateDto InitializeNewGame(
        NewGameRequestDto request,
        IReadOnlyList<HeatmapCellDto>? historicalHeatmap = null)
    {
        ArgumentNullException.ThrowIfNull(request);

        int clampedLevel = Math.Clamp(request.LevelNumber, 1, DataCenterMapGenerator.MaxLevel);
        var generatedMap = _mapGenerator.Generate(request.MapKey, clampedLevel);

        _mode = request.Mode;
        _difficulty = request.Difficulty;
        _rivalDifficulty = request.Mode == GameMode.VsAi
            ? (request.RivalDifficulty ?? DifficultyLevel.Medium)
            : null;
        _levelNumber = clampedLevel;
        _securityConfig = DifficultyPresets.GetForLevel(_difficulty, _levelNumber);
        _rivalConfig = DifficultyPresets.GetRivalConfig(_rivalDifficulty ?? DifficultyLevel.Medium);
        _mapKey = generatedMap.MapKey;
        _mapName = generatedMap.MapName;
        _width = generatedMap.Width;
        _height = generatedMap.Height;
        _tiles = CloneGrid(generatedMap.Tiles);
        _exitPosition = generatedMap.ExitPosition;
        _totalServers = generatedMap.TotalServers;
        _serversHackedTotal = 0;
        _isExitOpen = false;
        _comboMultiplier = MinComboMultiplier;
        _alertCount = 0;
        _elapsedSeconds = 0;
        _tickCount = 0;
        _winnerMessage = null;
        _secondPlayerName = NormalizeSecondPlayerName(_mode, request.SecondPlayerName);
        string asymOperatorLabel = _secondPlayerName ?? "Güvenlik Operatörü";
        _statusMessage = _mode == GameMode.LocalAsymmetric
            ? $"Asimetrik Operasyon: Etik Hacker (WASD) 5 sunucuyu hackleyip kaçmalı, {asymOperatorLabel} (Ok Tuşları) onu yakalamalı!"
            : "Veri merkezine sızıldı. 5 veri sunucusunu (S) hackle ve çıkışa ulaş!";
        _status = GameStatus.Running;

        _players.Clear();
        _bots.Clear();
        _footprints.Clear();
        _queuedInputs.Clear();
        _sessionHeatmapVisits.Clear();
        _terminalEvents.Clear();
        _tickSoundCues.Clear();
        LoadHistoricalHeatmap(historicalHeatmap);

        int initialEmpCharges = _difficulty == DifficultyLevel.Hard ? 0 : 1;

        _players.Add(new PlayerAgent
        {
            PlayerId = 1,
            DisplayName = "Oyuncu 1",
            Role = PlayerRole.EthicalHacker,
            Position = generatedMap.PlayerOneSpawn,
            IsAiControlled = false,
            EmpCharges = initialEmpCharges
        });

        if (_mode == GameMode.LocalTwoPlayer)
        {
            _players.Add(new PlayerAgent
            {
                PlayerId = 2,
                DisplayName = _secondPlayerName ?? "Oyuncu 2",
                Role = PlayerRole.EthicalHacker,
                Position = generatedMap.PlayerTwoSpawn,
                IsAiControlled = false,
                EmpCharges = initialEmpCharges
            });
        }
        else if (_mode == GameMode.VsAi)
        {
            _players.Add(new PlayerAgent
            {
                PlayerId = 2,
                DisplayName = "Rakip YZ",
                Role = PlayerRole.RivalHacker,
                Position = generatedMap.PlayerTwoSpawn,
                IsAiControlled = true,
                EmpCharges = initialEmpCharges
            });
        }
        else if (_mode == GameMode.LocalAsymmetric)
        {
            _players.Add(new PlayerAgent
            {
                PlayerId = 2,
                DisplayName = _secondPlayerName ?? "Güvenlik Operatörü",
                Role = PlayerRole.SecurityOperator,
                Position = generatedMap.PlayerTwoSpawn,
                IsAiControlled = false,
                EmpCharges = 0
            });
        }

        int desiredBotCount = _mode == GameMode.LocalAsymmetric
            ? _difficulty switch
            {
                DifficultyLevel.Easy => 0,
                DifficultyLevel.Medium => 1,
                DifficultyLevel.Hard => 2,
                _ => 1
            }
            : _securityConfig.BotCount;

        int botCount = Math.Min(desiredBotCount, generatedMap.BotSpawns.Count);
        for (int i = 0; i < botCount; i++)
        {
            var route = BuildBotPatrolRoute(generatedMap.PatrolWaypoints, i);
            _bots.Add(new BotAgent
            {
                BotId = i + 1,
                Name = $"SEC-BOT-{i + 1:00}",
                Position = generatedMap.BotSpawns[i],
                State = BotState.Patrol,
                PatrolRoute = route,
                PatrolPointIndex = i % Math.Max(1, route.Count)
            });
        }

        AddTerminalEvent("info", $"Operasyon başlatıldı: {_mapName} (Bölüm {_levelNumber}, {botCount} AI bot).");

        CurrentState = BuildStateDto();
        return CurrentState;
    }

    public GameStateDto RestoreFromSnapshot(
        GameStateSnapshotDto snapshot,
        IReadOnlyList<HeatmapCellDto>? historicalHeatmap = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (snapshot.SchemaVersion != SupportedSchemaVersion)
        {
            throw new DomainException($"Desteklenmeyen kayıt şema sürümü: {snapshot.SchemaVersion}.");
        }

        if (snapshot.Width <= 0 || snapshot.Height <= 0 || snapshot.FlattenedTiles.Length != snapshot.Width * snapshot.Height)
        {
            throw new DomainException("Kayıtlı harita verisi bozuk veya eksik.");
        }

        int requiredPlayers = snapshot.Mode == GameMode.SinglePlayer ? 1 : 2;
        if (snapshot.Players is null || snapshot.Players.Count < requiredPlayers)
        {
            throw new DomainException($"Kayıtlı oyun '{snapshot.Mode}' modu için en az {requiredPlayers} oyuncu içermelidir.");
        }

        if (!IsWithinBounds(snapshot.ExitX, snapshot.ExitY, snapshot.Width, snapshot.Height))
        {
            throw new DomainException("Kayıtlı çıkış kapısı koordinatı harita sınırları dışında.");
        }

        if (snapshot.Players.Any(p => !IsWithinBounds(p.X, p.Y, snapshot.Width, snapshot.Height)))
        {
            throw new DomainException("Kayıtlı oyuncu koordinatlarından biri harita sınırları dışında.");
        }

        if (snapshot.Bots is not null && snapshot.Bots.Any(b => !IsWithinBounds(b.X, b.Y, snapshot.Width, snapshot.Height)))
        {
            throw new DomainException("Kayıtlı bot koordinatlarından biri harita sınırları dışında.");
        }

        if (snapshot.Footprints is not null && snapshot.Footprints.Any(f => !IsWithinBounds(f.X, f.Y, snapshot.Width, snapshot.Height)))
        {
            throw new DomainException("Kayıtlı ayak izi koordinatlarından biri harita sınırları dışında.");
        }

        _mode = snapshot.Mode;
        _difficulty = snapshot.Difficulty;
        _rivalDifficulty = snapshot.RivalDifficulty;
        _levelNumber = Math.Clamp(snapshot.LevelNumber, 1, DataCenterMapGenerator.MaxLevel);
        _securityConfig = DifficultyPresets.GetForLevel(_difficulty, _levelNumber);
        _rivalConfig = DifficultyPresets.GetRivalConfig(_rivalDifficulty ?? DifficultyLevel.Medium);
        _mapKey = snapshot.MapKey;
        _mapName = snapshot.MapName;
        _width = snapshot.Width;
        _height = snapshot.Height;
        _tiles = UnflattenGrid(snapshot.FlattenedTiles, _width, _height);
        _exitPosition = new GridPosition(snapshot.ExitX, snapshot.ExitY);
        _totalServers = snapshot.TotalServers;
        _serversHackedTotal = snapshot.ServersHackedTotal;
        _isExitOpen = snapshot.IsExitOpen;
        _showAiPaths = snapshot.ShowAiPaths;
        _showHeatmap = snapshot.ShowHeatmap;
        _comboMultiplier = Math.Clamp(
            snapshot.ComboMultiplier <= 0 ? MinComboMultiplier : snapshot.ComboMultiplier,
            MinComboMultiplier,
            MaxComboMultiplier);
        _alertCount = Math.Max(0, snapshot.AlertCount);
        _elapsedSeconds = snapshot.ElapsedSeconds;
        _tickCount = snapshot.TickCount;
        _winnerMessage = snapshot.WinnerMessage;
        _statusMessage = snapshot.StatusMessage ?? "Kayıtlı oyun yüklendi.";
        _secondPlayerName = NormalizeSecondPlayerName(_mode, snapshot.SecondPlayerName);
        _status = snapshot.Status == GameStatus.Paused ? GameStatus.Running : snapshot.Status;

        _players.Clear();
        foreach (var p in snapshot.Players)
        {
            string defaultDisplayName = p.Role == PlayerRole.SecurityOperator
                ? "Güvenlik Operatörü"
                : p.IsAiControlled
                    ? "Rakip YZ"
                    : $"Oyuncu {p.PlayerId}";

            string resolvedDisplayName = p.PlayerId == 2 && !p.IsAiControlled && !string.IsNullOrWhiteSpace(_secondPlayerName)
                ? _secondPlayerName
                : defaultDisplayName;

            _players.Add(new PlayerAgent
            {
                PlayerId = p.PlayerId,
                DisplayName = resolvedDisplayName,
                Role = p.Role,
                Position = new GridPosition(p.X, p.Y),
                IsAiControlled = p.IsAiControlled,
                VpnRemainingSeconds = p.VpnRemainingSeconds,
                OverclockRemainingSeconds = Math.Max(0, p.OverclockRemainingSeconds),
                EmpCharges = Math.Max(0, p.EmpCharges),
                ServersHacked = p.ServersHacked,
                Score = p.Score,
                IsCaught = p.IsCaught,
                HasExited = p.HasExited
            });
        }

        _bots.Clear();
        foreach (var b in snapshot.Bots ?? [])
        {
            _bots.Add(new BotAgent
            {
                BotId = b.BotId,
                Name = b.Name,
                Position = new GridPosition(b.X, b.Y),
                State = b.State,
                TargetPosition = b.TargetX.HasValue && b.TargetY.HasValue
                    ? new GridPosition(b.TargetX.Value, b.TargetY.Value)
                    : null,
                SearchTicksRemaining = b.SearchTicksRemaining,
                PatrolPointIndex = b.PatrolPointIndex,
                StunRemainingSeconds = Math.Max(0, b.StunRemainingSeconds),
                PatrolRoute = b.PatrolRoute.Select(c => new GridPosition(c.X, c.Y)).ToList(),
                CurrentPath = b.CurrentPath.Select(c => new GridPosition(c.X, c.Y)).ToList()
            });
        }

        _footprints.Clear();
        foreach (var f in snapshot.Footprints ?? [])
        {
            _footprints.Add(new Footprint
            {
                Position = new GridPosition(f.X, f.Y),
                OwnerPlayerId = f.OwnerPlayerId,
                RemainingSeconds = f.RemainingSeconds
            });
        }

        _queuedInputs.Clear();
        _terminalEvents.Clear();
        _tickSoundCues.Clear();
        _sessionHeatmapVisits.Clear();
        foreach (var visit in snapshot.SessionHeatmapVisits)
        {
            _sessionHeatmapVisits[new GridPosition(visit.X, visit.Y)] = visit.VisitCount;
        }

        LoadHistoricalHeatmap(historicalHeatmap);
        AddTerminalEvent("info", "Kayıtlı operasyon geri yüklendi.");

        CurrentState = BuildStateDto();
        return CurrentState;
    }

    public void QueuePlayerInput(int playerId, Direction direction)
    {
        if (_status != GameStatus.Running)
        {
            return;
        }

        _queuedInputs[playerId] = direction;
    }

    public void SetPaused(bool isPaused)
    {
        if (_status is GameStatus.Won or GameStatus.Lost or GameStatus.Ready)
        {
            return;
        }

        _status = isPaused ? GameStatus.Paused : GameStatus.Running;
        _statusMessage = isPaused ? "Oyun duraklatıldı." : "Oyun devam ediyor.";
        CurrentState = BuildStateDto();
    }

    public void ToggleShowAiPaths()
    {
        _showAiPaths = !_showAiPaths;
        CurrentState = BuildStateDto();
    }

    public void ToggleShowHeatmap(bool enabled)
    {
        _showHeatmap = enabled;
        CurrentState = BuildStateDto();
    }

    public void TriggerEmp(int playerIndex)
    {
        if (_status != GameStatus.Running || playerIndex < 0 || playerIndex >= _players.Count)
        {
            return;
        }

        var player = _players[playerIndex];
        if (!player.IsActive || player.Role == PlayerRole.SecurityOperator || player.EmpCharges <= 0)
        {
            return;
        }

        player.EmpCharges--;

        int stunnedCount = 0;
        foreach (var bot in _bots)
        {
            if (bot.Position.ManhattanDistance(player.Position) <= EmpRangeManhattan)
            {
                bot.StunRemainingSeconds = EmpStunDurationSeconds;
                bot.CurrentPath.Clear();
                stunnedCount++;
            }
        }

        _tickSoundCues.Clear();
        AddSoundCue("emp");
        if (stunnedCount > 0)
        {
            _statusMessage = $"⚡ EMP Şoku! {stunnedCount} güvenlik botu {EmpStunDurationSeconds:0.0} sn sersemletildi.";
            AddTerminalEvent("warning", $"⚡ EMP Şoku! {stunnedCount} bot {EmpStunDurationSeconds:0.0} sn devre dışı bırakıldı.");
        }
        else
        {
            _statusMessage = "⚡ EMP Şoku tetiklendi ancak menzilde bot yoktu.";
            AddTerminalEvent("warning", "⚡ EMP Şoku tetiklendi (menzilde bot yok).");
        }

        CurrentState = BuildStateDto();
    }

    public GameStateDto StepTick(double deltaSeconds)
    {
        if (_status != GameStatus.Running)
        {
            return CurrentState;
        }

        _tickSoundCues.Clear();

        double safeDelta = Math.Clamp(deltaSeconds, 0.01, 1.0);
        _tickCount++;
        _elapsedSeconds += safeDelta;

        UpdateTimersAndFootprints(safeDelta);
        bool anyPlayerMoved = ProcessPlayerMoves();
        CheckBotCollisions();

        if (_status == GameStatus.Running)
        {
            ProcessBots();
            CheckBotCollisions();
        }

        if (_status == GameStatus.Running)
        {
            EvaluateEndConditions();
        }

        if (anyPlayerMoved && _tickSoundCues.Count == 0)
        {
            AddSoundCue("step");
        }

        CurrentState = BuildStateDto();
        return CurrentState;
    }

    public GameStateSnapshotDto CreateSnapshot()
    {
        return new GameStateSnapshotDto
        {
            SchemaVersion = SupportedSchemaVersion,
            Status = _status,
            Mode = _mode,
            Difficulty = _difficulty,
            RivalDifficulty = _rivalDifficulty,
            LevelNumber = _levelNumber,
            MapKey = _mapKey,
            MapName = _mapName,
            Width = _width,
            Height = _height,
            FlattenedTiles = FlattenGrid(_tiles, _width, _height),
            ExitX = _exitPosition.X,
            ExitY = _exitPosition.Y,
            TotalServers = _totalServers,
            ServersHackedTotal = _serversHackedTotal,
            IsExitOpen = _isExitOpen,
            ShowAiPaths = _showAiPaths,
            ShowHeatmap = _showHeatmap,
            ComboMultiplier = _comboMultiplier,
            AlertCount = _alertCount,
            IsLaserActive = IsLaserActive,
            ElapsedSeconds = _elapsedSeconds,
            TickCount = _tickCount,
            WinnerMessage = _winnerMessage,
            StatusMessage = _statusMessage,
            SecondPlayerName = _secondPlayerName,
            Players = _players.Select(p => new PlayerSnapshotDto
            {
                PlayerId = p.PlayerId,
                Role = p.Role,
                X = p.Position.X,
                Y = p.Position.Y,
                IsAiControlled = p.IsAiControlled,
                VpnRemainingSeconds = p.VpnRemainingSeconds,
                OverclockRemainingSeconds = p.OverclockRemainingSeconds,
                EmpCharges = p.EmpCharges,
                ServersHacked = p.ServersHacked,
                Score = p.Score,
                IsCaught = p.IsCaught,
                HasExited = p.HasExited
            }).ToList(),
            Bots = _bots.Select(b => new BotSnapshotDto
            {
                BotId = b.BotId,
                Name = b.Name,
                X = b.Position.X,
                Y = b.Position.Y,
                State = b.State,
                TargetX = b.TargetPosition?.X,
                TargetY = b.TargetPosition?.Y,
                SearchTicksRemaining = b.SearchTicksRemaining,
                PatrolPointIndex = b.PatrolPointIndex,
                StunRemainingSeconds = b.StunRemainingSeconds,
                PatrolRoute = b.PatrolRoute.Select(c => new GridCoordSnapshotDto { X = c.X, Y = c.Y }).ToList(),
                CurrentPath = b.CurrentPath.Select(c => new GridCoordSnapshotDto { X = c.X, Y = c.Y }).ToList()
            }).ToList(),
            Footprints = _footprints.Select(f => new FootprintSnapshotDto
            {
                X = f.Position.X,
                Y = f.Position.Y,
                OwnerPlayerId = f.OwnerPlayerId,
                RemainingSeconds = f.RemainingSeconds
            }).ToList(),
            SessionHeatmapVisits = _sessionHeatmapVisits
                .Select(kvp => new HeatmapVisitSnapshotDto
                {
                    X = kvp.Key.X,
                    Y = kvp.Key.Y,
                    VisitCount = kvp.Value
                }).ToList()
        };
    }

    public IReadOnlyList<HeatmapCellDto> DrainSessionHeatmapVisits()
    {
        var result = _sessionHeatmapVisits
            .Select(kvp => new HeatmapCellDto(kvp.Key.X, kvp.Key.Y, kvp.Value))
            .ToList();

        _sessionHeatmapVisits.Clear();
        return result;
    }

    private void UpdateTimersAndFootprints(double deltaSeconds)
    {
        foreach (var player in _players)
        {
            if (player.VpnRemainingSeconds > 0)
            {
                player.VpnRemainingSeconds = Math.Max(0, player.VpnRemainingSeconds - deltaSeconds);
            }

            if (player.OverclockRemainingSeconds > 0)
            {
                player.OverclockRemainingSeconds = Math.Max(0, player.OverclockRemainingSeconds - deltaSeconds);
            }

            if (player.ShockFreezeRemainingSeconds > 0)
            {
                player.ShockFreezeRemainingSeconds = Math.Max(0, player.ShockFreezeRemainingSeconds - deltaSeconds);
            }
        }

        foreach (var bot in _bots)
        {
            if (bot.StunRemainingSeconds > 0)
            {
                bot.StunRemainingSeconds = Math.Max(0, bot.StunRemainingSeconds - deltaSeconds);
            }
        }

        for (int i = _footprints.Count - 1; i >= 0; i--)
        {
            _footprints[i].RemainingSeconds -= deltaSeconds;
            if (_footprints[i].RemainingSeconds <= 0)
            {
                _footprints.RemoveAt(i);
            }
        }
    }

    private bool ProcessPlayerMoves()
    {
        bool anyPlayerMoved = false;

        foreach (var player in _players)
        {
            if (!player.IsActive)
            {
                continue;
            }

            if (player.IsShockFrozen)
            {
                if (!player.IsAiControlled && _queuedInputs.ContainsKey(player.PlayerId))
                {
                    _queuedInputs[player.PlayerId] = null;
                }

                continue;
            }

            Direction? moveDirection = null;

            if (player.IsAiControlled)
            {
                if (_tickCount % Math.Max(1, _rivalConfig.MoveIntervalTicks) == 0)
                {
                    moveDirection = _rivalAiController.DecideNextMove(
                        player,
                        _tiles,
                        _bots,
                        _exitPosition,
                        _isExitOpen,
                        _rivalConfig,
                        IsLaserActive);
                }
            }
            else if (_queuedInputs.TryGetValue(player.PlayerId, out var queued))
            {
                moveDirection = queued;
                _queuedInputs[player.PlayerId] = null;
            }

            if (!moveDirection.HasValue)
            {
                continue;
            }

            if (player.SlowSkipTicks > 0)
            {
                if (player.IsOverclockActive)
                {
                    player.SlowSkipTicks = 0;
                }
                else
                {
                    player.SlowSkipTicks--;
                    continue;
                }
            }

            var target = player.Position.Move(moveDirection.Value);
            if (!IsWalkable(target))
            {
                continue;
            }

            var previousPos = player.Position;
            var previousTile = _tiles[previousPos.X, previousPos.Y];
            player.Position = target;
            anyPlayerMoved = true;

            if (!player.IsVpnActive && player.Role != PlayerRole.SecurityOperator)
            {
                AddOrRefreshFootprint(previousPos, player.PlayerId);
            }

            if (player.PlayerId == 1)
            {
                _sessionHeatmapVisits[target] = _sessionHeatmapVisits.TryGetValue(target, out int count)
                    ? count + 1
                    : 1;
            }

            HandleTileInteraction(player, target, previousTile);
        }

        return anyPlayerMoved;
    }

    private void HandleTileInteraction(PlayerAgent player, GridPosition pos, TileType previousTile)
    {
        var tile = _tiles[pos.X, pos.Y];
        string playerLabel = GetPlayerLabel(player);

        if (tile == TileType.Portal)
        {
            var linkedPortal = FindLinkedPortal(pos);
            if (linkedPortal.HasValue)
            {
                player.Position = linkedPortal.Value;
                if (player.PlayerId == 1)
                {
                    _sessionHeatmapVisits[linkedPortal.Value] = _sessionHeatmapVisits.TryGetValue(linkedPortal.Value, out int count)
                        ? count + 1
                        : 1;
                }

                _statusMessage = $"🌀 {playerLabel} Siber Portal ile ışınlandı!";
                AddSoundCue("portal");
                AddTerminalEvent("info", $"🌀 {playerLabel} Siber Portal ile ışınlandı!");
            }

            return;
        }

        if (player.Role == PlayerRole.SecurityOperator)
        {
            return;
        }

        switch (tile)
        {
            case TileType.DataServer:
                _tiles[pos.X, pos.Y] = TileType.HackedServer;
                player.ServersHacked++;
                int awardedScore = (int)Math.Round(ServerHackScore * _comboMultiplier * ChapterScoreMultiplier);
                player.Score += awardedScore;
                _serversHackedTotal++;
                _comboMultiplier = Math.Min(MaxComboMultiplier, Math.Round(_comboMultiplier + ComboStep, 1));
                AddSoundCue("hack");

                if (_serversHackedTotal >= _totalServers && !_isExitOpen)
                {
                    _isExitOpen = true;
                    _tiles[_exitPosition.X, _exitPosition.Y] = TileType.ExitOpen;
                    _statusMessage = "Tüm sunucular hacklendi! Çıkış kapısı (E) açıldı!";
                    AddSoundCue("exit_open");
                    AddTerminalEvent("success", "🔓 Tüm 5 sunucu hacklendi! Çıkış kapısı (E) açıldı!");
                }
                else
                {
                    _statusMessage = $"{playerLabel} bir veri sunucusunu hackledi ({_serversHackedTotal}/{_totalServers}).";
                    AddTerminalEvent("success", $"💾 {playerLabel} sunucu hackledi (+{awardedScore} puan, Kombo x{_comboMultiplier:0.0}).");
                }
                break;

            case TileType.VpnPickup:
                _tiles[pos.X, pos.Y] = TileType.Corridor;
                player.VpnRemainingSeconds = _securityConfig.VpnDurationSeconds;
                player.Score += VpnPickupScore;
                _statusMessage = $"{playerLabel} VPN Maskesi aldı ({_securityConfig.VpnDurationSeconds:0} sn görünmezlik)!";
                AddSoundCue("vpn");
                AddTerminalEvent("info", $"🛡️ {playerLabel} VPN Maskesi aldı ({_securityConfig.VpnDurationSeconds:0} sn).");
                break;

            case TileType.EmpPickup:
                _tiles[pos.X, pos.Y] = TileType.Corridor;
                player.EmpCharges++;
                player.Score += EmpPickupScore;
                _statusMessage = $"{playerLabel} EMP hücresi aldı (Toplam EMP: {player.EmpCharges})!";
                AddSoundCue("emp");
                AddTerminalEvent("info", $"⚡ {playerLabel} EMP hücresi topladı (Yük: {player.EmpCharges}).");
                break;

            case TileType.OverclockPickup:
                _tiles[pos.X, pos.Y] = TileType.Corridor;
                player.OverclockRemainingSeconds = OverclockDurationSeconds;
                player.Score += OverclockPickupScore;
                _comboMultiplier = Math.Min(MaxComboMultiplier, Math.Round(_comboMultiplier + ComboStep, 1));
                _statusMessage = $"⚡ {playerLabel} Turbo Overclock aldı (+{OverclockPickupScore} puan, Kombo x{_comboMultiplier:0.0})!";
                AddSoundCue("overclock");
                AddTerminalEvent("success", $"⚡ {playerLabel} Turbo Overclock aktifleştirdi (+{OverclockPickupScore} puan, {OverclockDurationSeconds:0} sn).");
                break;

            case TileType.BonusCache:
                _tiles[pos.X, pos.Y] = TileType.Corridor;
                player.Score += BonusCacheScore;
                player.VpnRemainingSeconds = Math.Max(player.VpnRemainingSeconds, BonusCacheMiniVpnSeconds);
                _statusMessage = $"💎 {playerLabel} Şifreli Veri Kasasını kırdı (+{BonusCacheScore} puan, {BonusCacheMiniVpnSeconds:0.0} sn mini-gizlilik)!";
                AddSoundCue("bonus_cache");
                AddTerminalEvent("success", "💎 Şifreli Veri Kasası kırıldı (+350 puan)!");
                break;

            case TileType.AlarmSensor:
                if (!player.IsVpnActive)
                {
                    AddSoundCue("alert");
                    _alertCount++;
                    _comboMultiplier = MinComboMultiplier;

                    var nearestBot = _bots
                        .Where(b => !b.IsStunned)
                        .OrderBy(b => b.Position.ManhattanDistance(pos))
                        .FirstOrDefault()
                        ?? _bots.OrderBy(b => b.Position.ManhattanDistance(pos)).FirstOrDefault();

                    if (nearestBot is not null)
                    {
                        nearestBot.State = BotState.Suspicious;
                        nearestBot.TargetPosition = pos;
                        nearestBot.SearchTicksRemaining = Math.Max(nearestBot.SearchTicksRemaining, AlarmSensorSearchTicks);
                    }

                    _statusMessage = "📷 Hareket sensörü tetiklendi! En yakın bot bölgeye yöneldi.";
                    AddTerminalEvent("danger", "📷 Hareket sensörü tetiklendi! En yakın bot bölgeye yöneldi.");
                }
                break;

            case TileType.SlowZone:
                if (!player.IsOverclockActive)
                {
                    player.SlowSkipTicks = 1;
                    if (previousTile != TileType.SlowZone)
                    {
                        _statusMessage = $"🧊 {playerLabel} Firewall yavaşlatma ağına girdi!";
                        AddTerminalEvent("warning", "🧊 Firewall yavaşlatma ağı! Hareket hızı düştü.");
                    }
                }
                break;

            case TileType.ShockTrap:
                if (IsShockTrapActive)
                {
                    player.Score = Math.Max(0, player.Score - ShockTrapPenaltyScore);
                    player.ShockFreezeRemainingSeconds = ShockTrapFreezeDurationSeconds;
                    AddSoundCue("emp");
                    _statusMessage = "⚡ Elektro-şok tuzağı! (-150 puan, 1 sn şok)";
                    AddTerminalEvent("danger", "⚡ Elektro-şok tuzağı! (-150 puan, 1 sn şok)");
                }
                break;

            case TileType.ExitOpen:
                player.HasExited = true;
                player.Score += ExitEscapeBonus;
                break;
        }
    }

    private GridPosition? FindLinkedPortal(GridPosition currentPortal)
    {
        var portals = new List<GridPosition>(2);
        for (int y = 0; y < _height; y++)
        {
            for (int x = 0; x < _width; x++)
            {
                if (_tiles[x, y] == TileType.Portal)
                {
                    portals.Add(new GridPosition(x, y));
                }
            }
        }

        if (portals.Count != 2)
        {
            return null;
        }

        return portals[0] == currentPortal ? portals[1] : portals[0];
    }

    private void ProcessBots()
    {
        bool shouldMove = _tickCount % Math.Max(1, _securityConfig.BotMoveIntervalTicks) == 0;
        bool isSpawnProtectionActive = _elapsedSeconds < SpawnProtectionSeconds;

        foreach (var bot in _bots)
        {
            var previousState = bot.State;

            _botAiController.UpdateBot(
                bot,
                _tiles,
                _players,
                _footprints,
                _historicalHeatmap,
                _securityConfig,
                shouldMove,
                IsLaserActive,
                isSpawnProtectionActive);

            if (previousState != BotState.Chase && bot.State == BotState.Chase)
            {
                _alertCount++;
                _comboMultiplier = MinComboMultiplier;
                AddSoundCue("alert");
                AddTerminalEvent("danger", $"🚨 {bot.Name} ALARM! Takip (Chase) moduna geçti — Kombo sıfırlandı.");
            }
            else if (previousState == BotState.Patrol && bot.State == BotState.Suspicious)
            {
                AddTerminalEvent("warning", $"⚠ {bot.Name} şüpheli iz algıladı (Suspicious).");
            }
        }
    }

    private void CheckBotCollisions()
    {
        foreach (var player in _players)
        {
            if (!player.IsActive || player.Role == PlayerRole.SecurityOperator)
            {
                continue;
            }

            foreach (var bot in _bots)
            {
                if (bot.IsStunned)
                {
                    continue;
                }

                if (bot.Position == player.Position)
                {
                    player.IsCaught = true;
                    string playerLabel = GetPlayerLabel(player);
                    _statusMessage = $"{playerLabel}, {bot.Name} güvenlik botu tarafından yakalandı!";
                    AddTerminalEvent("danger", $"🚨 {playerLabel}, {bot.Name} tarafından yakalandı!");
                    AddSoundCue("lose");
                    break;
                }
            }
        }

        if (_mode == GameMode.LocalAsymmetric && _players.Count >= 2)
        {
            var hacker = _players[0];
            var securityOperator = _players[1];
            string operatorLabel = string.IsNullOrWhiteSpace(securityOperator.DisplayName)
                ? "Güvenlik Operatörü"
                : securityOperator.DisplayName;

            if (hacker.IsActive && securityOperator.IsActive && hacker.Position == securityOperator.Position)
            {
                hacker.IsCaught = true;
                _statusMessage = $"{operatorLabel}, Etik Hacker'ı fiziksel temasla yakaladı!";
                AddTerminalEvent("danger", $"🚨 {operatorLabel} Etik Hacker'ı yakaladı!");
                AddSoundCue("lose");
            }
        }
    }

    private void EvaluateEndConditions()
    {
        if (_mode == GameMode.SinglePlayer)
        {
            var p1 = _players[0];
            if (p1.HasExited)
            {
                _status = GameStatus.Won;
                _winnerMessage = $"Tebrikler! Veri merkezinden {p1.Score} puanla kaçtın!";
                AddSoundCue("win");
                AddTerminalEvent("success", $"🏆 Görev tamamlandı! Skor: {p1.Score} puan.");
            }
            else if (p1.IsCaught)
            {
                _status = GameStatus.Lost;
                _winnerMessage = "Güvenlik botları seni yakaladı! Görev başarısız.";
                AddSoundCue("lose");
            }

            return;
        }

        if (_mode == GameMode.LocalAsymmetric)
        {
            var hacker = _players[0];
            string operatorLabel = _players.Count >= 2 && !string.IsNullOrWhiteSpace(_players[1].DisplayName)
                ? _players[1].DisplayName
                : "Güvenlik Operatörü";

            if (hacker.HasExited)
            {
                _status = GameStatus.Won;
                _winnerMessage = $"Etik Hacker 5 sunucuyu hackleyip çıkışa ulaştı ve kazandı! ({hacker.Score} puan)";
                AddSoundCue("win");
                AddTerminalEvent("success", $"🏆 Etik Hacker kaçtı! Skor: {hacker.Score} puan.");
            }
            else if (hacker.IsCaught)
            {
                _status = GameStatus.Lost;
                _winnerMessage = $"{operatorLabel} kazandı! Etik Hacker yakalandı.";
                AddSoundCue("lose");
            }

            return;
        }

        var playerOne = _players[0];
        var playerTwo = _players[1];

        if (playerOne.HasExited || playerTwo.HasExited)
        {
            ResolveCompetitiveWinner(playerOne, playerTwo);
            AddSoundCue(_status == GameStatus.Won ? "win" : "lose");
            AddTerminalEvent(_status == GameStatus.Won ? "success" : "danger", _winnerMessage ?? "Operasyon tamamlandı.");
            return;
        }

        if (playerOne.IsCaught && playerTwo.IsCaught)
        {
            _status = GameStatus.Lost;
            _winnerMessage = "Her iki hacker da güvenlik botlarına yakalandı!";
            AddSoundCue("lose");
            return;
        }

        if (_mode == GameMode.VsAi && playerOne.IsCaught)
        {
            _status = GameStatus.Lost;
            _winnerMessage = "Güvenlik botları seni yakaladı! Rakip YZ kazandı.";
            AddSoundCue("lose");
        }
    }

    private void ResolveCompetitiveWinner(PlayerAgent p1, PlayerAgent p2)
    {
        string p2Label = !string.IsNullOrWhiteSpace(p2.DisplayName)
            ? p2.DisplayName
            : (_mode == GameMode.VsAi ? "Rakip YZ" : "Oyuncu 2");

        if (p1.HasExited && !p2.HasExited)
        {
            if (p1.ServersHacked >= p2.ServersHacked)
            {
                _status = GameStatus.Won;
                _winnerMessage = $"Oyuncu 1 çıkışa ulaştı ve kazandı! (P1: {p1.ServersHacked} sunucu / {p1.Score} puan vs {p2Label}: {p2.ServersHacked} sunucu / {p2.Score} puan)";
            }
            else
            {
                _status = _mode == GameMode.VsAi ? GameStatus.Lost : GameStatus.Won;
                _winnerMessage = $"Oyuncu 1 çıkışa ilk ulaştı ancak {p2Label} daha fazla sunucu hackledi! ({p2Label}: {p2.ServersHacked} vs P1: {p1.ServersHacked})";
            }

            return;
        }

        if (p2.HasExited && !p1.HasExited)
        {
            if (p2.ServersHacked >= p1.ServersHacked)
            {
                _status = _mode == GameMode.VsAi ? GameStatus.Lost : GameStatus.Won;
                _winnerMessage = $"{p2Label} çıkışa ulaştı ve kazandı! ({p2Label}: {p2.ServersHacked} sunucu / {p2.Score} puan vs P1: {p1.ServersHacked} sunucu / {p1.Score} puan)";
            }
            else
            {
                _status = GameStatus.Won;
                _winnerMessage = $"{p2Label} çıkışa ulaştı ancak Oyuncu 1 daha fazla veri topladığı için kazandı! (P1: {p1.ServersHacked} vs {p2Label}: {p2.ServersHacked})";
            }

            return;
        }

        if (p1.Score >= p2.Score)
        {
            _status = GameStatus.Won;
            _winnerMessage = $"Foto-finiş! Oyuncu 1 yüksek skorla kazandı ({p1.Score} - {p2.Score}).";
        }
        else
        {
            _status = _mode == GameMode.VsAi ? GameStatus.Lost : GameStatus.Won;
            _winnerMessage = $"Foto-finiş! {p2Label} yüksek skorla kazandı ({p2.Score} - {p1.Score}).";
        }
    }

    private void AddOrRefreshFootprint(GridPosition pos, int ownerPlayerId)
    {
        var existing = _footprints.FirstOrDefault(f => f.Position == pos && f.OwnerPlayerId == ownerPlayerId);
        if (existing is not null)
        {
            existing.RemainingSeconds = _securityConfig.FootprintTtlSeconds;
            return;
        }

        _footprints.Add(new Footprint
        {
            Position = pos,
            OwnerPlayerId = ownerPlayerId,
            RemainingSeconds = _securityConfig.FootprintTtlSeconds
        });
    }

    private bool IsWalkable(GridPosition pos)
    {
        if (pos.X < 0 || pos.X >= _width || pos.Y < 0 || pos.Y >= _height)
        {
            return false;
        }

        var tile = _tiles[pos.X, pos.Y];
        if (tile == TileType.Wall)
        {
            return false;
        }

        if (tile == TileType.LaserBarrier && IsLaserActive)
        {
            return false;
        }

        return true;
    }

    private void LoadHistoricalHeatmap(IReadOnlyList<HeatmapCellDto>? historicalHeatmap)
    {
        _historicalHeatmap.Clear();
        if (historicalHeatmap is null)
        {
            return;
        }

        foreach (var cell in historicalHeatmap)
        {
            if (cell.VisitCount > 0)
            {
                _historicalHeatmap[new GridPosition(cell.X, cell.Y)] = cell.VisitCount;
            }
        }
    }

    private static List<GridPosition> BuildBotPatrolRoute(IReadOnlyList<GridPosition> waypoints, int botIndex)
    {
        if (waypoints.Count == 0)
        {
            return [];
        }

        var rotated = new List<GridPosition>(waypoints.Count);
        int offset = (botIndex * 2) % waypoints.Count;

        for (int i = 0; i < waypoints.Count; i++)
        {
            rotated.Add(waypoints[(i + offset) % waypoints.Count]);
        }

        return rotated;
    }

    private GameStateDto BuildStateDto()
    {
        return new GameStateDto(
            Status: _status,
            Mode: _mode,
            Difficulty: _difficulty,
            RivalDifficulty: _rivalDifficulty,
            LevelNumber: _levelNumber,
            MapKey: _mapKey,
            MapName: _mapName,
            Width: _width,
            Height: _height,
            Tiles: CloneGrid(_tiles),
            Players: _players.Select(p => new PlayerRenderDto(
                p.PlayerId,
                p.Role,
                p.Position,
                p.IsAiControlled,
                p.IsVpnActive,
                p.VpnRemainingSeconds,
                p.ServersHacked,
                p.Score,
                p.IsCaught,
                p.HasExited,
                p.EmpCharges,
                p.OverclockRemainingSeconds,
                p.DisplayName)).ToList(),
            Bots: _bots.Select(b => new BotRenderDto(
                b.BotId,
                b.Name,
                b.Position,
                b.State,
                b.TargetPosition,
                b.CurrentPath.ToList(),
                b.StunRemainingSeconds)).ToList(),
            Footprints: _footprints.Select(f => new FootprintRenderDto(
                f.Position,
                f.OwnerPlayerId,
                f.RemainingSeconds)).ToList(),
            ServersHackedTotal: _serversHackedTotal,
            TotalServers: _totalServers,
            IsExitOpen: _isExitOpen,
            ShowAiPaths: _showAiPaths,
            ElapsedSeconds: _elapsedSeconds,
            TickCount: _tickCount,
            WinnerMessage: _winnerMessage,
            StatusMessage: _statusMessage,
            ShowHeatmap: _showHeatmap,
            ActiveHeatmap: BuildActiveHeatmap(),
            ComboMultiplier: _comboMultiplier,
            AlertCount: _alertCount,
            IsRedAlert: _bots.Any(b => b.State == BotState.Chase),
            MissionRank: CalculateMissionRank(),
            TerminalEvents: _terminalEvents.ToList(),
            TickSoundCues: _tickSoundCues.ToList(),
            IsLaserActive: IsLaserActive,
            SecondPlayerName: _secondPlayerName,
            MaxVpnDurationSeconds: _securityConfig.VpnDurationSeconds,
            IsShockActive: IsShockTrapActive);
    }

    private static string GetPlayerLabel(PlayerAgent player) =>
        !string.IsNullOrWhiteSpace(player.DisplayName)
            ? player.DisplayName
            : $"Oyuncu {player.PlayerId}";

    private static string? NormalizeSecondPlayerName(GameMode mode, string? rawName)
    {
        if (mode is not (GameMode.LocalTwoPlayer or GameMode.LocalAsymmetric))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(rawName))
        {
            return null;
        }

        string trimmed = rawName.Trim();
        return trimmed.Length > 50 ? trimmed[..50] : trimmed;
    }

    private IReadOnlyList<HeatmapCellDto> BuildActiveHeatmap()
    {
        if (_historicalHeatmap.Count == 0 && _sessionHeatmapVisits.Count == 0)
        {
            return [];
        }

        var merged = new Dictionary<GridPosition, int>(_historicalHeatmap);
        foreach (var kvp in _sessionHeatmapVisits)
        {
            merged[kvp.Key] = merged.TryGetValue(kvp.Key, out int existing)
                ? existing + kvp.Value
                : kvp.Value;
        }

        return merged
            .Select(kvp => new HeatmapCellDto(kvp.Key.X, kvp.Key.Y, kvp.Value))
            .ToList();
    }

    private string CalculateMissionRank()
    {
        if (_status is not (GameStatus.Won or GameStatus.Lost))
        {
            return "-";
        }

        if (_status == GameStatus.Lost)
        {
            return "F";
        }

        if (_alertCount == 0 && _elapsedSeconds <= 60.0 && _comboMultiplier >= 2.5)
        {
            return "S+";
        }

        if (_alertCount <= 1 && _elapsedSeconds <= 90.0)
        {
            return "A";
        }

        if (_alertCount <= 3 && _elapsedSeconds <= 150.0)
        {
            return "B";
        }

        return "C";
    }

    private void AddTerminalEvent(string severity, string message)
    {
        var ts = TimeSpan.FromSeconds(Math.Max(0, _elapsedSeconds));
        string formattedTime = $"{(int)ts.TotalMinutes:00}:{ts.Seconds:00}";
        _terminalEvents.Insert(0, new TerminalEventDto(formattedTime, severity, message));

        if (_terminalEvents.Count > MaxTerminalEvents)
        {
            _terminalEvents.RemoveRange(MaxTerminalEvents, _terminalEvents.Count - MaxTerminalEvents);
        }
    }

    private void AddSoundCue(string cue)
    {
        if (!_tickSoundCues.Contains(cue))
        {
            _tickSoundCues.Add(cue);
        }
    }

    private static TileType[,] CloneGrid(TileType[,] source)
    {
        int w = source.GetLength(0);
        int h = source.GetLength(1);
        var clone = new TileType[w, h];
        Array.Copy(source, clone, source.Length);
        return clone;
    }

    private static int[] FlattenGrid(TileType[,] grid, int width, int height)
    {
        var flat = new int[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                flat[(y * width) + x] = (int)grid[x, y];
            }
        }

        return flat;
    }

    private static bool IsWithinBounds(int x, int y, int width, int height) =>
        x >= 0 && x < width && y >= 0 && y < height;

    private static TileType[,] UnflattenGrid(int[] flat, int width, int height)
    {
        var grid = new TileType[width, height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int rawValue = flat[(y * width) + x];
                if (!Enum.IsDefined(typeof(TileType), rawValue))
                {
                    throw new DomainException($"Kayıtlı haritada geçersiz hücre değeri bulundu: {rawValue}.");
                }

                grid[x, y] = (TileType)rawValue;
            }
        }

        return grid;
    }
}
