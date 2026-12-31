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
            BotMoveIntervalTicks: 5,
            BotVisionRange: 4,
            VpnDurationSeconds: 6.0,
            FootprintTtlSeconds: 3.5,
            HeatmapPatrolWeight: 0.25),

        DifficultyLevel.Medium => new DifficultyConfig(
            Level: DifficultyLevel.Medium,
            BotCount: 3,
            BotMoveIntervalTicks: 3,
            BotVisionRange: 5,
            VpnDurationSeconds: 5.0,
            FootprintTtlSeconds: 5.0,
            HeatmapPatrolWeight: 0.45),

        DifficultyLevel.Hard => new DifficultyConfig(
            Level: DifficultyLevel.Hard,
            BotCount: 4,
            BotMoveIntervalTicks: 2,
            BotVisionRange: 7,
            VpnDurationSeconds: 4.0,
            FootprintTtlSeconds: 6.5,
            HeatmapPatrolWeight: 0.65),

        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Desteklenmeyen zorluk seviyesi.")
    };

    public static DifficultyConfig GetForLevel(DifficultyLevel difficulty, int levelNumber)
    {
        var baseConfig = GetSecurityConfig(difficulty);
        int clampedLevel = Math.Clamp(levelNumber, 1, 100);

        int extraBots = clampedLevel >= 65 ? 2 : clampedLevel >= 25 ? 1 : 0;
        int botCount = Math.Min(6, baseConfig.BotCount + extraBots);

        int extraVision = clampedLevel >= 80
            ? 3
            : clampedLevel >= 50
                ? 2
                : clampedLevel >= 20
                    ? 1
                    : 0;
        int visionRange = baseConfig.BotVisionRange + extraVision;

        int moveIntervalTicks = difficulty switch
        {
            DifficultyLevel.Easy => clampedLevel >= 45 ? 4 : baseConfig.BotMoveIntervalTicks,
            DifficultyLevel.Medium => clampedLevel >= 60 ? 2 : baseConfig.BotMoveIntervalTicks,
            _ => baseConfig.BotMoveIntervalTicks
        };

        double heatmapWeight = Math.Round(
            Math.Min(0.85, baseConfig.HeatmapPatrolWeight + ((clampedLevel - 1) * 0.0025)),
            2);

        return baseConfig with
        {
            BotCount = botCount,
            BotMoveIntervalTicks = moveIntervalTicks,
            BotVisionRange = visionRange,
            HeatmapPatrolWeight = heatmapWeight
        };
    }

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
