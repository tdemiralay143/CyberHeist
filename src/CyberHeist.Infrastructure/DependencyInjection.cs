using CyberHeist.Application.Abstractions.Persistence;
using CyberHeist.Application.Abstractions.Services;
using CyberHeist.Infrastructure.Identity;
using CyberHeist.Infrastructure.Persistence;
using CyberHeist.Infrastructure.Persistence.Repositories;
using CyberHeist.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CyberHeist.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        string? connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Veritabanı bağlantı dizesi ('ConnectionStrings:DefaultConnection') yapılandırılmamış.");
        }

        string? configuredProvider = configuration["Database:Provider"];
        bool usePostgreSql = DatabaseConnectionHelper.IsPostgreSql(configuredProvider, connectionString);

        if (usePostgreSql)
        {
            string npgsqlConnectionString = DatabaseConnectionHelper.NormalizePostgreSqlConnectionString(connectionString);
            services.AddDbContext<CyberHeistDbContext>(options =>
                options.UseNpgsql(npgsqlConnectionString));
        }
        else
        {
            services.AddDbContext<CyberHeistDbContext>(options =>
                options.UseSqlite(connectionString));
        }

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 6;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<CyberHeistDbContext>();

        services.AddScoped<IGameSaveRepository, GameSaveRepository>();
        services.AddScoped<IGameScoreRepository, GameScoreRepository>();
        services.AddScoped<IHeatmapRepository, HeatmapRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAdminService, AdminService>();

        return services;
    }
}
