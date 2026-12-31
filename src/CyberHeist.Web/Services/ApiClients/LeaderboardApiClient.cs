using CyberHeist.Application.DTOs.Common;
using CyberHeist.Application.DTOs.Leaderboard;
using CyberHeist.Domain.Enums;

namespace CyberHeist.Web.Services.ApiClients;

public sealed class LeaderboardApiClient : ApiClientBase, ILeaderboardApiClient
{
    public LeaderboardApiClient(
        IHttpClientFactory httpClientFactory,
        ILogger<LeaderboardApiClient> logger)
        : base(httpClientFactory, logger)
    {
    }

    public Task<ApiResult<PagedResultDto<LeaderboardEntryDto>>> GetLeaderboardAsync(
        GameMode? gameMode = null,
        DifficultyLevel? difficulty = null,
        int pageNumber = 1,
        int pageSize = 15,
        CancellationToken cancellationToken = default)
    {
        var queryParts = new List<string>
        {
            $"pageNumber={Math.Max(1, pageNumber)}",
            $"pageSize={Math.Clamp(pageSize, 1, 100)}"
        };

        if (gameMode.HasValue)
        {
            queryParts.Add($"gameMode={(int)gameMode.Value}");
        }

        if (difficulty.HasValue)
        {
            queryParts.Add($"difficulty={(int)difficulty.Value}");
        }

        string url = $"api/leaderboard?{string.Join('&', queryParts)}";
        return SendAsync<PagedResultDto<LeaderboardEntryDto>>(
            HttpMethod.Get,
            url,
            cancellationToken: cancellationToken);
    }

    public Task<ApiResult> RecordMatchResultAsync(
        RecordScoreRequestDto request,
        string bearerToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SendNoContentAsync(
            HttpMethod.Post,
            "api/leaderboard/match-result",
            request,
            bearerToken,
            cancellationToken);
    }

    public Task<ApiResult<IReadOnlyList<LevelProgressDto>>> GetUserLevelProgressAsync(
        string bearerToken,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<IReadOnlyList<LevelProgressDto>>(
            HttpMethod.Get,
            "api/leaderboard/progress",
            bearerToken: bearerToken,
            cancellationToken: cancellationToken);
    }
}
