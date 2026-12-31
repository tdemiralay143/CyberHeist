using CyberHeist.Application.Engine.Models;
using CyberHeist.Domain.Constants;
using CyberHeist.Domain.Enums;
using CyberHeist.Domain.ValueObjects;

namespace CyberHeist.Application.Abstractions.Engine;

public interface IRivalAiController
{
    Direction? DecideNextMove(
        PlayerAgent rival,
        TileType[,] grid,
        IReadOnlyList<BotAgent> bots,
        GridPosition exitPosition,
        bool isExitOpen,
        RivalDifficultyConfig config,
        bool isLaserActive = false);
}
