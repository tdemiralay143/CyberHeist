using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CyberHeist.Infrastructure.Persistence;

public sealed class CyberHeistDbContextFactory : IDesignTimeDbContextFactory<CyberHeistDbContext>
{
    public CyberHeistDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CyberHeistDbContext>();
        string connectionString = Environment.GetEnvironmentVariable("CYBERHEIST_DESIGN_CONNECTION")
            ?? "Data Source=cyberheist.db";

        optionsBuilder.UseSqlite(connectionString);
        return new CyberHeistDbContext(optionsBuilder.Options);
    }
}
