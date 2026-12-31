using CyberHeist.Application.Abstractions.Persistence;
using CyberHeist.Application.DTOs.Leaderboard;
using CyberHeist.Domain.Entities;
using CyberHeist.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CyberHeist.Infrastructure.Persistence.Repositories;

public sealed class GameScoreRepository : IGameScoreRepository
{
    private readonly CyberHeistDbContext _dbContext;

    public GameScoreRepository(CyberHeistDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task AddAsync(GameScore score, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(score);
        await _dbContext.GameScores.AddAsync(score, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<LeaderboardEntryDto> Items, int TotalCount)> GetLeaderboardPageAsync(
        GameMode? gameMode,
        DifficultyLevel? difficulty,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.GameScores.AsNoTracking();

        if (gameMode.HasValue)
        {
            baseQuery = baseQuery.Where(s => s.GameMode == gameMode.Value);
        }

        if (difficulty.HasValue)
        {
            baseQuery = baseQuery.Where(s => s.Difficulty == difficulty.Value);
        }

        int totalCount = await baseQuery.CountAsync(cancellationToken);

        var items = await baseQuery
            .Join(
                _dbContext.Users.AsNoTracking(),
                score => score.UserId,
                user => user.Id,
                (score, user) => new
                {
                    score.Id,
                    score.UserId,
                    DisplayName = !string.IsNullOrWhiteSpace(user.DisplayName)
                        ? user.DisplayName
                        : (user.UserName ?? "Anonim Hacker"),
                    score.GameMode,
                    score.Difficulty,
                    score.RivalDifficulty,
                    score.LevelNumber,
                    score.Score,
                    score.ElapsedSeconds,
                    score.ServersHacked,
                    score.IsVictory,
                    score.PlayedAtUtc,
                    score.SecondPlayerName
                })
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.ElapsedSeconds)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new LeaderboardEntryDto(
                x.Id,
                x.UserId,
                x.DisplayName,
                x.GameMode,
                x.Difficulty,
                x.RivalDifficulty,
                x.LevelNumber,
                x.Score,
                x.ElapsedSeconds,
                x.ServersHacked,
                x.IsVictory,
                x.PlayedAtUtc,
                x.SecondPlayerName))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> SoftDeleteAsync(Guid scoreId, CancellationToken cancellationToken = default)
    {
        var score = await _dbContext.GameScores
            .FirstOrDefaultAsync(s => s.Id == scoreId, cancellationToken);

        if (score is null)
        {
            return false;
        }

        score.IsDeleted = true;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<LevelProgressDto>> GetUserLevelProgressAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.GameScores
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.IsVictory)
            .GroupBy(s => new { s.GameMode, s.Difficulty })
            .Select(g => new LevelProgressDto(
                g.Key.GameMode,
                g.Key.Difficulty,
                g.Max(s => s.LevelNumber)))
            .ToListAsync(cancellationToken);
    }
}
