using CyberHeist.Application.Engine.Models;

namespace CyberHeist.Application.Abstractions.Engine;

public interface IMapGenerator
{
    IReadOnlyList<MapTemplateInfo> GetAvailableMaps();
    GeneratedMap Generate(string mapKey, int levelNumber = 1);
}
