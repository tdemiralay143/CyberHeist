using CyberHeist.Application.DTOs.Saves;
using CyberHeist.Domain.Entities;

namespace CyberHeist.Application.Abstractions.Persistence;

public interface IGameSaveRepository
{
    Task<IReadOnlyList<SaveGameSummaryDto>> GetUserSaveSummariesAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<GameSave?> GetByIdForUserAsync(
        Guid saveId,
        string userId,
        CancellationToken cancellationToken = default);

    Task<GameSave?> GetBySlotNameForUserAsync(
        string userId,
        string slotName,
        CancellationToken cancellationToken = default);

    Task AddAsync(GameSave save, CancellationToken cancellationToken = default);

    Task UpdateAsync(GameSave save, CancellationToken cancellationToken = default);

    Task<bool> SoftDeleteAsync(
        Guid saveId,
        string userId,
        CancellationToken cancellationToken = default);
}
