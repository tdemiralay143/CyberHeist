using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.DTOs.Engine;

public sealed record PlayerRenderDto(
    int PlayerId,
    PlayerRole Role,
    GridPosition Position,
    bool IsAiControlled,
    bool IsVpnActive,
    double VpnRemainingSeconds,
    int ServersHacked,
    int Score,
    bool IsCaught,
    bool HasExited,
    int EmpCharges = 0,
    double OverclockRemainingSeconds = 0.0,
    string? DisplayName = null)
{
    public bool IsOverclockActive => OverclockRemainingSeconds > 0.001;
}
