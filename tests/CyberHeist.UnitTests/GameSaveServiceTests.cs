using CyberHeist.Application.Abstractions.Persistence;
using CyberHeist.Application.DTOs.Engine;
using CyberHeist.Application.DTOs.Saves;
using CyberHeist.Application.Services;
using CyberHeist.Domain.Entities;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;

namespace CyberHeist.UnitTests;

public sealed class GameSaveServiceTests
{
    [Fact]
    public async Task SaveAsync_EmptySlotName_ThrowsDomainException()
    {
        var repository = new InMemoryGameSaveRepository();
        var service = new GameSaveService(repository, NullLogger<GameSaveService>.Instance);
        var request = new SaveGameRequestDto("   ", CreateSampleSnapshot());

        await Assert.ThrowsAsync<DomainException>(() =>
            service.SaveAsync("user-1", request));
    }

    [Fact]
    public async Task SaveAsync_ValidRequest_PersistsAndReturnsSummary()
    {
        var repository = new InMemoryGameSaveRepository();
        var service = new GameSaveService(repository, NullLogger<GameSaveService>.Instance);
        var request = new SaveGameRequestDto("  Slot-Alpha  ", CreateSampleSnapshot());

        var summary = await service.SaveAsync("user-1", request);

        Assert.Equal("Slot-Alpha", summary.SlotName);
        Assert.Equal(GameMode.SinglePlayer, summary.GameMode);
        Assert.Equal(DifficultyLevel.Medium, summary.Difficulty);
        Assert.Equal("level-1-medium", summary.MapKey);
    }

    [Fact]
    public async Task LoadAsync_DifferentUser_ReturnsNullForIdorProtection()
    {
        var repository = new InMemoryGameSaveRepository();
        var service = new GameSaveService(repository, NullLogger<GameSaveService>.Instance);
        var saved = await service.SaveAsync(
            "owner-user",
            new SaveGameRequestDto("SecretSlot", CreateSampleSnapshot()));

        var loadedByOtherUser = await service.LoadAsync("other-user", saved.Id);
        var loadedByOwner = await service.LoadAsync("owner-user", saved.Id);

        Assert.Null(loadedByOtherUser);
        Assert.NotNull(loadedByOwner);
        Assert.Equal("level-1-medium", loadedByOwner.MapKey);
    }

    [Fact]
    public async Task DeleteAsync_DifferentUser_ReturnsFalseForIdorProtection()
    {
        var repository = new InMemoryGameSaveRepository();
        var service = new GameSaveService(repository, NullLogger<GameSaveService>.Instance);
        var saved = await service.SaveAsync(
            "owner-user",
            new SaveGameRequestDto("ProtectedSlot", CreateSampleSnapshot()));

        bool deletedByOther = await service.DeleteAsync("other-user", saved.Id);
        bool deletedByOwner = await service.DeleteAsync("owner-user", saved.Id);

        Assert.False(deletedByOther);
        Assert.True(deletedByOwner);
    }

    private static GameStateSnapshotDto CreateSampleSnapshot() => new()
    {
        SchemaVersion = 1,
        Status = GameStatus.Running,
        Mode = GameMode.SinglePlayer,
        Difficulty = DifficultyLevel.Medium,
        LevelNumber = 1,
        MapKey = "level-1-medium",
        MapName = "Veri Merkezi #1",
        Width = 15,
        Height = 15
    };

    private sealed class InMemoryGameSaveRepository : IGameSaveRepository
    {
        private readonly List<GameSave> _saves = [];

        public Task<IReadOnlyList<SaveGameSummaryDto>> GetUserSaveSummariesAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<SaveGameSummaryDto> result = _saves
                .Where(s => s.UserId == userId && !s.IsDeleted)
                .Select(s => new SaveGameSummaryDto(
                    s.Id,
                    s.SlotName,
                    s.GameMode,
                    s.Difficulty,
                    s.RivalDifficulty,
                    s.LevelNumber,
                    s.MapKey,
                    s.UpdatedAtUtc))
                .ToList();

            return Task.FromResult(result);
        }

        public Task<GameSave?> GetByIdForUserAsync(
            Guid saveId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var match = _saves.FirstOrDefault(s =>
                s.Id == saveId && s.UserId == userId && !s.IsDeleted);
            return Task.FromResult(match);
        }

        public Task<GameSave?> GetBySlotNameForUserAsync(
            string userId,
            string slotName,
            CancellationToken cancellationToken = default)
        {
            var match = _saves.FirstOrDefault(s =>
                s.UserId == userId && s.SlotName == slotName && !s.IsDeleted);
            return Task.FromResult(match);
        }

        public Task AddAsync(GameSave save, CancellationToken cancellationToken = default)
        {
            _saves.Add(save);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(GameSave save, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<bool> SoftDeleteAsync(
            Guid saveId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var match = _saves.FirstOrDefault(s =>
                s.Id == saveId && s.UserId == userId && !s.IsDeleted);
            if (match is null)
            {
                return Task.FromResult(false);
            }

            match.IsDeleted = true;
            return Task.FromResult(true);
        }
    }
}
