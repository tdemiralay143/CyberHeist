using CyberHeist.Application.Abstractions.Persistence;
using CyberHeist.Application.DTOs.Heatmap;
using CyberHeist.Application.DTOs.Leaderboard;
using CyberHeist.Application.Services;
using CyberHeist.Domain.Entities;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.Exceptions;

namespace CyberHeist.UnitTests;

public sealed class LeaderboardServiceTests
{
    [Fact]
    public async Task RecordMatchResultAsync_WithHeatmapVisits_ExecutesAtomicallyInTransaction()
    {
        var scoreRepo = new FakeGameScoreRepository();
        var heatmapRepo = new FakeHeatmapRepository();
        var unitOfWork = new FakeUnitOfWork();
        var service = new LeaderboardService(scoreRepo, heatmapRepo, unitOfWork);

        var request = new RecordScoreRequestDto(
            GameMode.SinglePlayer,
            DifficultyLevel.Hard,
            null,
            LevelNumber: 2,
            Score: 2750,
            ElapsedSeconds: 92.4,
            ServersHacked: 6,
            IsVictory: true,
            MapKey: "level-2-hard",
            SessionHeatmapVisits:
            [
                new HeatmapCellDto(3, 4, 2),
                new HeatmapCellDto(5, 6, 0)
            ]);

        await service.RecordMatchResultAsync("user-42", request);

        Assert.Equal(1, unitOfWork.TransactionCount);
        Assert.Single(scoreRepo.Scores);
        Assert.Equal(2750, scoreRepo.Scores[0].Score);
        Assert.Single(heatmapRepo.RecordedVisits);
        Assert.Equal(3, heatmapRepo.RecordedVisits[0].X);
    }

    [Fact]
    public async Task RecordMatchResultAsync_WithoutHeatmapVisits_SavesScoreWithoutTransaction()
    {
        var scoreRepo = new FakeGameScoreRepository();
        var heatmapRepo = new FakeHeatmapRepository();
        var unitOfWork = new FakeUnitOfWork();
        var service = new LeaderboardService(scoreRepo, heatmapRepo, unitOfWork);

        var request = new RecordScoreRequestDto(
            GameMode.VsAi,
            DifficultyLevel.Medium,
            DifficultyLevel.Hard,
            LevelNumber: 1,
            Score: 1900,
            ElapsedSeconds: 61.0,
            ServersHacked: 4,
            IsVictory: true,
            MapKey: "level-1-medium",
            SessionHeatmapVisits: null);

        await service.RecordMatchResultAsync("user-42", request);

        Assert.Equal(0, unitOfWork.TransactionCount);
        Assert.Single(scoreRepo.Scores);
        Assert.Empty(heatmapRepo.RecordedVisits);
    }

    [Fact]
    public async Task GetLeaderboardAsync_OutOfRangePagination_ClampsPageNumberAndPageSize()
    {
        var scoreRepo = new FakeGameScoreRepository();
        var heatmapRepo = new FakeHeatmapRepository();
        var unitOfWork = new FakeUnitOfWork();
        var service = new LeaderboardService(scoreRepo, heatmapRepo, unitOfWork);

        await service.GetLeaderboardAsync(pageNumber: -5, pageSize: 500);

        Assert.Equal(1, scoreRepo.LastPageNumber);
        Assert.Equal(100, scoreRepo.LastPageSize);
    }

    [Fact]
    public async Task RecordMatchResultAsync_EmptyUserId_ThrowsDomainException()
    {
        var scoreRepo = new FakeGameScoreRepository();
        var heatmapRepo = new FakeHeatmapRepository();
        var unitOfWork = new FakeUnitOfWork();
        var service = new LeaderboardService(scoreRepo, heatmapRepo, unitOfWork);

        var request = new RecordScoreRequestDto(
            GameMode.SinglePlayer,
            DifficultyLevel.Easy,
            null,
            LevelNumber: 1,
            Score: 500,
            ElapsedSeconds: 30,
            ServersHacked: 2,
            IsVictory: false,
            MapKey: "level-1-easy");

        await Assert.ThrowsAsync<DomainException>(() =>
            service.RecordMatchResultAsync(" ", request));
    }

