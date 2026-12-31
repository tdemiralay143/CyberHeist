using System.Security.Claims;
using CyberHeist.Application.Abstractions.Services;
using CyberHeist.Application.DTOs.Engine;
using CyberHeist.Application.DTOs.Saves;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberHeist.Api.Controllers;

[ApiController]
[Route("api/saves")]
[Authorize]
[Produces("application/json")]
public sealed class SavesController : ControllerBase
{
    private readonly IGameSaveService _gameSaveService;

    public SavesController(IGameSaveService gameSaveService)
    {
        _gameSaveService = gameSaveService ?? throw new ArgumentNullException(nameof(gameSaveService));
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SaveGameSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<SaveGameSummaryDto>>> GetAll(CancellationToken cancellationToken)
    {
        string? userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var saves = await _gameSaveService.ListUserSavesAsync(userId, cancellationToken);
        return Ok(saves);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(GameStateSnapshotDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GameStateSnapshotDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        string? userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var snapshot = await _gameSaveService.LoadAsync(userId, id, cancellationToken);
        if (snapshot is null)
        {
            return NotFound();
        }

        return Ok(snapshot);
    }

    [HttpPost]
    [ProducesResponseType(typeof(SaveGameSummaryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SaveGameSummaryDto>> Save(
        [FromBody] SaveGameRequestDto request,
        CancellationToken cancellationToken)
    {
        string? userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var summary = await _gameSaveService.SaveAsync(userId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = summary.Id }, summary);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        string? userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        bool deleted = await _gameSaveService.DeleteAsync(userId, id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    private string? GetCurrentUserId()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return string.IsNullOrWhiteSpace(userId) ? null : userId;
    }
}
