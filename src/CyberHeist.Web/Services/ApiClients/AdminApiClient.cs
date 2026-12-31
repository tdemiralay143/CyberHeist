using CyberHeist.Application.DTOs.Admin;
using CyberHeist.Application.DTOs.Common;

namespace CyberHeist.Web.Services.ApiClients;

public sealed class AdminApiClient : ApiClientBase, IAdminApiClient
{
    public AdminApiClient(
        IHttpClientFactory httpClientFactory,
        ILogger<AdminApiClient> logger)
        : base(httpClientFactory, logger)
    {
    }

    public Task<ApiResult<AdminOverviewDto>> GetOverviewAsync(
        string bearerToken,
        CancellationToken cancellationToken = default)
    {
        return SendAsync<AdminOverviewDto>(
            HttpMethod.Get,
            "api/admin/overview",
            bearerToken: bearerToken,
            cancellationToken: cancellationToken);
    }

    public Task<ApiResult<PagedResultDto<AdminUserDto>>> GetUsersAsync(
        int pageNumber,
        int pageSize,
        string bearerToken,
        CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(1, pageNumber);
        int safeSize = Math.Clamp(pageSize, 1, 100);
        return SendAsync<PagedResultDto<AdminUserDto>>(
            HttpMethod.Get,
            $"api/admin/users?pageNumber={safePage}&pageSize={safeSize}",
            bearerToken: bearerToken,
            cancellationToken: cancellationToken);
    }

    public Task<ApiResult> DeleteScoreAsync(
        Guid scoreId,
        string bearerToken,
        CancellationToken cancellationToken = default)
    {
        return SendNoContentAsync(
            HttpMethod.Delete,
            $"api/admin/scores/{scoreId}",
            bearerToken: bearerToken,
            cancellationToken: cancellationToken);
    }
}
