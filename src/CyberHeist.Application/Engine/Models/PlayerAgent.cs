using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.Engine.Models;

public sealed class PlayerAgent
{
    public int PlayerId { get; init; }
    public string DisplayName { get; set; } = string.Empty;
    public PlayerRole Role { get; init; }
    public GridPosition Position { get; set; }
    public bool IsAiControlled { get; init; }
    public double VpnRemainingSeconds { get; set; }
    public double OverclockRemainingSeconds { get; set; }
    public int SlowSkipTicks { get; set; }
    public double ShockFreezeRemainingSeconds { get; set; }
    public int EmpCharges { get; set; }
    public int ServersHacked { get; set; }
    public int Score { get; set; }
    public bool IsCaught { get; set; }
    public bool HasExited { get; set; }

    public bool IsVpnActive => VpnRemainingSeconds > 0.001;
    public bool IsOverclockActive => OverclockRemainingSeconds > 0.001;
    public bool IsShockFrozen => ShockFreezeRemainingSeconds > 0.001;
    public bool IsActive => !IsCaught && !HasExited;
}
