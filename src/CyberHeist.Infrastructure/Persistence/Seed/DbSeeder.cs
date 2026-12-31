using CyberHeist.Domain.Constants;
using CyberHeist.Domain.Entities;
using CyberHeist.Domain.Enums;
using CyberHeist.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CyberHeist.Infrastructure.Persistence.Seed;

public static class DbSeeder
{
    private const string AdminEmail = "admin@cyberheist.local";
    private const string DemoUserEmail = "hacker@cyberheist.local";

    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration,
        bool isDevelopment = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbSeeder));
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var dbContext = provider.GetRequiredService<CyberHeistDbContext>();

        await EnsureRoleExistsAsync(roleManager, AppRoles.Admin, logger);
        await EnsureRoleExistsAsync(roleManager, AppRoles.User, logger);

        string? adminPassword = ResolveSeedPassword(
            configuration["Seed:AdminPassword"],
            isDevelopment,
            "Admin123!");
        string? userPassword = ResolveSeedPassword(
            configuration["Seed:UserPassword"],
            isDevelopment,
            "Hacker123!");

        ApplicationUser? adminUser = await EnsureUserExistsAsync(
            userManager,
            AdminEmail,
            "SysAdmin",
            adminPassword,
            AppRoles.Admin,
            logger);

        ApplicationUser? demoUser = await EnsureUserExistsAsync(
            userManager,
            DemoUserEmail,
            "NeoHacker",
            userPassword,
            AppRoles.User,
            logger);

        await EnsureDemoScoresAsync(dbContext, adminUser, demoUser, logger, cancellationToken);
        await EnsureDemoHeatmapAsync(dbContext, adminUser, demoUser, logger, cancellationToken);
    }

    private static string? ResolveSeedPassword(
        string? configuredPassword,
        bool isDevelopment,
        string developmentFallback)
    {
        if (!string.IsNullOrWhiteSpace(configuredPassword))
        {
            return configuredPassword;
        }

        return isDevelopment ? developmentFallback : null;
    }

    private static async Task EnsureRoleExistsAsync(
        RoleManager<IdentityRole> roleManager,
        string roleName,
        ILogger logger)
    {
        if (await roleManager.RoleExistsAsync(roleName))
        {
            return;
        }

        var result = await roleManager.CreateAsync(new IdentityRole(roleName));
        if (!result.Succeeded)
        {
            string errors = string.Join(", ", result.Errors.Select(e => e.Description));
            logger.LogWarning("Rol oluşturulamadı ({Role}): {Errors}", roleName, errors);
        }
    }

    private static async Task<ApplicationUser?> EnsureUserExistsAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string displayName,
        string? password,
        string role,
        ILogger logger)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, role))
            {
                await userManager.AddToRoleAsync(existing, role);
            }

            return existing;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation(
                "Seed kullanıcısı ({Email}) için parola yapılandırılmadığından oluşturma atlandı.",
                email);
            return null;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
            EmailConfirmed = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            string errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
            logger.LogWarning("Seed kullanıcısı oluşturulamadı ({Email}): {Errors}", email, errors);
            return null;
        }

        await userManager.AddToRoleAsync(user, role);
        logger.LogInformation("Seed kullanıcısı oluşturuldu: {Email} ({Role})", email, role);
        return user;
    }

    private static async Task EnsureDemoScoresAsync(
        CyberHeistDbContext dbContext,
        ApplicationUser? adminUser,
        ApplicationUser? demoUser,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        bool hasAnyScores = await dbContext.GameScores
            .AsNoTracking()
            .IgnoreQueryFilters()
            .AnyAsync(cancellationToken);

        if (hasAnyScores)
        {
            return;
        }

        string primaryUserId = demoUser?.Id ?? adminUser?.Id ?? string.Empty;
        string secondaryUserId = adminUser?.Id ?? primaryUserId;

        if (string.IsNullOrWhiteSpace(primaryUserId))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var demoScores = new List<GameScore>
        {
            new()
            {
                Id = Guid.NewGuid(),
                UserId = primaryUserId,
                GameMode = GameMode.SinglePlayer,
                Difficulty = DifficultyLevel.Easy,
                RivalDifficulty = null,
                LevelNumber = 1,
                Score = 1450,
                ElapsedSeconds = 74.5,
                ServersHacked = 4,
                IsVictory = true,
                PlayedAtUtc = now.AddHours(-12),
                IsDeleted = false
            },
            new()
            {
                Id = Guid.NewGuid(),
                UserId = primaryUserId,
                GameMode = GameMode.SinglePlayer,
                Difficulty = DifficultyLevel.Medium,
                RivalDifficulty = null,
                LevelNumber = 2,
                Score = 2380,
                ElapsedSeconds = 108.2,
                ServersHacked = 6,
                IsVictory = true,
                PlayedAtUtc = now.AddHours(-8),
                IsDeleted = false
            },
            new()
            {
                Id = Guid.NewGuid(),
                UserId = secondaryUserId,
                GameMode = GameMode.SinglePlayer,
                Difficulty = DifficultyLevel.Hard,
                RivalDifficulty = null,
                LevelNumber = 3,
                Score = 3190,
                ElapsedSeconds = 142.8,
                ServersHacked = 8,
                IsVictory = true,
                PlayedAtUtc = now.AddHours(-4),
                IsDeleted = false
            },
            new()
            {
                Id = Guid.NewGuid(),
                UserId = primaryUserId,
                GameMode = GameMode.VsAi,
                Difficulty = DifficultyLevel.Medium,
                RivalDifficulty = DifficultyLevel.Hard,
                LevelNumber = 2,
                Score = 2840,
                ElapsedSeconds = 95.4,
                ServersHacked = 5,
                IsVictory = true,
                PlayedAtUtc = now.AddHours(-2),
                IsDeleted = false
            },
            new()
            {
                Id = Guid.NewGuid(),
                UserId = secondaryUserId,
                GameMode = GameMode.VsAi,
                Difficulty = DifficultyLevel.Hard,
                RivalDifficulty = DifficultyLevel.Hard,
                LevelNumber = 3,
                Score = 3650,
                ElapsedSeconds = 118.6,
                ServersHacked = 7,
                IsVictory = true,
                PlayedAtUtc = now.AddHours(-1),
                IsDeleted = false
            }
        };

        await dbContext.GameScores.AddRangeAsync(demoScores, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("{Count} adet demo skor kaydı eklendi.", demoScores.Count);
    }

    private static async Task EnsureDemoHeatmapAsync(
        CyberHeistDbContext dbContext,
        ApplicationUser? adminUser,
        ApplicationUser? demoUser,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        bool hasAnyEntries = await dbContext.HeatmapEntries
            .AsNoTracking()
            .IgnoreQueryFilters()
            .AnyAsync(cancellationToken);

        if (hasAnyEntries)
        {
            return;
        }

        string primaryUserId = demoUser?.Id ?? adminUser?.Id ?? string.Empty;
        if (string.IsNullOrWhiteSpace(primaryUserId))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var demoEntries = new List<HeatmapEntry>
        {
            new()
            {
                Id = Guid.NewGuid(),
                UserId = primaryUserId,
                MapKey = "level-1",
                X = 3,
                Y = 3,
                VisitCount = 7,
                LastVisitedAtUtc = now.AddHours(-3),
                IsDeleted = false
            },
            new()
            {
                Id = Guid.NewGuid(),
                UserId = primaryUserId,
                MapKey = "level-1",
                X = 7,
                Y = 5,
                VisitCount = 5,
                LastVisitedAtUtc = now.AddHours(-2),
                IsDeleted = false
            },
            new()
            {
                Id = Guid.NewGuid(),
                UserId = primaryUserId,
                MapKey = "level-1",
                X = 11,
                Y = 7,
                VisitCount = 9,
                LastVisitedAtUtc = now.AddHours(-1),
                IsDeleted = false
            }
        };

        await dbContext.HeatmapEntries.AddRangeAsync(demoEntries, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("{Count} adet demo ısı haritası kaydı eklendi.", demoEntries.Count);
    }
}
