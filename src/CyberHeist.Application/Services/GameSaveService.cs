using System.Text.Json;
using CyberHeist.Application.Abstractions.Persistence;
using CyberHeist.Application.Abstractions.Services;
using CyberHeist.Application.DTOs.Engine;
using CyberHeist.Application.DTOs.Saves;
using CyberHeist.Domain.Entities;
using CyberHeist.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace CyberHeist.Application.Services;

public sealed class GameSaveService : IGameSaveService
{
    private const int MaxSlotNameLength = 80;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IGameSaveRepository _saveRepository;
    private readonly ILogger<GameSaveService> _logger;

    public GameSaveService(
        IGameSaveRepository saveRepository,
        ILogger<GameSaveService> logger)
    {
        _saveRepository = saveRepository ?? throw new ArgumentNullException(nameof(saveRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<SaveGameSummaryDto> SaveAsync(
        string userId,
        SaveGameRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Snapshot);

        string slotName = request.SlotName.Trim();
        if (string.IsNullOrWhiteSpace(slotName))
        {
            throw new DomainException("Kayıt slot adı boş olamaz.");
        }

        if (slotName.Length > MaxSlotNameLength)
        {
            slotName = slotName[..MaxSlotNameLength];
        }

        string json = JsonSerializer.Serialize(request.Snapshot, SerializerOptions);
        var now = DateTime.UtcNow;

        var existing = await _saveRepository.GetBySlotNameForUserAsync(userId, slotName, cancellationToken);
        if (existing is not null)
        {
            existing.GameMode = request.Snapshot.Mode;
            existing.Difficulty = request.Snapshot.Difficulty;
            existing.RivalDifficulty = request.Snapshot.RivalDifficulty;
            existing.LevelNumber = request.Snapshot.LevelNumber;
            existing.MapKey = request.Snapshot.MapKey;
            existing.SerializedStateJson = json;
            existing.SchemaVersion = request.Snapshot.SchemaVersion;
            existing.UpdatedAtUtc = now;

            await _saveRepository.UpdateAsync(existing, cancellationToken);

            return MapToSummary(existing);
        }

        var entity = new GameSave
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SlotName = slotName,
            GameMode = request.Snapshot.Mode,
            Difficulty = request.Snapshot.Difficulty,
            RivalDifficulty = request.Snapshot.RivalDifficulty,
            LevelNumber = request.Snapshot.LevelNumber,
            MapKey = request.Snapshot.MapKey,
            SerializedStateJson = json,
            SchemaVersion = request.Snapshot.SchemaVersion,
            UpdatedAtUtc = now,
            IsDeleted = false
        };

        await _saveRepository.AddAsync(entity, cancellationToken);
        return MapToSummary(entity);
    }

    public Task<IReadOnlyList<SaveGameSummaryDto>> ListUserSavesAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        return _saveRepository.GetUserSaveSummariesAsync(userId, cancellationToken);
    }

    public async Task<GameStateSnapshotDto?> LoadAsync(
        string userId,
        Guid saveId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        var save = await _saveRepository.GetByIdForUserAsync(saveId, userId, cancellationToken);
        if (save is null)
        {
            return null;
        }

        try
        {
            var snapshot = JsonSerializer.Deserialize<GameStateSnapshotDto>(
                save.SerializedStateJson,
                SerializerOptions);

            if (snapshot is null)
            {
                throw new DomainException("Kayıtlı oyun verisi okunamadı.");
            }

            return snapshot;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Kayıtlı oyun JSON verisi çözümlenemedi. SaveId: {SaveId}", saveId);
            throw new DomainException("Kayıtlı oyun dosyası bozuk görünüyor.", ex);
        }
    }

    public Task<bool> DeleteAsync(
        string userId,
        Guid saveId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        return _saveRepository.SoftDeleteAsync(saveId, userId, cancellationToken);
    }

    private static void ValidateUserId(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new DomainException("Geçerli bir kullanıcı kimliği gereklidir.");
        }
    }

    private static SaveGameSummaryDto MapToSummary(GameSave save) =>
        new(
            save.Id,
            save.SlotName,
            save.GameMode,
            save.Difficulty,
            save.RivalDifficulty,
            save.LevelNumber,
            save.MapKey,
            save.UpdatedAtUtc);
}
