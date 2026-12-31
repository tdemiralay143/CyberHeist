namespace CyberHeist.Application.DTOs.Admin;

public sealed record AdminOverviewDto(
    int TotalUsers,
    int TotalGamesPlayed,
    int TotalActiveSaves,
    int HighestScore);
