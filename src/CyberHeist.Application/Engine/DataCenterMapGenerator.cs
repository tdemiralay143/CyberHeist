using CyberHeist.Application.Abstractions.Engine;
using CyberHeist.Application.Engine.Models;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.Exceptions;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.Engine;

public sealed class DataCenterMapGenerator : IMapGenerator
{
    public const int MaxLevel = 100;
    public const int MinBotSpawnManhattanDistance = 10;

    private const int ExpectedWidth = 21;
    private const int ExpectedHeight = 15;
    private const int RequiredServerCount = 5;
    private const int RequiredBotSpawnCount = 4;
    private const int ProceduralBotSpawnCount = 6;

    private readonly IPathfinder _pathfinder;

    private static readonly string[] HandcraftedLevelKeys =
    [
        "dc-alpha",
        "dc-beta",
        "dc-omega",
        "dc-nexus",
        "dc-vault",
        "dc-citadel"
    ];

    private static readonly string[] ProceduralSectorTitles =
    [
        "Kuantum Katmanı",
        "Karanlık Fiber",
        "Kripto Düğümü",
        "Buzul Sunucu Odası",
        "Hiper Çekirdek",
        "Sinyal Kulesi",
        "Nöral Köprü",
        "Siber Labirent",
        "Ana İletişim Hattı",
        "Kızıl Güvenlik Duvarı",
        "Gölge Veri Havuzu",
        "Plazma Rafı",
        "Biyometrik Geçit",
        "Zırhlı Kasa",
        "Optik Omurga",
        "Sıfır Gün Odası",
        "Otonom Çekirdek",
        "Yedekleme Sığınağı",
        "Şifreli Koridor",
        "Kritik Altyapı",
        "Derin Paket Merkezi",
        "Süper İletken Katı",
        "Yüksek Gerilim Hattı",
        "Ağır Şifreleme Bloku",
        "Paralel İşlem Salonu",
        "Kutup Soğutma Hattı",
        "İzole Veri Hücresi",
        "Fantom Yönlendirici",
        "Kök Yetki Odası",
        "Zaman Kilidi Katmanı",
        "Holo-Kalkan Geçidi",
        "Kara Kutu Arşivi",
        "Sismik Yedek Merkezi",
        "Çoklu Anahtar Odası",
        "Lazer Izgara Salonu",
        "Spektrum Kavşağı",
        "Bilişsel Savunma Ağı",
        "Termik Çekirdek",
        "Altın Yedek Kasa",
        "Özerk Güvenlik Katı",
        "Yıldız Topoloji Merkezi",
        "Kıyamet Yedekleme",
        "Apex Güvenlik Çekirdeği",
        "Omega Çekirdek Katı"
    ];

    private static readonly Dictionary<string, (MapTemplateInfo Info, string[] Rows)> Templates =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["dc-alpha"] = (
                new MapTemplateInfo(
                    "dc-alpha",
                    "Bölüm 1 — Alfa Sunucu Salonu",
                    "Dengeli koridorlar ve klasik 4 bölge veri merkezi düzeni."),
                [
                    "#####################",
                    "#@..#.....S.....#..&#",
                    "#.##.#.#######.#.##.#",
                    "#....#....V....#....#",
                    "####.###.###.###.####",
                    "#S........#.....B..S#",
                    "#.##.####.#.####.##.#",
                    "#....+....X....B....#",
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
                    "Bölüm 2 — Beta Çekirdek Ağı",
                    "Merkezi halka koridor ve çapraz güvenlik kapıları."),
                [
                    "#####################",
                    "#@...#...S...#.....&#",
                    "#.##.#.#####.#.####.#",
                    "#..S...........B....#",
                    "###.###.#.#.###.###.#",
                    "#V......#.#.....#..S#",
                    "#.#.###.#.#.###.#.#.#",
                    "#.#...+...X.....B.#.#",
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
                    "Bölüm 3 — Omega Yüksek Güvenlik",
                    "Dar geçitler, bağlı siber portallar ve yüksek riskli çekirdek odası."),
                [
                    "#####################",
                    "#@....#...S...#....&#",
                    "#.###.#.#####.#.###.#",
                    "#.#.V...#.+.#...V.#.#",
                    "#.#.###.#.#.#.###.#.#",
                    "#S........#.....B..S#",
                    "###.#.####.####.#.###",
                    "#O....#...X...#....O#",
                    "###.#.###...###.#.###",
                    "#...B.....#.....B...#",
                    "#.#.###.#.#.#.###.#.#",
                    "#.#..S..#...#..S..#.#",
                    "#.###.#.#####.#.###.#",
                    "#.........P....B....#",
                    "#####################"
                ]),

