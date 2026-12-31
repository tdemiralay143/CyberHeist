using CyberHeist.Infrastructure.Persistence;
using Npgsql;

namespace CyberHeist.UnitTests;

public sealed class DatabaseConnectionHelperTests
{
    [Fact]
    public void NormalizePostgreSqlConnectionString_WhenCloudUriProvided_ConvertsToValidNpgsqlConnectionString()
    {
        const string cloudUri =
            "postgresql://neondb_owner:p%40ss%3Aword@ep-cool-cloud.eu-central-1.aws.neon.tech:5432/neondb?sslmode=require&channel_binding=require";

        string normalized = DatabaseConnectionHelper.NormalizePostgreSqlConnectionString(cloudUri);
        var parsed = new NpgsqlConnectionStringBuilder(normalized);

        Assert.Equal("ep-cool-cloud.eu-central-1.aws.neon.tech", parsed.Host);
        Assert.Equal(5432, parsed.Port);
        Assert.Equal("neondb", parsed.Database);
        Assert.Equal("neondb_owner", parsed.Username);
        Assert.Equal("p@ss:word", parsed.Password);
        Assert.Equal(SslMode.Require, parsed.SslMode);
        Assert.Equal(ChannelBinding.Require, parsed.ChannelBinding);
    }

    [Fact]
    public void IsPostgreSql_AutoDetectsProviderFromConnectionStringAndExplicitConfig()
    {
        Assert.True(DatabaseConnectionHelper.IsPostgreSql(null, "postgres://user:pass@db.example.com/cyberheist"));
        Assert.True(DatabaseConnectionHelper.IsPostgreSql(null, "Host=localhost;Port=5432;Database=cyberheist;Username=pg"));
        Assert.True(DatabaseConnectionHelper.IsPostgreSql("PostgreSQL", "Data Source=ignored.db"));
        Assert.False(DatabaseConnectionHelper.IsPostgreSql(null, "Data Source=cyberheist.db"));
        Assert.False(DatabaseConnectionHelper.IsPostgreSql("SQLite", "Host=localhost;Database=ignored"));
    }
}
