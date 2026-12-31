using CyberHeist.Application.DTOs.Heatmap;

namespace CyberHeist.Application.Abstractions.Services;

public interface IHeatmapService
{
    Task<IReadOnlyList<HeatmapCellDto>> GetUserHeatmapAsync(
        string userId,
        string mapKey,
        CancellationToken cancellationToken = default);

    Task RecordVisitsAsync(
        string userId,
        string mapKey,
        IReadOnlyList<HeatmapCellDto> visits,
        CancellationToken cancellationToken = default);
}
