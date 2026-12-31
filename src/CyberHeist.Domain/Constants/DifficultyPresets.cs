using CyberHeist.Domain.Enums;

namespace CyberHeist.Domain.Constants;

public sealed record DifficultyConfig(
    DifficultyLevel Level,
    int BotCount,
    int BotMoveIntervalTicks,
    int BotVisionRange,
    double VpnDurationSeconds,
    double FootprintTtlSeconds,
    double HeatmapPatrolWeight);

public sealed record RivalDifficultyConfig(
    DifficultyLevel Level,
    int MoveIntervalTicks,
    int BotAvoidancePenalty,
    bool PrioritizeVpn);

public static class DifficultyPresets
{
    public static DifficultyConfig GetSecurityConfig(DifficultyLevel level) => level switch
    {
        DifficultyLevel.Easy => new DifficultyConfig(
            Level: DifficultyLevel.Easy,
            BotCount: 2,
            BotMoveIntervalTicks: 3,
            BotVisionRange: 5,
            VpnDurationSeconds: 5.0,
            FootprintTtlSeconds: 4.0,
            HeatmapPatrolWeight: 0.30),

        DifficultyLevel.Medium => new DifficultyConfig(
            Level: DifficultyLevel.Medium,
            BotCount: 3,
            BotMoveIntervalTicks: 2,
            BotVisionRange: 7,
            VpnDurationSeconds: 4.0,
            FootprintTtlSeconds: 6.0,
            HeatmapPatrolWeight: 0.50),

        DifficultyLevel.Hard => new DifficultyConfig(
            Level: DifficultyLevel.Hard,
            BotCount: 4,
            BotMoveIntervalTicks: 1,
            BotVisionRange: 9,
            VpnDurationSeconds: 3.0,
            FootprintTtlSeconds: 8.0,
            HeatmapPatrolWeight: 0.70),

        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Desteklenmeyen zorluk seviyesi.")
    };

    public static RivalDifficultyConfig GetRivalConfig(DifficultyLevel level) => level switch
    {
        DifficultyLevel.Easy => new RivalDifficultyConfig(
            Level: DifficultyLevel.Easy,
            MoveIntervalTicks: 4,
            BotAvoidancePenalty: 0,
            PrioritizeVpn: false),

        DifficultyLevel.Medium => new RivalDifficultyConfig(
            Level: DifficultyLevel.Medium,
            MoveIntervalTicks: 2,
            BotAvoidancePenalty: 6,
            PrioritizeVpn: false),

        DifficultyLevel.Hard => new RivalDifficultyConfig(
            Level: DifficultyLevel.Hard,
            MoveIntervalTicks: 1,
            BotAvoidancePenalty: 15,
            PrioritizeVpn: true),

        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Desteklenmeyen rakip YZ zorluk seviyesi.")
    };
}
