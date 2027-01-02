using CyberHeist.Application.DTOs.Auth;

namespace CyberHeist.Web.Services.ApiClients;

public interface IAuthApiClient
{
    Task<ApiResult<AuthResponseDto>> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResult<AuthResponseDto>> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResult<AuthResponseDto>> GuestLoginAsync(
        CancellationToken cancellationToken = default);

    Task<ApiResult> ResetGuestSessionAsync(
        string accessToken,
        CancellationToken cancellationToken = default);
}
