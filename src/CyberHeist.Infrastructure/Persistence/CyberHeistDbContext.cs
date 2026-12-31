using CyberHeist.Domain.Entities;
using CyberHeist.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CyberHeist.Infrastructure.Persistence;

public sealed class CyberHeistDbContext : IdentityDbContext<ApplicationUser>
{
    public CyberHeistDbContext(DbContextOptions<CyberHeistDbContext> options)
        : base(options)
    {
    }

    public DbSet<GameSave> GameSaves => Set<GameSave>();
    public DbSet<GameScore> GameScores => Set<GameScore>();
    public DbSet<HeatmapEntry> HeatmapEntries => Set<HeatmapEntry>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(CyberHeistDbContext).Assembly);

        builder.Entity<GameSave>().HasQueryFilter(e => !e.IsDeleted);
        builder.Entity<GameScore>().HasQueryFilter(e => !e.IsDeleted);
        builder.Entity<HeatmapEntry>().HasQueryFilter(e => !e.IsDeleted);
    }
}
