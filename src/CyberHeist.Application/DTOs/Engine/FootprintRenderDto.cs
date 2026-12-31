using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.DTOs.Engine;

public sealed record FootprintRenderDto(
    GridPosition Position,
    int OwnerPlayerId,
    double RemainingSeconds);
