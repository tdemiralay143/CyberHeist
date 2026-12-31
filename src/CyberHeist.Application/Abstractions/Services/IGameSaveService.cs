using CyberHeist.Application.DTOs.Engine;
using CyberHeist.Application.DTOs.Saves;

namespace CyberHeist.Application.Abstractions.Services;

public interface IGameSaveService
{
    Task<SaveGameSummaryDto> SaveAsync(
        string userId,
        SaveGameRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SaveGameSummaryDto>> ListUserSavesAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<GameStateSnapshotDto?> LoadAsync(
        string userId,
        Guid saveId,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        string userId,
        Guid saveId,
        CancellationToken cancellationToken = default);
}
