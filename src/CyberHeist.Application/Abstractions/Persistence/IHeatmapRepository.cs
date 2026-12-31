using CyberHeist.Application.DTOs.Heatmap;

namespace CyberHeist.Application.Abstractions.Persistence;

public interface IHeatmapRepository
{
    Task<IReadOnlyList<HeatmapCellDto>> GetUserMapHeatmapAsync(
        string userId,
        string mapKey,
        CancellationToken cancellationToken = default);

    Task UpsertVisitsAsync(
        string userId,
        string mapKey,
        IReadOnlyList<HeatmapCellDto> visits,
        CancellationToken cancellationToken = default);
}
