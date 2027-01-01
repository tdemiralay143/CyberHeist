using CyberHeist.Domain.Enums;

namespace CyberHeist.Domain.Constants;

public static class GridSymbols
{
    public const char Wall = '#';
    public const char Corridor = '.';
    public const char DataServer = 'S';
    public const char HackedServer = '✓';
    public const char ExitLocked = 'X';
    public const char ExitOpen = 'E';
    public const char VpnPickup = 'V';
    public const char EmpPickup = '⚡';
    public const char Portal = 'O';
    public const char LaserBarrier = '=';
    public const char OverclockPickup = '+';
    public const char BonusCache = '♦';
    public const char AlarmSensor = '!';
    public const char SlowZone = '%';
    public const char ShockTrap = '^';
    public const char PlayerOne = '@';
    public const char PlayerTwoOrRival = '&';
    public const char SecurityBot = 'B';
    public const char Footprint = '~';
    public const char AiPathMarker = '·';

    public static char FromTileType(TileType tileType) => tileType switch
    {
        TileType.Wall => Wall,
        TileType.Corridor => Corridor,
        TileType.DataServer => DataServer,
        TileType.HackedServer => HackedServer,
        TileType.ExitLocked => ExitLocked,
        TileType.ExitOpen => ExitOpen,
        TileType.VpnPickup => VpnPickup,
        TileType.EmpPickup => EmpPickup,
        TileType.Portal => Portal,
        TileType.LaserBarrier => LaserBarrier,
        TileType.OverclockPickup => OverclockPickup,
        TileType.BonusCache => BonusCache,
        TileType.AlarmSensor => AlarmSensor,
        TileType.SlowZone => SlowZone,
        TileType.ShockTrap => ShockTrap,
        _ => Corridor
    };
}
