using CyberHeist.Application.Abstractions.Persistence;
using CyberHeist.Application.Abstractions.Services;
using CyberHeist.Application.DTOs.Heatmap;
using CyberHeist.Domain.Exceptions;

namespace CyberHeist.Application.Services;

public sealed class HeatmapService : IHeatmapService
{
    private readonly IHeatmapRepository _heatmapRepository;

    public HeatmapService(IHeatmapRepository heatmapRepository)
    {
        _heatmapRepository = heatmapRepository ?? throw new ArgumentNullException(nameof(heatmapRepository));
    }

    public Task<IReadOnlyList<HeatmapCellDto>> GetUserHeatmapAsync(
        string userId,
        string mapKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new DomainException("Geçerli bir kullanıcı kimliği gereklidir.");
        }

        if (string.IsNullOrWhiteSpace(mapKey))
        {
            return Task.FromResult<IReadOnlyList<HeatmapCellDto>>([]);
        }

        return _heatmapRepository.GetUserMapHeatmapAsync(userId, mapKey.Trim(), cancellationToken);
    }

    public async Task RecordVisitsAsync(
        string userId,
        string mapKey,
        IReadOnlyList<HeatmapCellDto> visits,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new DomainException("Geçerli bir kullanıcı kimliği gereklidir.");
        }

        if (string.IsNullOrWhiteSpace(mapKey) || visits is null || visits.Count == 0)
        {
            return;
        }

        var positiveVisits = visits
            .Where(v => v.VisitCount > 0)
            .ToList();

        if (positiveVisits.Count == 0)
        {
            return;
        }

        await _heatmapRepository.UpsertVisitsAsync(userId, mapKey.Trim(), positiveVisits, cancellationToken);
    }
}
