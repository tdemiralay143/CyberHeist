namespace CyberHeist.Application.DTOs.Admin;

public sealed record AdminUserDto(
    string Id,
    string DisplayName,
    string Email,
    IReadOnlyList<string> Roles,
    DateTime CreatedAtUtc,
    int TotalGamesPlayed);
