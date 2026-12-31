using CyberHeist.Application.DTOs.Common;
using CyberHeist.Application.DTOs.Leaderboard;
using CyberHeist.Domain.Enums;

namespace CyberHeist.Web.Services.ApiClients;

public interface ILeaderboardApiClient
{
    Task<ApiResult<PagedResultDto<LeaderboardEntryDto>>> GetLeaderboardAsync(
        GameMode? gameMode = null,
        DifficultyLevel? difficulty = null,
        int pageNumber = 1,
        int pageSize = 15,
        CancellationToken cancellationToken = default);

    Task<ApiResult> RecordMatchResultAsync(
        RecordScoreRequestDto request,
        string bearerToken,
        CancellationToken cancellationToken = default);

    Task<ApiResult<IReadOnlyList<LevelProgressDto>>> GetUserLevelProgressAsync(
        string bearerToken,
        CancellationToken cancellationToken = default);
}
