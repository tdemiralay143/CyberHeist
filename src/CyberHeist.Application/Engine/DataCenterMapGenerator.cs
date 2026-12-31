using CyberHeist.Application.Abstractions.Engine;
using CyberHeist.Application.Engine.Models;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.Exceptions;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.Engine;

public sealed class DataCenterMapGenerator : IMapGenerator
{
    private const int ExpectedWidth = 21;
    private const int ExpectedHeight = 15;
    private const int RequiredServerCount = 5;

    private readonly IPathfinder _pathfinder;

    private static readonly Dictionary<string, (MapTemplateInfo Info, string[] Rows)> Templates =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["dc-alpha"] = (
                new MapTemplateInfo(
                    "dc-alpha",
                    "Alfa Sunucu Salonu",
                    "Dengeli koridorlar ve klasik 4 bölge veri merkezi düzeni."),
                [
                    "#####################",
                    "#@..#.....S.....#..&#",
                    "#.##.#.#######.#.##.#",
                    "#....#....V....#....#",
                    "####.###.###.###.####",
                    "#S..B.....#.....B..S#",
                    "#.##.####.#.####.##.#",
                    "#.........X.........#",
                    "#.##.####.#.####.##.#",
                    "#...B.....#.....B...#",
                    "####.###.###.###.####",
                    "#....#....V....#....#",
                    "#.##.#.#######.#.##.#",
                    "#..S......P......S..#",
                    "#####################"
                ]),

            ["dc-beta"] = (
                new MapTemplateInfo(
                    "dc-beta",
                    "Beta Çekirdek Ağı",
                    "Merkezi halka koridor ve çapraz güvenlik kapıları."),
                [
                    "#####################",
                    "#@...#...S...#.....&#",
                    "#.##.#.#####.#.####.#",
                    "#..S...........B....#",
                    "###.###.#.#.###.###.#",
                    "#V..B...#.#.....#..S#",
                    "#.#.###.#.#.###.#.#.#",
                    "#.#.......X.......#.#",
                    "#.#.###.#.#.###.#.#.#",
                    "#S..#.....#...B..V#.#",
                    "#.##.###.#.###.###..#",
                    "#....B...........S..#",
                    "#.##.#.#####.#.##.#.#",
                    "#.........P.........#",
                    "#####################"
                ]),

