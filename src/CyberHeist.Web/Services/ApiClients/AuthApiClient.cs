using CyberHeist.Application.DTOs.Auth;

namespace CyberHeist.Web.Services.ApiClients;

public sealed class AuthApiClient : ApiClientBase, IAuthApiClient
{
    public AuthApiClient(
        IHttpClientFactory httpClientFactory,
        ILogger<AuthApiClient> logger)
        : base(httpClientFactory, logger)
    {
    }

    public Task<ApiResult<AuthResponseDto>> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SendAsync<AuthResponseDto>(
            HttpMethod.Post,
            "api/auth/login",
            request,
            cancellationToken: cancellationToken);
    }

    public Task<ApiResult<AuthResponseDto>> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SendAsync<AuthResponseDto>(
            HttpMethod.Post,
            "api/auth/register",
            request,
            cancellationToken: cancellationToken);
    }

    public Task<ApiResult<AuthResponseDto>> GuestLoginAsync(
        CancellationToken cancellationToken = default)
    {
        return SendAsync<AuthResponseDto>(
            HttpMethod.Post,
            "api/auth/guest-login",
            cancellationToken: cancellationToken);
    }

    public Task<ApiResult> ResetGuestSessionAsync(
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        return SendNoContentAsync(
            HttpMethod.Post,
            "api/auth/guest-reset",
            bearerToken: accessToken,
            cancellationToken: cancellationToken);
    }
}
