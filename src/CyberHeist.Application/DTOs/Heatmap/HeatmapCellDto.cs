using System.ComponentModel.DataAnnotations;

namespace CyberHeist.Application.DTOs.Heatmap;

public sealed record HeatmapCellDto(
    [property: Range(0, 200, ErrorMessage = "X koordinatı 0 ile 200 arasında olmalıdır.")]
    int X,
    [property: Range(0, 200, ErrorMessage = "Y koordinatı 0 ile 200 arasında olmalıdır.")]
    int Y,
    [property: Range(1, 100_000, ErrorMessage = "Ziyaret sayısı 1 ile 100.000 arasında olmalıdır.")]
    int VisitCount);
