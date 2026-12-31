using CyberHeist.Application.Abstractions.Persistence;
using CyberHeist.Application.DTOs.Heatmap;
using CyberHeist.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CyberHeist.Infrastructure.Persistence.Repositories;

public sealed class HeatmapRepository : IHeatmapRepository
{
    private readonly CyberHeistDbContext _dbContext;

    public HeatmapRepository(CyberHeistDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<IReadOnlyList<HeatmapCellDto>> GetUserMapHeatmapAsync(
        string userId,
        string mapKey,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.HeatmapEntries
            .AsNoTracking()
            .Where(h => h.UserId == userId && h.MapKey == mapKey)
            .Select(h => new HeatmapCellDto(h.X, h.Y, h.VisitCount))
            .ToListAsync(cancellationToken);
    }

    public async Task UpsertVisitsAsync(
        string userId,
        string mapKey,
        IReadOnlyList<HeatmapCellDto> visits,
        CancellationToken cancellationToken = default)
    {
        if (visits.Count == 0)
        {
            return;
        }

        var existingEntries = await _dbContext.HeatmapEntries
            .IgnoreQueryFilters()
            .Where(h => h.UserId == userId && h.MapKey == mapKey)
            .ToListAsync(cancellationToken);

        var lookup = existingEntries.ToDictionary(e => (e.X, e.Y));
        var now = DateTime.UtcNow;

        foreach (var visit in visits)
        {
            if (visit.VisitCount <= 0)
            {
                continue;
            }

            if (lookup.TryGetValue((visit.X, visit.Y), out var entry))
            {
                entry.IsDeleted = false;
                entry.VisitCount += visit.VisitCount;
                entry.LastVisitedAtUtc = now;
            }
            else
            {
                var created = new HeatmapEntry
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    MapKey = mapKey,
                    X = visit.X,
                    Y = visit.Y,
                    VisitCount = visit.VisitCount,
                    LastVisitedAtUtc = now,
                    IsDeleted = false
                };

                lookup[(visit.X, visit.Y)] = created;
                await _dbContext.HeatmapEntries.AddAsync(created, cancellationToken);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
