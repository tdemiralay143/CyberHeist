using CyberHeist.Application.DTOs.Engine;
using CyberHeist.Application.DTOs.Heatmap;
using CyberHeist.Domain.Enums;

namespace CyberHeist.Application.Abstractions.Engine;

public interface IGameEngine
{
    GameStateDto CurrentState { get; }

    GameStateDto InitializeNewGame(
        NewGameRequestDto request,
        IReadOnlyList<HeatmapCellDto>? historicalHeatmap = null);

    GameStateDto RestoreFromSnapshot(
        GameStateSnapshotDto snapshot,
        IReadOnlyList<HeatmapCellDto>? historicalHeatmap = null);

    void QueuePlayerInput(int playerId, Direction direction);

    void SetPaused(bool isPaused);

    void ToggleShowAiPaths();

    void ToggleShowHeatmap(bool enabled);

    void TriggerEmp(int playerIndex);

    GameStateDto StepTick(double deltaSeconds);

    GameStateSnapshotDto CreateSnapshot();

    IReadOnlyList<HeatmapCellDto> DrainSessionHeatmapVisits();
}
