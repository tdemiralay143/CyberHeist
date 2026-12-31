using CyberHeist.Application.DTOs.Engine;
using CyberHeist.Application.DTOs.Saves;

namespace CyberHeist.Web.Services.ApiClients;

public sealed class GameSaveApiClient : ApiClientBase, IGameSaveApiClient
{
    public GameSaveApiClient(
        IHttpClientFactory httpClientFactory,
        ILogger<GameSaveApiClient> logger)
        : base(httpClientFactory, logger)
    {
    }

    public Task<ApiResult<IReadOnlyList<SaveGameSummaryDto>>> ListSavesAsync(
        string bearerToken,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<IReadOnlyList<SaveGameSummaryDto>>(
            HttpMethod.Get,
            "api/saves",
            bearerToken: bearerToken,
            cancellationToken: cancellationToken);
    }

    public Task<ApiResult<GameStateSnapshotDto>> LoadGameAsync(
        Guid saveId,
        string bearerToken,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<GameStateSnapshotDto>(
            HttpMethod.Get,
            $"api/saves/{saveId}",
            bearerToken: bearerToken,
            cancellationToken: cancellationToken);
    }

    public Task<ApiResult<SaveGameSummaryDto>> SaveGameAsync(
        SaveGameRequestDto request,
        string bearerToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SendAsync<SaveGameSummaryDto>(
            HttpMethod.Post,
            "api/saves",
            request,
            bearerToken,
            cancellationToken);
    }

    public Task<ApiResult> DeleteSaveAsync(
        Guid saveId,
        string bearerToken,
        CancellationToken cancellationToken = default)
    {
        return SendNoContentAsync(
            HttpMethod.Delete,
            $"api/saves/{saveId}",
            bearerToken: bearerToken,
            cancellationToken: cancellationToken);
    }
}