            ["dc-nexus"] = (
                new MapTemplateInfo(
                    "dc-nexus",
                    "Bölüm 4 — Fiber Optik Kavşak",
                    "Çift Siber Portal ağıyla kanatlar arası anlık ışınlanma imkânı."),
                [
                    "#####################",
                    "#@..#.....S.....#..&#",
                    "#.##.#.#######.#.##.#",
                    "#O...#..V...V..#...O#",
                    "###.###.#.#.#.###.###",
                    "#S......#.#.#...B..S#",
                    "#.#.###.#.#.#.###.#.#",
                    "#.#.....+.X.......#.#",
                    "#.#.###.#.#.#.###.#.#",
                    "#...B...#...#...B...#",
                    "###.###.#####.###.###",
                    "#..S....#...#....S..#",
                    "#.#####.#.#.#.#####.#",
                    "#.........P....B....#",
                    "#####################"
                ]),

            ["dc-vault"] = (
                new MapTemplateInfo(
                    "dc-vault",
                    "Bölüm 5 — Kuantum Kasa",
                    "Periyodik Lazer Bariyerleri ile korunan yüksek güvenlikli kasa odası."),
                [
                    "#####################",
                    "#@...#....S....#...&#",
                    "#.##.#.#######.#.##.#",
                    "#..S.=....V....=.S..#",
                    "####.###.###.###.####",
                    "#.........#.....B...#",
                    "#.##.####=#.####.##.#",
                    "#....=....X....=....#",
                    "#.##.####.#=####.##.#",
                    "#...B.....#.....B...#",
                    "####.###.###.###.####",
                    "#..V.#....+....#.S..#",
                    "#.##.#.#######.#.##.#",
                    "#..S......P.....B...#",
                    "#####################"
                ]),

