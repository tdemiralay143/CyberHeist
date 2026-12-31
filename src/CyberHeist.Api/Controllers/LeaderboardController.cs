using System.Security.Claims;
using CyberHeist.Application.Abstractions.Services;
using CyberHeist.Application.DTOs.Common;
using CyberHeist.Application.DTOs.Leaderboard;
using CyberHeist.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberHeist.Api.Controllers;

[ApiController]
[Route("api/leaderboard")]
[Produces("application/json")]
public sealed class LeaderboardController : ControllerBase
{
    private readonly ILeaderboardService _leaderboardService;

    public LeaderboardController(ILeaderboardService leaderboardService)
    {
        _leaderboardService = leaderboardService ?? throw new ArgumentNullException(nameof(leaderboardService));
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResultDto<LeaderboardEntryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<LeaderboardEntryDto>>> GetLeaderboard(
        [FromQuery] GameMode? gameMode = null,
        [FromQuery] DifficultyLevel? difficulty = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken cancellationToken = default)
    {
        int safePage = Math.Max(1, pageNumber);
        int safeSize = Math.Clamp(pageSize, 1, 100);

        var (items, totalCount) = await _leaderboardService.GetLeaderboardAsync(
            gameMode,
            difficulty,
            safePage,
            safeSize,
            cancellationToken);

        return Ok(new PagedResultDto<LeaderboardEntryDto>(items, totalCount, safePage, safeSize));
    }

    [HttpPost("match-result")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RecordMatchResult(
        [FromBody] RecordScoreRequestDto request,
        CancellationToken cancellationToken)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        await _leaderboardService.RecordMatchResultAsync(userId, request, cancellationToken);
        return NoContent();
    }

    [HttpGet("progress")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<LevelProgressDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<LevelProgressDto>>> GetUserLevelProgress(
        CancellationToken cancellationToken)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var progress = await _leaderboardService.GetUserLevelProgressAsync(userId, cancellationToken);
        return Ok(progress);
    }
}
