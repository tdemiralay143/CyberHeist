using CyberHeist.Application.DTOs.Admin;
using CyberHeist.Application.DTOs.Common;

namespace CyberHeist.Application.Abstractions.Services;

public interface IAdminService
{
    Task<AdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);

    Task<PagedResultDto<AdminUserDto>> GetUsersAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteScoreAsync(Guid scoreId, CancellationToken cancellationToken = default);
}
