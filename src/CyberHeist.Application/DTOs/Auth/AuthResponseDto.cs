namespace CyberHeist.Application.DTOs.Auth;

public sealed record AuthResponseDto(
    string Token,
    DateTime ExpiresAtUtc,
    string UserId,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles);
