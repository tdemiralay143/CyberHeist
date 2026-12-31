using CyberHeist.Application.Abstractions.Persistence;
using CyberHeist.Application.Abstractions.Services;
using CyberHeist.Application.DTOs.Admin;
using CyberHeist.Application.DTOs.Common;
using CyberHeist.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberHeist.Infrastructure.Services;

public sealed class AdminService : IAdminService
{
    private const int MinPageSize = 1;
    private const int MaxPageSize = 100;

    private readonly CyberHeistDbContext _dbContext;
    private readonly IGameScoreRepository _scoreRepository;

    public AdminService(
        CyberHeistDbContext dbContext,
        IGameScoreRepository scoreRepository)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _scoreRepository = scoreRepository ?? throw new ArgumentNullException(nameof(scoreRepository));
    }

    public async Task<AdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        int totalUsers = await _dbContext.Users
            .AsNoTracking()
            .CountAsync(cancellationToken);

        int totalGamesPlayed = await _dbContext.GameScores
            .AsNoTracking()
            .CountAsync(cancellationToken);

        int totalActiveSaves = await _dbContext.GameSaves
            .AsNoTracking()
            .CountAsync(cancellationToken);

        int highestScore = await _dbContext.GameScores
            .AsNoTracking()
            .Select(s => (int?)s.Score)
            .MaxAsync(cancellationToken) ?? 0;

        return new AdminOverviewDto(
            totalUsers,
            totalGamesPlayed,
            totalActiveSaves,
            highestScore);
    }

    public async Task<PagedResultDto<AdminUserDto>> GetUsersAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(1, pageNumber);
        int safeSize = Math.Clamp(pageSize, MinPageSize, MaxPageSize);

        var usersQuery = _dbContext.Users.AsNoTracking();
        int totalCount = await usersQuery.CountAsync(cancellationToken);

        var pagedUsers = await usersQuery
            .OrderByDescending(u => u.CreatedAtUtc)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .Select(u => new
            {
                u.Id,
                DisplayName = !string.IsNullOrWhiteSpace(u.DisplayName)
                    ? u.DisplayName
                    : (u.UserName ?? "Anonim"),
                Email = u.Email ?? string.Empty,
                u.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        if (pagedUsers.Count == 0)
        {
            return new PagedResultDto<AdminUserDto>([], totalCount, safePage, safeSize);
        }

        var userIds = pagedUsers.Select(u => u.Id).ToList();

        var userRoleRows = await _dbContext.UserRoles
            .AsNoTracking()
            .Where(ur => userIds.Contains(ur.UserId))
            .Join(
                _dbContext.Roles.AsNoTracking(),
                ur => ur.RoleId,
                r => r.Id,
                (ur, r) => new { ur.UserId, RoleName = r.Name ?? string.Empty })
            .ToListAsync(cancellationToken);

        var roleLookup = userRoleRows
            .GroupBy(x => x.UserId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<string>)g
                    .Select(x => x.RoleName)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .OrderBy(name => name)
                    .ToList());

        var gameCountLookup = await _dbContext.GameScores
            .AsNoTracking()
            .Where(s => userIds.Contains(s.UserId))
            .GroupBy(s => s.UserId)
            .ToDictionaryAsync(
                g => g.Key,
                g => g.Count(),
                cancellationToken);

        var items = pagedUsers
            .Select(u => new AdminUserDto(
                u.Id,
                u.DisplayName,
                u.Email,
                roleLookup.TryGetValue(u.Id, out var roles) ? roles : [],
                u.CreatedAtUtc,
                gameCountLookup.TryGetValue(u.Id, out int count) ? count : 0))
            .ToList();

        return new PagedResultDto<AdminUserDto>(items, totalCount, safePage, safeSize);
    }

    public Task<bool> DeleteScoreAsync(Guid scoreId, CancellationToken cancellationToken = default)
    {
        return _scoreRepository.SoftDeleteAsync(scoreId, cancellationToken);
    }
}
