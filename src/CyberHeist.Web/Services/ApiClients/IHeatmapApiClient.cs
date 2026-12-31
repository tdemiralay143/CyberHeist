using CyberHeist.Application.DTOs.Heatmap;

namespace CyberHeist.Web.Services.ApiClients;

public interface IHeatmapApiClient
{
    Task<ApiResult<IReadOnlyList<HeatmapCellDto>>> GetHeatmapAsync(
        string mapKey,
        string bearerToken,
        CancellationToken cancellationToken = default);
}
