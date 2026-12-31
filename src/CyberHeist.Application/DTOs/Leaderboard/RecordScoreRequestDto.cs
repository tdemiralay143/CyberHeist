using System.ComponentModel.DataAnnotations;
using CyberHeist.Application.DTOs.Heatmap;
using CyberHeist.Domain.Enums;

namespace CyberHeist.Application.DTOs.Leaderboard;

public sealed record RecordScoreRequestDto(
    GameMode GameMode,
    DifficultyLevel Difficulty,
    DifficultyLevel? RivalDifficulty,
    [Range(1, 100, ErrorMessage = "Bölüm numarası 1 ile 100 arasında olmalıdır.")]
    int LevelNumber,
    [Range(0, 10_000_000, ErrorMessage = "Skor değeri geçerli aralıkta değil.")]
    int Score,
    [Range(0, 86_400, ErrorMessage = "Geçen süre geçerli aralıkta değil.")]
    double ElapsedSeconds,
    [Range(0, 100, ErrorMessage = "Hacklenen sunucu sayısı geçerli aralıkta değil.")]
    int ServersHacked,
    bool IsVictory,
    [Required(ErrorMessage = "Harita anahtarı zorunludur.")]
    [StringLength(40, MinimumLength = 1, ErrorMessage = "Harita anahtarı en fazla 40 karakter olabilir.")]
    string MapKey,
    IReadOnlyList<HeatmapCellDto>? SessionHeatmapVisits = null,
    [StringLength(50, ErrorMessage = "2. oyuncu adı en fazla 50 karakter olabilir.")]
    string? SecondPlayerName = null);
