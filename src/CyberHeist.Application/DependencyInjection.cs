using CyberHeist.Application.Abstractions.Engine;
using CyberHeist.Application.Abstractions.Services;
using CyberHeist.Application.Engine;
using CyberHeist.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CyberHeist.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddGameEngine(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IPathfinder, AStarPathfinder>();
        services.AddSingleton<IMapGenerator, DataCenterMapGenerator>();
        services.AddSingleton<IBotAiController, BotAiController>();
        services.AddSingleton<IRivalAiController, RivalAiController>();

        services.AddTransient<IGameEngine, CyberHeistGameEngine>();

        return services;
    }

    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddGameEngine();

        services.AddScoped<IGameSaveService, GameSaveService>();
        services.AddScoped<IHeatmapService, HeatmapService>();
        services.AddScoped<ILeaderboardService, LeaderboardService>();

        return services;
    }
}
