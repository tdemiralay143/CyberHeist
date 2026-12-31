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
    private const int ExitEscapeBonus = 500;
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
    private double _elapsedSeconds;
    private long _tickCount;
    private string? _winnerMessage;
    private string? _statusMessage;

    private readonly List<PlayerAgent> _players = [];
    private readonly List<BotAgent> _bots = [];
    private readonly List<Footprint> _footprints = [];
    private readonly Dictionary<int, Direction?> _queuedInputs = [];
    private readonly Dictionary<GridPosition, int> _historicalHeatmap = [];
    private readonly Dictionary<GridPosition, int> _sessionHeatmapVisits = [];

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

        var generatedMap = _mapGenerator.Generate(request.MapKey, request.LevelNumber);

        _mode = request.Mode;
        _difficulty = request.Difficulty;
        _rivalDifficulty = request.Mode == GameMode.VsAi
            ? (request.RivalDifficulty ?? DifficultyLevel.Medium)
            : null;
        _securityConfig = DifficultyPresets.GetSecurityConfig(_difficulty);
        _rivalConfig = DifficultyPresets.GetRivalConfig(_rivalDifficulty ?? DifficultyLevel.Medium);
        _levelNumber = Math.Max(1, request.LevelNumber);
        _mapKey = generatedMap.MapKey;
        _mapName = generatedMap.MapName;
        _width = generatedMap.Width;
        _height = generatedMap.Height;
        _tiles = CloneGrid(generatedMap.Tiles);
        _exitPosition = generatedMap.ExitPosition;
        _totalServers = generatedMap.TotalServers;
        _serversHackedTotal = 0;
        _isExitOpen = false;
        _elapsedSeconds = 0;
        _tickCount = 0;
        _winnerMessage = null;
        _statusMessage = "Veri merkezine sızıldı. 5 veri sunucusunu (S) hackle ve çıkışa ulaş!";
        _status = GameStatus.Running;

        _players.Clear();
        _bots.Clear();
        _footprints.Clear();
        _queuedInputs.Clear();
        _sessionHeatmapVisits.Clear();
        LoadHistoricalHeatmap(historicalHeatmap);

        _players.Add(new PlayerAgent
        {
            PlayerId = 1,
            Role = PlayerRole.EthicalHacker,
            Position = generatedMap.PlayerOneSpawn,
            IsAiControlled = false
        });

        if (_mode == GameMode.LocalTwoPlayer)
        {
            _players.Add(new PlayerAgent
            {
                PlayerId = 2,
                Role = PlayerRole.EthicalHacker,
                Position = generatedMap.PlayerTwoSpawn,
                IsAiControlled = false
            });
        }
        else if (_mode == GameMode.VsAi)
        {
            _players.Add(new PlayerAgent
            {
                PlayerId = 2,
                Role = PlayerRole.RivalHacker,
                Position = generatedMap.PlayerTwoSpawn,
                IsAiControlled = true
            });
        }

        int botCount = Math.Min(_securityConfig.BotCount, generatedMap.BotSpawns.Count);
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

        if (snapshot.Footprints is not null && snapshot.Footprints.Any(f => !IsWithinBounds(f.X, f.Y, snapshot.Width, snapshot.Height)))
        {
            throw new DomainException("Kayıtlı ayak izi koordinatlarından biri harita sınırları dışında.");
        }

        _mode = snapshot.Mode;
        _difficulty = snapshot.Difficulty;
        _rivalDifficulty = snapshot.RivalDifficulty;
        _securityConfig = DifficultyPresets.GetSecurityConfig(_difficulty);
        _rivalConfig = DifficultyPresets.GetRivalConfig(_rivalDifficulty ?? DifficultyLevel.Medium);
        _levelNumber = snapshot.LevelNumber;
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
        _elapsedSeconds = snapshot.ElapsedSeconds;
        _tickCount = snapshot.TickCount;
        _winnerMessage = snapshot.WinnerMessage;
        _statusMessage = snapshot.StatusMessage ?? "Kayıtlı oyun yüklendi.";
        _status = snapshot.Status == GameStatus.Paused ? GameStatus.Running : snapshot.Status;

        _players.Clear();
        foreach (var p in snapshot.Players)
        {
            _players.Add(new PlayerAgent
            {
                PlayerId = p.PlayerId,
                Role = p.Role,
                Position = new GridPosition(p.X, p.Y),
                IsAiControlled = p.IsAiControlled,
                VpnRemainingSeconds = p.VpnRemainingSeconds,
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
        _sessionHeatmapVisits.Clear();
        foreach (var visit in snapshot.SessionHeatmapVisits)
        {
            _sessionHeatmapVisits[new GridPosition(visit.X, visit.Y)] = visit.VisitCount;
        }

        LoadHistoricalHeatmap(historicalHeatmap);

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

    public GameStateDto StepTick(double deltaSeconds)
    {
        if (_status != GameStatus.Running)
        {
            return CurrentState;
        }

        double safeDelta = Math.Clamp(deltaSeconds, 0.01, 1.0);
        _tickCount++;
        _elapsedSeconds += safeDelta;

        UpdateTimersAndFootprints(safeDelta);
        ProcessPlayerMoves();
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
            ElapsedSeconds = _elapsedSeconds,
            TickCount = _tickCount,
            WinnerMessage = _winnerMessage,
            StatusMessage = _statusMessage,
            Players = _players.Select(p => new PlayerSnapshotDto
            {
                PlayerId = p.PlayerId,
                Role = p.Role,
                X = p.Position.X,
                Y = p.Position.Y,
                IsAiControlled = p.IsAiControlled,
                VpnRemainingSeconds = p.VpnRemainingSeconds,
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

    private void ProcessPlayerMoves()
    {
        foreach (var player in _players)
        {
            if (!player.IsActive)
            {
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
                        _rivalConfig);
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

            var target = player.Position.Move(moveDirection.Value);
            if (!IsWalkable(target))
            {
                continue;
            }

            var previousPos = player.Position;
            player.Position = target;

            if (!player.IsVpnActive)
            {
                AddOrRefreshFootprint(previousPos, player.PlayerId);
            }

            if (player.PlayerId == 1)
            {
                _sessionHeatmapVisits[target] = _sessionHeatmapVisits.TryGetValue(target, out int count)
                    ? count + 1
                    : 1;
            }

            HandleTileInteraction(player, target);
        }
    }

    private void HandleTileInteraction(PlayerAgent player, GridPosition pos)
    {
        var tile = _tiles[pos.X, pos.Y];

        switch (tile)
        {
            case TileType.DataServer:
                _tiles[pos.X, pos.Y] = TileType.HackedServer;
                player.ServersHacked++;
                player.Score += ServerHackScore;
                _serversHackedTotal++;

                if (_serversHackedTotal >= _totalServers && !_isExitOpen)
                {
                    _isExitOpen = true;
                    _tiles[_exitPosition.X, _exitPosition.Y] = TileType.ExitOpen;
                    _statusMessage = "Tüm sunucular hacklendi! Çıkış kapısı (E) açıldı!";
                }
                else
                {
                    _statusMessage = $"Oyuncu {player.PlayerId} bir veri sunucusunu hackledi ({_serversHackedTotal}/{_totalServers}).";
                }
                break;

            case TileType.VpnPickup:
                _tiles[pos.X, pos.Y] = TileType.Corridor;
                player.VpnRemainingSeconds = _securityConfig.VpnDurationSeconds;
                player.Score += VpnPickupScore;
                _statusMessage = $"Oyuncu {player.PlayerId} VPN Maskesi aldı ({_securityConfig.VpnDurationSeconds:0} sn görünmezlik)!";
                break;

            case TileType.ExitOpen:
                player.HasExited = true;
                player.Score += ExitEscapeBonus;
                break;
        }
    }

    private void ProcessBots()
    {
        bool shouldMove = _tickCount % Math.Max(1, _securityConfig.BotMoveIntervalTicks) == 0;

        foreach (var bot in _bots)
        {
            _botAiController.UpdateBot(
                bot,
                _tiles,
                _players,
                _footprints,
                _historicalHeatmap,
                _securityConfig,
                shouldMove);
        }
    }

    private void CheckBotCollisions()
    {
        foreach (var player in _players)
        {
            if (!player.IsActive)
            {
                continue;
            }

            foreach (var bot in _bots)
            {
                if (bot.Position == player.Position)
                {
                    player.IsCaught = true;
                    _statusMessage = $"Oyuncu {player.PlayerId}, {bot.Name} güvenlik botu tarafından yakalandı!";
                    break;
                }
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
            }
            else if (p1.IsCaught)
            {
                _status = GameStatus.Lost;
                _winnerMessage = "Güvenlik botları seni yakaladı! Görev başarısız.";
            }

            return;
        }

        var playerOne = _players[0];
        var playerTwo = _players[1];

        if (playerOne.HasExited || playerTwo.HasExited)
        {
            ResolveCompetitiveWinner(playerOne, playerTwo);
            return;
        }

        if (playerOne.IsCaught && playerTwo.IsCaught)
        {
            _status = GameStatus.Lost;
            _winnerMessage = "Her iki hacker da güvenlik botlarına yakalandı!";
            return;
        }

        if (_mode == GameMode.VsAi && playerOne.IsCaught)
        {
            _status = GameStatus.Lost;
            _winnerMessage = "Güvenlik botları seni yakaladı! Rakip YZ kazandı.";
        }
    }

    private void ResolveCompetitiveWinner(PlayerAgent p1, PlayerAgent p2)
    {
        string p2Label = _mode == GameMode.VsAi ? "Rakip YZ" : "Oyuncu 2";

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

        return _tiles[pos.X, pos.Y] != TileType.Wall;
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
                p.HasExited)).ToList(),
            Bots: _bots.Select(b => new BotRenderDto(
                b.BotId,
                b.Name,
                b.Position,
                b.State,
                b.TargetPosition,
                b.CurrentPath.ToList())).ToList(),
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
            StatusMessage: _statusMessage);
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
