using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.Engine.Models;

public sealed class Footprint
{
    public GridPosition Position { get; init; }
    public int OwnerPlayerId { get; init; }
    public double RemainingSeconds { get; set; }
}
