using Npgsql;

namespace CyberHeist.Infrastructure.Persistence;

public static class DatabaseConnectionHelper
{
    public static bool IsPostgreSql(string? configuredProvider, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        if (!string.IsNullOrWhiteSpace(configuredProvider))
        {
            string normalizedProvider = configuredProvider.Trim();
            if (normalizedProvider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase)
                || normalizedProvider.Equals("Postgres", StringComparison.OrdinalIgnoreCase)
                || normalizedProvider.Equals("Npgsql", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (normalizedProvider.Equals("SQLite", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        string trimmed = connectionString.Trim();
        return trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
            || trimmed.Contains("Host=", StringComparison.OrdinalIgnoreCase);
    }

    public static string NormalizePostgreSqlConnectionString(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        string trimmed = connectionString.Trim();
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri))
        {
            throw new FormatException("Geçersiz PostgreSQL bağlantı URI formatı.");
        }

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'))
        };

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            int separatorIndex = uri.UserInfo.IndexOf(':');
            if (separatorIndex >= 0)
            {
                builder.Username = Uri.UnescapeDataString(uri.UserInfo[..separatorIndex]);
                builder.Password = Uri.UnescapeDataString(uri.UserInfo[(separatorIndex + 1)..]);
            }
            else
            {
                builder.Username = Uri.UnescapeDataString(uri.UserInfo);
            }
        }

        ApplyQueryParameters(uri.Query, builder);
        return builder.ConnectionString;
    }

    private static void ApplyQueryParameters(string query, NpgsqlConnectionStringBuilder builder)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return;
        }

        string[] pairs = query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
        foreach (string pair in pairs)
        {
            int eqIndex = pair.IndexOf('=');
            if (eqIndex <= 0)
            {
                continue;
            }

            string key = Uri.UnescapeDataString(pair[..eqIndex]).Trim();
            string value = Uri.UnescapeDataString(pair[(eqIndex + 1)..]).Trim();

            if (key.Equals("sslmode", StringComparison.OrdinalIgnoreCase))
            {
                string enumValue = value.Replace("-", string.Empty, StringComparison.Ordinal);
                if (Enum.TryParse<SslMode>(enumValue, ignoreCase: true, out SslMode sslMode))
                {
                    builder.SslMode = sslMode;
                }

                continue;
            }

            if (key.Equals("channel_binding", StringComparison.OrdinalIgnoreCase))
            {
                if (Enum.TryParse<ChannelBinding>(value, ignoreCase: true, out ChannelBinding channelBinding))
                {
                    builder.ChannelBinding = channelBinding;
                }

                continue;
            }

            if (key.Equals("pooling", StringComparison.OrdinalIgnoreCase)
                && bool.TryParse(value, out bool pooling))
            {
                builder.Pooling = pooling;
            }
        }
    }
}
