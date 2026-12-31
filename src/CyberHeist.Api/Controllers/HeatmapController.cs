using System.Security.Claims;
using CyberHeist.Application.Abstractions.Services;
using CyberHeist.Application.DTOs.Heatmap;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CyberHeist.Api.Controllers;

[ApiController]
[Route("api/heatmap")]
[Authorize]
[Produces("application/json")]
public sealed class HeatmapController : ControllerBase
{
    private const int MaxMapKeyLength = 40;
    private const int MaxVisitsPerRequest = 500;

    private readonly IHeatmapService _heatmapService;

    public HeatmapController(IHeatmapService heatmapService)
    {
        _heatmapService = heatmapService ?? throw new ArgumentNullException(nameof(heatmapService));
    }

    [HttpGet("{mapKey}")]
    [ProducesResponseType(typeof(IReadOnlyList<HeatmapCellDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<HeatmapCellDto>>> Get(
        string mapKey,
        CancellationToken cancellationToken)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        if (!TryNormalizeMapKey(mapKey, out string normalizedMapKey, out var invalidKeyProblem))
        {
            return BadRequest(invalidKeyProblem);
        }

        var cells = await _heatmapService.GetUserHeatmapAsync(userId, normalizedMapKey, cancellationToken);
        return Ok(cells);
    }

    [HttpPost("{mapKey}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Record(
        string mapKey,
        [FromBody] IReadOnlyList<HeatmapCellDto> visits,
        CancellationToken cancellationToken)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        if (!TryNormalizeMapKey(mapKey, out string normalizedMapKey, out var invalidKeyProblem))
        {
            return BadRequest(invalidKeyProblem);
        }

        if (visits is null || visits.Count > MaxVisitsPerRequest)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Geçersiz Ziyaret Listesi",
                Detail = $"Tek istekte en fazla {MaxVisitsPerRequest} ısı haritası hücresi gönderilebilir."
            });
        }

        await _heatmapService.RecordVisitsAsync(userId, normalizedMapKey, visits, cancellationToken);
        return NoContent();
    }

    private static bool TryNormalizeMapKey(
        string? mapKey,
        out string normalizedMapKey,
        out ProblemDetails? problemDetails)
    {
        normalizedMapKey = mapKey?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedMapKey) || normalizedMapKey.Length > MaxMapKeyLength)
        {
            problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Geçersiz Harita Anahtarı",
                Detail = $"Harita anahtarı boş olamaz ve en fazla {MaxMapKeyLength} karakter olabilir."
            };
            return false;
        }

        problemDetails = null;
        return true;
    }
}
