using CyberHeist.Application.Abstractions.Persistence;
using CyberHeist.Application.Abstractions.Services;
using CyberHeist.Application.DTOs.Leaderboard;
using CyberHeist.Domain.Entities;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.Exceptions;

namespace CyberHeist.Application.Services;

public sealed class LeaderboardService : ILeaderboardService
{
    private const int MinPageSize = 1;
    private const int MaxPageSize = 100;

    private readonly IGameScoreRepository _scoreRepository;
    private readonly IHeatmapRepository _heatmapRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LeaderboardService(
        IGameScoreRepository scoreRepository,
        IHeatmapRepository heatmapRepository,
        IUnitOfWork unitOfWork)
    {
        _scoreRepository = scoreRepository ?? throw new ArgumentNullException(nameof(scoreRepository));
        _heatmapRepository = heatmapRepository ?? throw new ArgumentNullException(nameof(heatmapRepository));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task RecordMatchResultAsync(
        string userId,
        RecordScoreRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new DomainException("Skor kaydı için geçerli kullanıcı kimliği gereklidir.");
        }

        ArgumentNullException.ThrowIfNull(request);

        string? secondPlayerName = NormalizeSecondPlayerName(request.GameMode, request.SecondPlayerName);

        var scoreEntity = new GameScore
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SecondPlayerName = secondPlayerName,
            GameMode = request.GameMode,
            Difficulty = request.Difficulty,
            RivalDifficulty = request.RivalDifficulty,
            LevelNumber = Math.Max(1, request.LevelNumber),
            Score = Math.Max(0, request.Score),
            ElapsedSeconds = Math.Max(0, request.ElapsedSeconds),
            ServersHacked = Math.Max(0, request.ServersHacked),
            IsVictory = request.IsVictory,
            PlayedAtUtc = DateTime.UtcNow,
            IsDeleted = false
        };

        var validVisits = request.SessionHeatmapVisits?
            .Where(v => v.VisitCount > 0)
            .ToList();

        if (validVisits is { Count: > 0 } && !string.IsNullOrWhiteSpace(request.MapKey))
        {
            await _unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                await _scoreRepository.AddAsync(scoreEntity, ct);
                await _heatmapRepository.UpsertVisitsAsync(userId, request.MapKey.Trim(), validVisits, ct);
            }, cancellationToken);
        }
        else
        {
            await _scoreRepository.AddAsync(scoreEntity, cancellationToken);
        }
    }

    public Task<(IReadOnlyList<LeaderboardEntryDto> Items, int TotalCount)> GetLeaderboardAsync(
        GameMode? gameMode = null,
        DifficultyLevel? difficulty = null,
        int pageNumber = 1,
        int pageSize = 15,
        CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(1, pageNumber);
        int safeSize = Math.Clamp(pageSize, MinPageSize, MaxPageSize);

        return _scoreRepository.GetLeaderboardPageAsync(
            gameMode,
            difficulty,
            safePage,
            safeSize,
            cancellationToken);
    }

    public Task<IReadOnlyList<LevelProgressDto>> GetUserLevelProgressAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new DomainException("Bölüm ilerlemesi sorgusu için geçerli kullanıcı kimliği gereklidir.");
        }

        return _scoreRepository.GetUserLevelProgressAsync(userId, cancellationToken);
    }

    private static string? NormalizeSecondPlayerName(GameMode gameMode, string? rawName)
    {
        if (gameMode is not (GameMode.LocalTwoPlayer or GameMode.LocalAsymmetric))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(rawName))
        {
            return null;
        }

        string trimmed = rawName.Trim();
        return trimmed.Length > 50 ? trimmed[..50] : trimmed;
    }
}
