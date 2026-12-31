using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.Abstractions.Engine;

public interface IPathfinder
{
    IReadOnlyList<GridPosition> FindPath(
        TileType[,] grid,
        GridPosition start,
        GridPosition goal,
        IReadOnlyDictionary<GridPosition, int>? extraTileCosts = null,
        bool isLaserActive = false);
}
