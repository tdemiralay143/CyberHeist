using System.ComponentModel.DataAnnotations;
using CyberHeist.Application.DTOs.Heatmap;
using CyberHeist.Domain.Enums;

namespace CyberHeist.Application.DTOs.Leaderboard;

public sealed record RecordScoreRequestDto(
    GameMode GameMode,
    DifficultyLevel Difficulty,
    DifficultyLevel? RivalDifficulty,
    [property: Range(1, 100, ErrorMessage = "Bölüm numarası 1 ile 100 arasında olmalıdır.")]
    int LevelNumber,
    [property: Range(0, 10_000_000, ErrorMessage = "Skor değeri geçerli aralıkta değil.")]
    int Score,
    [property: Range(0, 86_400, ErrorMessage = "Geçen süre geçerli aralıkta değil.")]
    double ElapsedSeconds,
    [property: Range(0, 100, ErrorMessage = "Hacklenen sunucu sayısı geçerli aralıkta değil.")]
    int ServersHacked,
    bool IsVictory,
    [property: Required(ErrorMessage = "Harita anahtarı zorunludur.")]
    [property: StringLength(40, MinimumLength = 1, ErrorMessage = "Harita anahtarı en fazla 40 karakter olabilir.")]
    string MapKey,
    IReadOnlyList<HeatmapCellDto>? SessionHeatmapVisits = null);
