using CyberHeist.Application.DTOs.Heatmap;

namespace CyberHeist.Web.Services.ApiClients;

public sealed class HeatmapApiClient : ApiClientBase, IHeatmapApiClient
{
    public HeatmapApiClient(
        IHttpClientFactory httpClientFactory,
        ILogger<HeatmapApiClient> logger)
        : base(httpClientFactory, logger)
    {
    }

    public Task<ApiResult<IReadOnlyList<HeatmapCellDto>>> GetHeatmapAsync(
        string mapKey,
        string bearerToken,
        CancellationToken cancellationToken = default)
    {
        string encodedKey = Uri.EscapeDataString(mapKey.Trim());
        return SendAsync<IReadOnlyList<HeatmapCellDto>>(
            HttpMethod.Get,
            $"api/heatmap/{encodedKey}",
            bearerToken: bearerToken,
            cancellationToken: cancellationToken);
    }
}
