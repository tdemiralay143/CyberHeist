using CyberHeist.Application.DTOs.Engine;
using CyberHeist.Application.DTOs.Saves;

namespace CyberHeist.Web.Services.ApiClients;

public interface IGameSaveApiClient
{
    Task<ApiResult<IReadOnlyList<SaveGameSummaryDto>>> ListSavesAsync(
        string bearerToken,
        CancellationToken cancellationToken = default);

    Task<ApiResult<GameStateSnapshotDto>> LoadGameAsync(
        Guid saveId,
        string bearerToken,
        CancellationToken cancellationToken = default);

    Task<ApiResult<SaveGameSummaryDto>> SaveGameAsync(
        SaveGameRequestDto request,
        string bearerToken,
        CancellationToken cancellationToken = default);

    Task<ApiResult> DeleteSaveAsync(
        Guid saveId,
        string bearerToken,
        CancellationToken cancellationToken = default);
}