            ["dc-omega"] = (
                new MapTemplateInfo(
                    "dc-omega",
                    "Omega Yüksek Güvenlik",
                    "Dar geçitler, kör noktalar ve yüksek riskli çekirdek odası."),
                [
                    "#####################",
                    "#@....#...S...#....&#",
                    "#.###.#.#####.#.###.#",
                    "#.#.V...#...#...V.#.#",
                    "#.#.###.#.#.#.###.#.#",
                    "#S..B.....#.....B..S#",
                    "###.#.####.####.#.###",
                    "#.....#...X...#.....#",
                    "###.#.###...###.#.###",
                    "#...B.....#.....B...#",
                    "#.#.###.#.#.#.###.#.#",
                    "#.#..S..#...#..S..#.#",
                    "#.###.#.#####.#.###.#",
                    "#.........P.........#",
                    "#####################"
                ])
        };

    public DataCenterMapGenerator(IPathfinder pathfinder)
    {
        _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
    }

    public IReadOnlyList<MapTemplateInfo> GetAvailableMaps() =>
        Templates.Values.Select(t => t.Info).ToList();

    public GeneratedMap Generate(string mapKey, int levelNumber = 1)
    {
        string normalizedKey = string.IsNullOrWhiteSpace(mapKey) ? "dc-alpha" : mapKey.Trim();
        if (!Templates.TryGetValue(normalizedKey, out var template))
        {
            template = Templates["dc-alpha"];
        }

        string[] rows = template.Rows;
        if (rows.Length != ExpectedHeight || rows.Any(r => r.Length != ExpectedWidth))
        {
            throw new DomainException($"Harita şablonu '{template.Info.MapKey}' beklenen {ExpectedWidth}x{ExpectedHeight} boyutunda değil.");
        }

        var tiles = new TileType[ExpectedWidth, ExpectedHeight];
        GridPosition? p1Spawn = null;
        GridPosition? p2Spawn = null;
        GridPosition? exitPos = null;
        var botSpawns = new List<GridPosition>();
        var serverPositions = new List<GridPosition>();
        var empPositions = new List<GridPosition>();
        var patrolWaypoints = new List<GridPosition>();

        for (int y = 0; y < ExpectedHeight; y++)
        {
            string row = rows[y];
            for (int x = 0; x < ExpectedWidth; x++)
            {
                char ch = row[x];
                var pos = new GridPosition(x, y);

                switch (ch)
                {
                    case '#':
                        tiles[x, y] = TileType.Wall;
                        break;
                    case '.':
                        tiles[x, y] = TileType.Corridor;
                        break;
                    case 'S':
                        tiles[x, y] = TileType.DataServer;
                        serverPositions.Add(pos);
                        patrolWaypoints.Add(pos);
                        break;
                    case 'X':
                        tiles[x, y] = TileType.ExitLocked;
                        exitPos = pos;
                        patrolWaypoints.Add(pos);
                        break;
                    case 'V':
                        tiles[x, y] = TileType.VpnPickup;
                        patrolWaypoints.Add(pos);
                        break;
                    case 'P':
                        tiles[x, y] = TileType.EmpPickup;
                        empPositions.Add(pos);
                        patrolWaypoints.Add(pos);
                        break;
                    case '@':
                        tiles[x, y] = TileType.Corridor;
                        p1Spawn = pos;
                        break;
                    case '&':
                        tiles[x, y] = TileType.Corridor;
                        p2Spawn = pos;
                        break;
                    case 'B':
                        tiles[x, y] = TileType.Corridor;
                        botSpawns.Add(pos);
                        patrolWaypoints.Add(pos);
                        break;
                    default:
                        tiles[x, y] = TileType.Corridor;
                        break;
                }
            }
        }

        if (p1Spawn is null || p2Spawn is null || exitPos is null)
        {
            throw new DomainException($"Harita şablonu '{template.Info.MapKey}' zorunlu başlangıç veya çıkış noktalarını içermiyor.");
        }

        if (serverPositions.Count != RequiredServerCount)
        {
            throw new DomainException($"Harita şablonu '{template.Info.MapKey}' tam {RequiredServerCount} veri sunucusu içermelidir (bulunan: {serverPositions.Count}).");
        }

        ValidateReachability(tiles, p1Spawn.Value, serverPositions, empPositions, exitPos.Value, template.Info.MapKey);

        return new GeneratedMap(
            MapKey: template.Info.MapKey,
            MapName: template.Info.MapName,
            Width: ExpectedWidth,
            Height: ExpectedHeight,
            Tiles: tiles,
            PlayerOneSpawn: p1Spawn.Value,
            PlayerTwoSpawn: p2Spawn.Value,
            ExitPosition: exitPos.Value,
            BotSpawns: botSpawns,
            PatrolWaypoints: patrolWaypoints,
            TotalServers: serverPositions.Count);
    }

    private void ValidateReachability(
        TileType[,] tiles,
        GridPosition start,
        IReadOnlyList<GridPosition> servers,
        IReadOnlyList<GridPosition> empPickups,
        GridPosition exitPos,
        string mapKey)
    {
        foreach (var server in servers)
        {
            if (_pathfinder.FindPath(tiles, start, server).Count == 0)
            {
                throw new DomainException($"Harita '{mapKey}' içinde {server} konumundaki veri sunucusuna erişilemiyor.");
            }
        }

        foreach (var emp in empPickups)
        {
            if (_pathfinder.FindPath(tiles, start, emp).Count == 0)
            {
                throw new DomainException($"Harita '{mapKey}' içinde {emp} konumundaki EMP hücresine erişilemiyor.");
            }
        }

        if (_pathfinder.FindPath(tiles, start, exitPos).Count == 0)
        {
            throw new DomainException($"Harita '{mapKey}' içinde {exitPos} konumundaki çıkış kapısına erişilemiyor.");
        }
    }
}