    [Fact]
    public async Task GetUserLevelProgressAsync_ReturnsHighestCompletedLevelPerModeAndDifficulty()
    {
        var scoreRepo = new FakeGameScoreRepository();
        scoreRepo.Scores.AddRange(
        [
            new GameScore { Id = Guid.NewGuid(), UserId = "user-7", GameMode = GameMode.SinglePlayer, Difficulty = DifficultyLevel.Easy, LevelNumber = 3, IsVictory = true },
            new GameScore { Id = Guid.NewGuid(), UserId = "user-7", GameMode = GameMode.SinglePlayer, Difficulty = DifficultyLevel.Easy, LevelNumber = 9, IsVictory = true },
            new GameScore { Id = Guid.NewGuid(), UserId = "user-7", GameMode = GameMode.SinglePlayer, Difficulty = DifficultyLevel.Easy, LevelNumber = 12, IsVictory = false },
            new GameScore { Id = Guid.NewGuid(), UserId = "user-7", GameMode = GameMode.VsAi, Difficulty = DifficultyLevel.Hard, LevelNumber = 5, IsVictory = true },
            new GameScore { Id = Guid.NewGuid(), UserId = "other-user", GameMode = GameMode.SinglePlayer, Difficulty = DifficultyLevel.Easy, LevelNumber = 50, IsVictory = true }
        ]);

        var service = new LeaderboardService(scoreRepo, new FakeHeatmapRepository(), new FakeUnitOfWork());
        var progress = await service.GetUserLevelProgressAsync("user-7");

        Assert.Equal(2, progress.Count);
        Assert.Contains(progress, p => p.GameMode == GameMode.SinglePlayer && p.Difficulty == DifficultyLevel.Easy && p.HighestCompletedLevel == 9);
        Assert.Contains(progress, p => p.GameMode == GameMode.VsAi && p.Difficulty == DifficultyLevel.Hard && p.HighestCompletedLevel == 5);
    }

    [Fact]
    public async Task GetUserLevelProgressAsync_EmptyUserId_ThrowsDomainException()
    {
        var service = new LeaderboardService(new FakeGameScoreRepository(), new FakeHeatmapRepository(), new FakeUnitOfWork());

        await Assert.ThrowsAsync<DomainException>(() =>
            service.GetUserLevelProgressAsync(" "));
    }

    [Theory]
    [InlineData(GameMode.LocalTwoPlayer, "  Shadow_2  ", "Shadow_2")]
    [InlineData(GameMode.LocalAsymmetric, "  CyberGuard  ", "CyberGuard")]
    [InlineData(GameMode.LocalTwoPlayer, "   ", null)]
    [InlineData(GameMode.SinglePlayer, "Shadow_2", null)]
    [InlineData(GameMode.VsAi, "Shadow_2", null)]
    public async Task RecordMatchResultAsync_SecondPlayerName_SavedOnlyForLocalTwoPlayerModesAndTrimmed(
        GameMode mode,
        string? inputName,
        string? expectedSavedName)
    {
        var scoreRepo = new FakeGameScoreRepository();
        var service = new LeaderboardService(scoreRepo, new FakeHeatmapRepository(), new FakeUnitOfWork());

        var request = new RecordScoreRequestDto(
            GameMode: mode,
            Difficulty: DifficultyLevel.Medium,
            RivalDifficulty: mode == GameMode.VsAi ? DifficultyLevel.Medium : null,
            LevelNumber: 1,
            Score: 1500,
            ElapsedSeconds: 42.5,
            ServersHacked: 5,
            IsVictory: true,
            MapKey: "level-1-medium",
            SessionHeatmapVisits: null,
            SecondPlayerName: inputName);

        await service.RecordMatchResultAsync("user-42", request);

        Assert.Single(scoreRepo.Scores);
        Assert.Equal(expectedSavedName, scoreRepo.Scores[0].SecondPlayerName);
    }

    [Fact]
    public async Task RecordMatchResultAsync_SecondPlayerNameExceeds50Chars_TruncatesTo50Chars()
    {
        var scoreRepo = new FakeGameScoreRepository();
        var service = new LeaderboardService(scoreRepo, new FakeHeatmapRepository(), new FakeUnitOfWork());
        string longName = new string('A', 65);

        var request = new RecordScoreRequestDto(
            GameMode: GameMode.LocalTwoPlayer,
            Difficulty: DifficultyLevel.Easy,
            RivalDifficulty: null,
            LevelNumber: 1,
            Score: 1200,
            ElapsedSeconds: 35.0,
            ServersHacked: 5,
            IsVictory: true,
            MapKey: "level-1-easy",
            SessionHeatmapVisits: null,
            SecondPlayerName: $"  {longName}  ");

        await service.RecordMatchResultAsync("user-42", request);

        Assert.Single(scoreRepo.Scores);
        Assert.NotNull(scoreRepo.Scores[0].SecondPlayerName);
        Assert.Equal(50, scoreRepo.Scores[0].SecondPlayerName!.Length);
    }

