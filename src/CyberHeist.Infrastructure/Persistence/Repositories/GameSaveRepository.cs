using CyberHeist.Application.Abstractions.Persistence;
using CyberHeist.Application.DTOs.Saves;
using CyberHeist.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CyberHeist.Infrastructure.Persistence.Repositories;

public sealed class GameSaveRepository : IGameSaveRepository
{
    private readonly CyberHeistDbContext _dbContext;

    public GameSaveRepository(CyberHeistDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<IReadOnlyList<SaveGameSummaryDto>> GetUserSaveSummariesAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.GameSaves
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.UpdatedAtUtc)
            .Take(50)
            .Select(s => new SaveGameSummaryDto(
                s.Id,
                s.SlotName,
                s.GameMode,
                s.Difficulty,
                s.RivalDifficulty,
                s.LevelNumber,
                s.MapKey,
                s.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public Task<GameSave?> GetByIdForUserAsync(
        Guid saveId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.GameSaves
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == saveId && s.UserId == userId, cancellationToken);
    }

    public Task<GameSave?> GetBySlotNameForUserAsync(
        string userId,
        string slotName,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.GameSaves
            .FirstOrDefaultAsync(s => s.UserId == userId && s.SlotName == slotName, cancellationToken);
    }

    public async Task AddAsync(GameSave save, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(save);
        await _dbContext.GameSaves.AddAsync(save, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(GameSave save, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(save);
        _dbContext.GameSaves.Update(save);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> SoftDeleteAsync(
        Guid saveId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _dbContext.GameSaves
            .FirstOrDefaultAsync(s => s.Id == saveId && s.UserId == userId, cancellationToken);

        if (entity is null)
        {
            return false;
        }

        entity.IsDeleted = true;
        entity.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