            ["dc-citadel"] = (
                new MapTemplateInfo(
                    "dc-citadel",
                    "Bölüm 6 — Ana Kale Finali",
                    "Siber Portallar, Periyodik Lazer Bariyerleri ve Overclock ile final operasyonu."),
                [
                    "#####################",
                    "#@...#....S....#...&#",
                    "#.##.#.#######.#.##.#",
                    "#O...=.V..+..V.=...O#",
                    "####.###.###.###.####",
                    "#S........#.....B..S#",
                    "#.##.####.#.####.##.#",
                    "#....=....X....=....#",
                    "#.##.####.#.####.##.#",
                    "#...B.....#.....B...#",
                    "####.###.###.###.####",
                    "#..S.=....P....=.S..#",
                    "#.##.#.#######.#.##.#",
                    "#..............B....#",
                    "#####################"
                ])
        };

    public DataCenterMapGenerator(IPathfinder pathfinder)
    {
        _pathfinder = pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));
    }

    public static string GetLevelMapKey(int levelNumber)
    {
        int clamped = Math.Clamp(levelNumber, 1, MaxLevel);
        if (clamped <= HandcraftedLevelKeys.Length)
        {
            return HandcraftedLevelKeys[clamped - 1];
        }

        return $"dc-lvl-{clamped:00}";
    }

    public static string GetLevelMapName(int levelNumber)
    {
        int clamped = Math.Clamp(levelNumber, 1, MaxLevel);
        if (clamped <= HandcraftedLevelKeys.Length)
        {
            return Templates[HandcraftedLevelKeys[clamped - 1]].Info.MapName;
        }

        if (clamped == MaxLevel)
        {
            return $"Sektör {MaxLevel} — Omega-100 Nihai Kasa";
        }

        string title = ProceduralSectorTitles[(clamped - 7) % ProceduralSectorTitles.Length];
        return $"Sektör {clamped:00} — {title}";
    }

    public IReadOnlyList<MapTemplateInfo> GetAvailableMaps()
    {
        var maps = new List<MapTemplateInfo>(MaxLevel);

        for (int level = 1; level <= MaxLevel; level++)
        {
            string key = GetLevelMapKey(level);
            if (Templates.TryGetValue(key, out var template))
            {
                maps.Add(template.Info);
            }
            else
            {
                bool hasPortals = HasPortalsForLevel(level);
                bool hasLasers = HasLasersForLevel(level);
                string features = (hasPortals, hasLasers) switch
                {
                    (true, true) => "Siber Portallar ve Periyodik Lazer Bariyerleri ile yüksek güvenlikli sektör.",
                    (true, false) => "Bağlı Siber Portallar ile hızlı kanat geçişli veri merkezi katmanı.",
                    (false, true) => "Periyodik Lazer Bariyerleri ile korunan taktiksel koridor ağı.",
                    _ => "Simetrik sunucu blokları ve taktiksel gizlilik koridorları."
                };

                maps.Add(new MapTemplateInfo(key, GetLevelMapName(level), features));
            }
        }

        return maps;
    }

    public GeneratedMap Generate(string mapKey, int levelNumber = 1)
    {
        int clampedLevel = Math.Clamp(levelNumber, 1, MaxLevel);
        string normalizedKey = string.IsNullOrWhiteSpace(mapKey)
            ? GetLevelMapKey(clampedLevel)
            : mapKey.Trim();

        if (TryParseProceduralLevelKey(normalizedKey, out int parsedProceduralLevel))
        {
            return GenerateProceduralLevel(Math.Clamp(parsedProceduralLevel, HandcraftedLevelKeys.Length + 1, MaxLevel));
        }

        if (Templates.TryGetValue(normalizedKey, out var template))
        {
            if (clampedLevel > HandcraftedLevelKeys.Length
                && normalizedKey.Equals("dc-alpha", StringComparison.OrdinalIgnoreCase))
            {
                return GenerateProceduralLevel(clampedLevel);
            }

            return GenerateFromTemplate(template.Info, template.Rows);
        }

        if (clampedLevel > HandcraftedLevelKeys.Length)
        {
            return GenerateProceduralLevel(clampedLevel);
        }

        var fallbackTemplate = Templates[GetLevelMapKey(clampedLevel)];
        return GenerateFromTemplate(fallbackTemplate.Info, fallbackTemplate.Rows);
    }

    private GeneratedMap GenerateFromTemplate(MapTemplateInfo info, string[] rows)
    {
        if (rows.Length != ExpectedHeight || rows.Any(r => r.Length != ExpectedWidth))
        {
            throw new DomainException($"Harita şablonu '{info.MapKey}' beklenen {ExpectedWidth}x{ExpectedHeight} boyutunda değil.");
        }

        var tiles = new TileType[ExpectedWidth, ExpectedHeight];
        GridPosition? p1Spawn = null;
        GridPosition? p2Spawn = null;
        GridPosition? exitPos = null;
        var botSpawns = new List<GridPosition>();
        var serverPositions = new List<GridPosition>();
        var vpnPositions = new List<GridPosition>();
        var empPositions = new List<GridPosition>();
        var overclockPositions = new List<GridPosition>();
        var portalPositions = new List<GridPosition>();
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
                        vpnPositions.Add(pos);
                        patrolWaypoints.Add(pos);
                        break;
                    case 'P':
                        tiles[x, y] = TileType.EmpPickup;
                        empPositions.Add(pos);
                        patrolWaypoints.Add(pos);
                        break;
                    case 'O':
                        tiles[x, y] = TileType.Portal;
                        portalPositions.Add(pos);
                        break;
                    case '=':
                        tiles[x, y] = TileType.LaserBarrier;
                        break;
                    case '+':
                        tiles[x, y] = TileType.OverclockPickup;
                        overclockPositions.Add(pos);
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
            throw new DomainException($"Harita şablonu '{info.MapKey}' zorunlu başlangıç veya çıkış noktalarını içermiyor.");
        }

        if (serverPositions.Count != RequiredServerCount)
        {
            throw new DomainException($"Harita şablonu '{info.MapKey}' tam {RequiredServerCount} veri sunucusu içermelidir (bulunan: {serverPositions.Count}).");
        }

        ValidateBotSpawns(p1Spawn.Value, botSpawns, info.MapKey, RequiredBotSpawnCount);
        ValidateReachability(
            tiles,
            p1Spawn.Value,
            serverPositions,
            vpnPositions,
            empPositions,
            overclockPositions,
            portalPositions,
            botSpawns,
            exitPos.Value,
            info.MapKey);

        return new GeneratedMap(
            MapKey: info.MapKey,
            MapName: info.MapName,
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

    private GeneratedMap GenerateProceduralLevel(int levelNumber)
    {
        var rng = new Random(levelNumber * 7919 + 1337);
        string mapKey = GetLevelMapKey(levelNumber);
        string mapName = GetLevelMapName(levelNumber);

        var tiles = new TileType[ExpectedWidth, ExpectedHeight];
        var p1Spawn = new GridPosition(1, 1);
        var p2Spawn = new GridPosition(ExpectedWidth - 2, 1);

        // 1. Dış çerçeve tamamen duvar, iç alan koridor
        for (int x = 0; x < ExpectedWidth; x++)
        {
            for (int y = 0; y < ExpectedHeight; y++)
            {
                bool isBorder = x == 0 || x == ExpectedWidth - 1 || y == 0 || y == ExpectedHeight - 1;
                tiles[x, y] = isBorder ? TileType.Wall : TileType.Corridor;
            }
        }

        // 2. Seviyeye özgü simetrik + taktiksel sunucu rafı duvar blokları
        CarveSymmetricServerBlocks(tiles, levelNumber, rng);

        // Başlangıç noktaları ve çevresi daima açık kalsın
        ClearSpawnSafeZone(tiles, p1Spawn);
        ClearSpawnSafeZone(tiles, p2Spawn);

        // 3. Bağlantılılık garantisi: (1,1)'den BFS ile erişilebilen koridorları bul
        var reachable = CollectReachableCorridors(tiles, p1Spawn);
        if (!reachable.Contains(p2Spawn))
        {
            for (int x = 1; x <= ExpectedWidth - 2; x++)
            {
                tiles[x, 1] = TileType.Corridor;
            }

            reachable = CollectReachableCorridors(tiles, p1Spawn);
        }

        // Erişilemeyen iç cepleri duvara dönüştür (dead pocket kalmasın)
        for (int x = 1; x < ExpectedWidth - 1; x++)
        {
            for (int y = 1; y < ExpectedHeight - 1; y++)
            {
                var pos = new GridPosition(x, y);
                if (tiles[x, y] == TileType.Corridor && !reachable.Contains(pos))
                {
                    tiles[x, y] = TileType.Wall;
                }
            }
        }

        var usedPositions = new HashSet<GridPosition> { p1Spawn, p2Spawn };
        var availablePool = reachable
            .Where(pos => !usedPositions.Contains(pos))
            .OrderBy(pos => pos.Y)
            .ThenBy(pos => pos.X)
            .ToList();

        // 4. Çıkış kapısı (ExitLocked): uzak köşe/alt-sağ bölgede
        var exitCandidates = availablePool
            .Where(pos => p1Spawn.ManhattanDistance(pos) >= 18)
            .OrderByDescending(pos => p1Spawn.ManhattanDistance(pos))
            .Take(12)
            .ToList();

        if (exitCandidates.Count == 0)
        {
            exitCandidates = availablePool
                .OrderByDescending(pos => p1Spawn.ManhattanDistance(pos))
                .Take(6)
                .ToList();
        }

        var exitPos = exitCandidates[rng.Next(exitCandidates.Count)];
        tiles[exitPos.X, exitPos.Y] = TileType.ExitLocked;
        usedPositions.Add(exitPos);
        availablePool.Remove(exitPos);

        // 5. En az 6 Güvenlik Botu Doğuş Noktası (Manhattan mesafesi >= 10 garantili)
        var botSpawns = SelectSafeBotSpawns(availablePool, p1Spawn, rng);
        foreach (var spawn in botSpawns)
        {
            usedPositions.Add(spawn);
            availablePool.Remove(spawn);
        }

        // 6. 5 Veri Sunucusu (DataServer) — haritanın 5 bölgesine dengeli dağılmış
        var serverPositions = SelectDistributedServers(availablePool, p1Spawn, rng);
        foreach (var server in serverPositions)
        {
            tiles[server.X, server.Y] = TileType.DataServer;
            usedPositions.Add(server);
            availablePool.Remove(server);
        }

        // 7. 1 VPN, 1 EMP, 1 Overclock pickup
        var vpnPos = PickFromPool(availablePool, p => p1Spawn.ManhattanDistance(p) >= 4, rng);
        tiles[vpnPos.X, vpnPos.Y] = TileType.VpnPickup;
        usedPositions.Add(vpnPos);
        availablePool.Remove(vpnPos);

        var empPos = PickFromPool(availablePool, p => p1Spawn.ManhattanDistance(p) >= 5, rng);
        tiles[empPos.X, empPos.Y] = TileType.EmpPickup;
        usedPositions.Add(empPos);
        availablePool.Remove(empPos);

        var overclockPos = PickFromPool(availablePool, p => p1Spawn.ManhattanDistance(p) >= 6, rng);
        tiles[overclockPos.X, overclockPos.Y] = TileType.OverclockPickup;
        usedPositions.Add(overclockPos);
        availablePool.Remove(overclockPos);

        // 8. Siber Portallar: çift sayılı seviyelerde ve 25+ tüm seviyelerde 2 bağlı portal
        var portalPositions = new List<GridPosition>();
        if (HasPortalsForLevel(levelNumber))
        {
            var leftPortal = PickFromPool(availablePool, p => p.X <= 7 && p.Y >= 3, rng);
            tiles[leftPortal.X, leftPortal.Y] = TileType.Portal;
            usedPositions.Add(leftPortal);
            availablePool.Remove(leftPortal);
            portalPositions.Add(leftPortal);

            var rightPortal = PickFromPool(availablePool, p => p.X >= 13 && p.Y >= 3, rng);
            tiles[rightPortal.X, rightPortal.Y] = TileType.Portal;
            usedPositions.Add(rightPortal);
            availablePool.Remove(rightPortal);
            portalPositions.Add(rightPortal);
        }

        // 9. Periyodik Lazer Bariyerleri: 3'ün katı seviyelerde ve 20+ tüm seviyelerde
        if (HasLasersForLevel(levelNumber))
        {
            PlaceLaserBarriers(tiles, availablePool, levelNumber, rng);
        }

        var patrolWaypoints = new List<GridPosition>(RequiredServerCount + botSpawns.Count + 4);
        patrolWaypoints.AddRange(serverPositions);
        patrolWaypoints.Add(exitPos);
        patrolWaypoints.Add(vpnPos);
        patrolWaypoints.Add(empPos);
        patrolWaypoints.Add(overclockPos);
        patrolWaypoints.AddRange(botSpawns);

        ValidateBotSpawns(p1Spawn, botSpawns, mapKey, ProceduralBotSpawnCount);
        ValidateReachability(
            tiles,
            p1Spawn,
            serverPositions,
            [vpnPos],
            [empPos],
            [overclockPos],
            portalPositions,
            botSpawns,
            exitPos,
            mapKey);

        return new GeneratedMap(
            MapKey: mapKey,
            MapName: mapName,
            Width: ExpectedWidth,
            Height: ExpectedHeight,
            Tiles: tiles,
            PlayerOneSpawn: p1Spawn,
            PlayerTwoSpawn: p2Spawn,
            ExitPosition: exitPos,
            BotSpawns: botSpawns,
            PatrolWaypoints: patrolWaypoints,
            TotalServers: serverPositions.Count);
    }

    private static bool HasPortalsForLevel(int levelNumber) =>
        levelNumber >= 25 || levelNumber % 2 == 0;

    private static bool HasLasersForLevel(int levelNumber) =>
        levelNumber >= 20 || levelNumber % 3 == 0;

    private static bool TryParseProceduralLevelKey(string mapKey, out int levelNumber)
    {
        levelNumber = 0;
        const string prefix = "dc-lvl-";

        if (!mapKey.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string suffix = mapKey[prefix.Length..];
        return int.TryParse(suffix, out levelNumber) && levelNumber > HandcraftedLevelKeys.Length;
    }

    private static void CarveSymmetricServerBlocks(TileType[,] tiles, int levelNumber, Random rng)
    {
        int pattern = levelNumber % 5;

        // Sabit veri merkezi sütun/raf iskeleti (Pac-Man koridor hissi)
        for (int y = 2; y <= ExpectedHeight - 3; y += 2)
        {
            for (int x = 2; x <= 9; x += 2)
            {
                bool shouldPlace = pattern switch
                {
                    0 => rng.NextDouble() < 0.72,
                    1 => (x + y) % 4 == 0 || rng.NextDouble() < 0.45,
                    2 => y != 6 && rng.NextDouble() < 0.75,
                    3 => x != 6 && rng.NextDouble() < 0.70,
                    _ => rng.NextDouble() < 0.65
                };

                if (!shouldPlace)
                {
                    continue;
                }

                SetSymmetricWall(tiles, x, y);

                // Sunucu rafını yatay veya dikey 1 kare uzat (taktiksel koridor oluşturur)
                double extendRoll = rng.NextDouble();
                if (extendRoll < 0.35 && x + 1 <= 9)
                {
                    SetSymmetricWall(tiles, x + 1, y);
                }
                else if (extendRoll < 0.65 && y + 1 <= ExpectedHeight - 3)
                {
                    SetSymmetricWall(tiles, x, y + 1);
                }
            }
        }

        // Merkez eksende (x = 10) taktiksel bölücüler — ana yatay koridorlar (y=1, y=7, y=13) açık kalır
        for (int y = 2; y <= ExpectedHeight - 3; y++)
        {
            if (y is 4 or 7 or 10)
            {
                continue;
            }

            if (rng.NextDouble() < 0.55)
            {
                tiles[10, y] = TileType.Wall;
            }
        }

        // Yatay geçiş garantisi: y = 1, y = 7, y = 13 koridorlarında uzun tıkanma olmasın
        for (int x = 2; x <= ExpectedWidth - 3; x += 4)
        {
            tiles[x, 7] = TileType.Corridor;
            tiles[x, 13] = TileType.Corridor;
        }
    }

    private static void SetSymmetricWall(TileType[,] tiles, int x, int y)
    {
        int mirroredX = ExpectedWidth - 1 - x;
        tiles[x, y] = TileType.Wall;
        tiles[mirroredX, y] = TileType.Wall;
    }

    private static void ClearSpawnSafeZone(TileType[,] tiles, GridPosition spawn)
    {
        tiles[spawn.X, spawn.Y] = TileType.Corridor;

        int horizontalNeighbor = spawn.X == 1 ? 2 : ExpectedWidth - 3;
        tiles[horizontalNeighbor, spawn.Y] = TileType.Corridor;
        tiles[spawn.X, spawn.Y + 1] = TileType.Corridor;
    }

    private static HashSet<GridPosition> CollectReachableCorridors(TileType[,] tiles, GridPosition start)
    {
        var visited = new HashSet<GridPosition> { start };
        var queue = new Queue<GridPosition>();
        queue.Enqueue(start);

        ReadOnlySpan<(int Dx, int Dy)> dirs = [(1, 0), (-1, 0), (0, 1), (0, -1)];

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var (dx, dy) in dirs)
            {
                int nx = current.X + dx;
                int ny = current.Y + dy;

                if (nx <= 0 || nx >= ExpectedWidth - 1 || ny <= 0 || ny >= ExpectedHeight - 1)
                {
                    continue;
                }

                if (tiles[nx, ny] == TileType.Wall)
                {
                    continue;
                }

                var next = new GridPosition(nx, ny);
                if (visited.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return visited;
    }

    private static List<GridPosition> SelectSafeBotSpawns(
        List<GridPosition> availablePool,
        GridPosition p1Spawn,
        Random rng)
    {
        var farCandidates = availablePool
            .Where(pos => p1Spawn.ManhattanDistance(pos) >= MinBotSpawnManhattanDistance)
            .ToList();

        if (farCandidates.Count < ProceduralBotSpawnCount)
        {
            throw new DomainException(
                $"Prosedürel haritada güvenli bot doğuş mesafesi (>={MinBotSpawnManhattanDistance}) sağlayan yeterli kare bulunamadı.");
        }

        var selected = new List<GridPosition>(ProceduralBotSpawnCount);

        // İlk geçişte botları birbirinden en az 3 Manhattan mesafe uzakta seç
        var shuffled = farCandidates.OrderBy(_ => rng.Next()).ToList();
        foreach (var candidate in shuffled)
        {
            if (selected.Count == ProceduralBotSpawnCount)
            {
                break;
            }

            if (selected.All(existing => existing.ManhattanDistance(candidate) >= 3))
            {
                selected.Add(candidate);
            }
        }

        // Eksik kalırsa kalan güvenli adaylardan tamamla
        foreach (var candidate in shuffled)
        {
            if (selected.Count == ProceduralBotSpawnCount)
            {
                break;
            }

            if (!selected.Contains(candidate))
            {
                selected.Add(candidate);
            }
        }

        return selected;
    }

    private static List<GridPosition> SelectDistributedServers(
        List<GridPosition> availablePool,
        GridPosition p1Spawn,
        Random rng)
    {
        Func<GridPosition, bool>[] zoneFilters =
        [
            p => p.X >= 6 && p.X <= 14 && p.Y <= 5,
            p => p.X <= 7 && p.Y >= 4 && p.Y <= 10,
            p => p.X >= 13 && p.Y >= 4 && p.Y <= 10,
            p => p.X <= 9 && p.Y >= 9,
            p => p.X >= 11 && p.Y >= 9
        ];

        var servers = new List<GridPosition>(RequiredServerCount);
        var workingPool = new List<GridPosition>(availablePool);

        foreach (var zoneFilter in zoneFilters)
        {
            var chosen = PickFromPool(
                workingPool,
                p => zoneFilter(p) && p1Spawn.ManhattanDistance(p) >= 3,
                rng);

            servers.Add(chosen);
            workingPool.Remove(chosen);
        }

        return servers;
    }

    private static GridPosition PickFromPool(
        List<GridPosition> pool,
        Func<GridPosition, bool> preferredFilter,
        Random rng)
    {
        var preferred = pool.Where(preferredFilter).ToList();
        if (preferred.Count > 0)
        {
            return preferred[rng.Next(preferred.Count)];
        }

        if (pool.Count == 0)
        {
            throw new DomainException("Prosedürel harita üretiminde kullanılabilir koridor karesi kalmadı.");
        }

        return pool[rng.Next(pool.Count)];
    }

    private static void PlaceLaserBarriers(
        TileType[,] tiles,
        List<GridPosition> availablePool,
        int levelNumber,
        Random rng)
    {
        int desiredLasers = levelNumber >= 70 ? 5 : (levelNumber >= 35 ? 4 : (levelNumber >= 20 ? 3 : 2));

        // İki yanında karşılıklı duvar olan koridor boğazları lazer için idealdir
        var chokePoints = availablePool
            .Where(p => p.X >= 3 && p.X <= ExpectedWidth - 4 && p.Y >= 2 && p.Y <= ExpectedHeight - 3)
            .Where(p =>
                (tiles[p.X - 1, p.Y] == TileType.Wall && tiles[p.X + 1, p.Y] == TileType.Wall)
                || (tiles[p.X, p.Y - 1] == TileType.Wall && tiles[p.X, p.Y + 1] == TileType.Wall))
            .OrderBy(_ => rng.Next())
            .ToList();

        var fallbackPoints = availablePool
            .Where(p => p.X >= 4 && p.X <= ExpectedWidth - 5 && p.Y >= 3 && p.Y <= ExpectedHeight - 4)
            .OrderBy(_ => rng.Next())
            .ToList();

        int placed = 0;
        var chosenLasers = new List<GridPosition>();

        foreach (var candidate in chokePoints.Concat(fallbackPoints))
        {
            if (placed >= desiredLasers)
            {
                break;
            }

            if (chosenLasers.Any(existing => existing.ManhattanDistance(candidate) < 3))
            {
                continue;
            }

            tiles[candidate.X, candidate.Y] = TileType.LaserBarrier;
            chosenLasers.Add(candidate);
            availablePool.Remove(candidate);
            placed++;
        }
    }

    private static void ValidateBotSpawns(
        GridPosition p1Spawn,
        IReadOnlyList<GridPosition> botSpawns,
        string mapKey,
        int minRequiredCount)
    {
        if (botSpawns.Count < minRequiredCount)
        {
            throw new DomainException(
                $"Harita '{mapKey}' en az {minRequiredCount} güvenlik botu başlangıç noktası içermelidir (bulunan: {botSpawns.Count}).");
        }

        foreach (var botSpawn in botSpawns)
        {
            int distance = p1Spawn.ManhattanDistance(botSpawn);
            if (distance < MinBotSpawnManhattanDistance)
            {
                throw new DomainException(
                    $"Harita '{mapKey}' içinde {botSpawn} konumundaki bot doğuş noktası Oyuncu 1'e çok yakın (mesafe: {distance}, minimum: {MinBotSpawnManhattanDistance}).");
            }
        }
    }

    private void ValidateReachability(
        TileType[,] tiles,
        GridPosition start,
        IReadOnlyList<GridPosition> servers,
        IReadOnlyList<GridPosition> vpnPickups,
        IReadOnlyList<GridPosition> empPickups,
        IReadOnlyList<GridPosition> overclockPickups,
        IReadOnlyList<GridPosition> portals,
        IReadOnlyList<GridPosition> botSpawns,
        GridPosition exitPos,
        string mapKey)
    {
        foreach (var server in servers)
        {
            if (_pathfinder.FindPath(tiles, start, server, isLaserActive: false).Count == 0)
            {
                throw new DomainException($"Harita '{mapKey}' içinde {server} konumundaki veri sunucusuna erişilemiyor.");
            }
        }

        foreach (var vpn in vpnPickups)
        {
            if (_pathfinder.FindPath(tiles, start, vpn, isLaserActive: false).Count == 0)
            {
                throw new DomainException($"Harita '{mapKey}' içinde {vpn} konumundaki VPN hücresine erişilemiyor.");
            }
        }

        foreach (var emp in empPickups)
        {
            if (_pathfinder.FindPath(tiles, start, emp, isLaserActive: false).Count == 0)
            {
                throw new DomainException($"Harita '{mapKey}' içinde {emp} konumundaki EMP hücresine erişilemiyor.");
            }
        }

        foreach (var overclock in overclockPickups)
        {
            if (_pathfinder.FindPath(tiles, start, overclock, isLaserActive: false).Count == 0)
            {
                throw new DomainException($"Harita '{mapKey}' içinde {overclock} konumundaki Overclock hücresine erişilemiyor.");
            }
        }

        foreach (var portal in portals)
        {
            if (_pathfinder.FindPath(tiles, start, portal, isLaserActive: false).Count == 0)
            {
                throw new DomainException($"Harita '{mapKey}' içinde {portal} konumundaki Siber Portal hücresine erişilemiyor.");
            }
        }

        foreach (var botSpawn in botSpawns)
        {
            if (_pathfinder.FindPath(tiles, start, botSpawn, isLaserActive: false).Count == 0)
            {
                throw new DomainException($"Harita '{mapKey}' içinde {botSpawn} konumundaki bot doğuş noktasına erişilemiyor.");
            }
        }

        if (_pathfinder.FindPath(tiles, start, exitPos, isLaserActive: false).Count == 0)
        {
            throw new DomainException($"Harita '{mapKey}' içinde {exitPos} konumundaki çıkış kapısına erişilemiyor.");
        }
    }
}
