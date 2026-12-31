using CyberHeist.Application.DTOs.Leaderboard;
using CyberHeist.Domain.Enums;

namespace CyberHeist.Application.Abstractions.Services;

public interface ILeaderboardService
{
    Task RecordMatchResultAsync(
        string userId,
        RecordScoreRequestDto request,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<LeaderboardEntryDto> Items, int TotalCount)> GetLeaderboardAsync(
        GameMode? gameMode = null,
        DifficultyLevel? difficulty = null,
        int pageNumber = 1,
        int pageSize = 15,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LevelProgressDto>> GetUserLevelProgressAsync(
        string userId,
        CancellationToken cancellationToken = default);
}
