namespace CyberHeist.Application.DTOs.Auth;

public sealed record UserProfileDto(
    string UserId,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    DateTime CreatedAtUtc);
