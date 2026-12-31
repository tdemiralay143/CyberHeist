using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.Engine.Models;

public sealed class BotAgent
{
    public int BotId { get; init; }
    public string Name { get; init; } = string.Empty;
    public GridPosition Position { get; set; }
    public BotState State { get; set; } = BotState.Patrol;
    public GridPosition? TargetPosition { get; set; }
    public int SearchTicksRemaining { get; set; }
    public int PatrolPointIndex { get; set; }
    public double StunRemainingSeconds { get; set; }
    public bool IsStunned => StunRemainingSeconds > 0.001;
    public List<GridPosition> PatrolRoute { get; init; } = [];
    public List<GridPosition> CurrentPath { get; set; } = [];
}
