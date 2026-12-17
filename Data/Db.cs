using Npgsql;

namespace Ketemu.Data;

/// <summary>
/// Builds the shared NpgsqlDataSource (connection pool) from DATABASE_URL.
/// Accepts either a keyword string (Host=...;Database=...) or the
/// postgresql://user:pass@host/db?sslmode=require URL that Neon shows.
/// </summary>
public static class Db
{
    public const string LocalDefault = "Host=localhost;Port=5432;Database=ketemu;Username=ketemu;Password=ketemu";

    public static NpgsqlDataSource Create(string? databaseUrl)
    {
        var cs = ToConnectionString(string.IsNullOrWhiteSpace(databaseUrl) ? LocalDefault : databaseUrl.Trim());
        var builder = new NpgsqlConnectionStringBuilder(cs);
        if (!cs.Contains("Maximum Pool Size", StringComparison.OrdinalIgnoreCase))
        {
            builder.MaxPoolSize = 5;
        }
        builder.Timeout = 30;
        // Store and show times in WIB, whatever time zone the database server uses.
        builder.Timezone = "Asia/Jakarta";
        return NpgsqlDataSource.Create(builder.ConnectionString);
    }

    public static string ToConnectionString(string url)
    {
        if (!url.StartsWith("postgres://") && !url.StartsWith("postgresql://"))
        {
            return url;
        }
        var uri = new Uri(url);
        var b = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
        };
        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            var parts = uri.UserInfo.Split(':', 2);
            b.Username = Uri.UnescapeDataString(parts[0]);
            if (parts.Length > 1)
            {
                b.Password = Uri.UnescapeDataString(parts[1]);
            }
        }
        // Hosted databases (Neon) need SSL; local ones usually do not.
        b.SslMode = uri.Host is "localhost" or "127.0.0.1" or "db" ? SslMode.Prefer : SslMode.Require;
        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = pair.Split('=', 2);
            if (kv.Length == 2 && kv[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase)
                && Enum.TryParse<SslMode>(kv[1].Replace("-", ""), true, out var mode))
            {
                b.SslMode = mode;
            }
        }
        return b.ConnectionString;
    }
}
