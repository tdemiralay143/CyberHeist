using CyberHeist.Application.DTOs.Leaderboard;
using CyberHeist.Domain.Entities;
using CyberHeist.Domain.Enums;

namespace CyberHeist.Application.Abstractions.Persistence;

public interface IGameScoreRepository
{
    Task AddAsync(GameScore score, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<LeaderboardEntryDto> Items, int TotalCount)> GetLeaderboardPageAsync(
        GameMode? gameMode,
        DifficultyLevel? difficulty,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<bool> SoftDeleteAsync(Guid scoreId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LevelProgressDto>> GetUserLevelProgressAsync(
        string userId,
        CancellationToken cancellationToken = default);
}