    [Theory]
    [InlineData(GameMode.LocalTwoPlayer)]
    [InlineData(GameMode.LocalAsymmetric)]
    public async Task RecordMatchResultAsync_TwoPlayerMode_TrimsAndPersistsSecondPlayerName(GameMode mode)
    {
        var scoreRepo = new FakeGameScoreRepository();
        var service = new LeaderboardService(scoreRepo, new FakeHeatmapRepository(), new FakeUnitOfWork());

        var request = new RecordScoreRequestDto(
            mode,
            DifficultyLevel.Medium,
            null,
            LevelNumber: 3,
            Score: 2100,
            ElapsedSeconds: 55.2,
            ServersHacked: 5,
            IsVictory: true,
            MapKey: "dc-gamma",
            SessionHeatmapVisits: null,
            SecondPlayerName: "  CyberGhost  ");

        await service.RecordMatchResultAsync("user-42", request);

        Assert.Single(scoreRepo.Scores);
        Assert.Equal("CyberGhost", scoreRepo.Scores[0].SecondPlayerName);
    }

    [Theory]
    [InlineData(GameMode.SinglePlayer)]
    [InlineData(GameMode.VsAi)]
    public async Task RecordMatchResultAsync_NonLocalTwoPlayerMode_IgnoresSecondPlayerName(GameMode mode)
    {
        var scoreRepo = new FakeGameScoreRepository();
        var service = new LeaderboardService(scoreRepo, new FakeHeatmapRepository(), new FakeUnitOfWork());

        var request = new RecordScoreRequestDto(
            mode,
            DifficultyLevel.Medium,
            mode == GameMode.VsAi ? DifficultyLevel.Medium : null,
            LevelNumber: 1,
            Score: 1500,
            ElapsedSeconds: 48.0,
            ServersHacked: 5,
            IsVictory: true,
            MapKey: "dc-alpha",
            SessionHeatmapVisits: null,
            SecondPlayerName: "CyberGhost");

        await service.RecordMatchResultAsync("user-42", request);

        Assert.Single(scoreRepo.Scores);
        Assert.Null(scoreRepo.Scores[0].SecondPlayerName);
    }

    private sealed class FakeGameScoreRepository : IGameScoreRepository
    {
        public List<GameScore> Scores { get; } = [];
        public int LastPageNumber { get; private set; }
        public int LastPageSize { get; private set; }

        public Task AddAsync(GameScore score, CancellationToken cancellationToken = default)
        {
            Scores.Add(score);
            return Task.CompletedTask;
        }

        public Task<(IReadOnlyList<LeaderboardEntryDto> Items, int TotalCount)> GetLeaderboardPageAsync(
            GameMode? gameMode,
            DifficultyLevel? difficulty,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            LastPageNumber = pageNumber;
            LastPageSize = pageSize;
            return Task.FromResult<(IReadOnlyList<LeaderboardEntryDto>, int)>(([], 0));
        }

        public Task<bool> SoftDeleteAsync(Guid scoreId, CancellationToken cancellationToken = default)
        {
            var match = Scores.FirstOrDefault(s => s.Id == scoreId && !s.IsDeleted);
            if (match is null)
            {
                return Task.FromResult(false);
            }

            match.IsDeleted = true;
            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<LevelProgressDto>> GetUserLevelProgressAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<LevelProgressDto> result = Scores
                .Where(s => !s.IsDeleted && s.UserId == userId && s.IsVictory)
                .GroupBy(s => new { s.GameMode, s.Difficulty })
                .Select(g => new LevelProgressDto(
                    g.Key.GameMode,
                    g.Key.Difficulty,
                    g.Max(s => s.LevelNumber)))
                .ToList();

            return Task.FromResult(result);
        }
    }

    private sealed class FakeHeatmapRepository : IHeatmapRepository
    {
        public List<HeatmapCellDto> RecordedVisits { get; } = [];

        public Task<IReadOnlyList<HeatmapCellDto>> GetUserMapHeatmapAsync(
            string userId,
            string mapKey,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<HeatmapCellDto>>(RecordedVisits);
        }

        public Task UpsertVisitsAsync(
            string userId,
            string mapKey,
            IReadOnlyList<HeatmapCellDto> visits,
            CancellationToken cancellationToken = default)
        {
            RecordedVisits.AddRange(visits);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int TransactionCount { get; private set; }

        public async Task ExecuteInTransactionAsync(
            Func<CancellationToken, Task> operation,
            CancellationToken cancellationToken = default)
        {
            TransactionCount++;
            await operation(cancellationToken);
        }
    }
}
