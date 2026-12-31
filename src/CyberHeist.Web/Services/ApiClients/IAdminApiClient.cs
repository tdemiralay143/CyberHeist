using CyberHeist.Application.DTOs.Admin;
using CyberHeist.Application.DTOs.Common;

namespace CyberHeist.Web.Services.ApiClients;

public interface IAdminApiClient
{
    Task<ApiResult<AdminOverviewDto>> GetOverviewAsync(
        string bearerToken,
        CancellationToken cancellationToken = default);

    Task<ApiResult<PagedResultDto<AdminUserDto>>> GetUsersAsync(
        int pageNumber,
        int pageSize,
        string bearerToken,
        CancellationToken cancellationToken = default);

    Task<ApiResult> DeleteScoreAsync(
        Guid scoreId,
        string bearerToken,
        CancellationToken cancellationToken = default);
}
