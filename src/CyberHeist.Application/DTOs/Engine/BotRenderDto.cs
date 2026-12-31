using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.DTOs.Engine;

public sealed record BotRenderDto(
    int BotId,
    string Name,
    GridPosition Position,
    BotState State,
    GridPosition? TargetPosition,
    IReadOnlyList<GridPosition> CurrentPath,
    double StunRemainingSeconds = 0)
{
    public bool IsStunned => StunRemainingSeconds > 0.001;
}
