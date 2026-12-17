using Ketemu.Models;
using Microsoft.AspNetCore.Identity;
using Npgsql;

namespace Ketemu.Data;

/// <summary>
/// Runs schema.sql on every start (all statements use IF NOT EXISTS) and seed.sql
/// when the database is still empty. Seeded accounts are stored with the marker
/// 'PENDING' and get the demo password hashed here, so no password lives in the SQL files.
/// </summary>
public class DbInitializer
{
    private readonly NpgsqlDataSource _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IConfiguration _config;
    private readonly ILogger<DbInitializer> _log;

    public DbInitializer(NpgsqlDataSource db, IPasswordHasher<User> hasher, IConfiguration config, ILogger<DbInitializer> log)
    {
        _db = db;
        _hasher = hasher;
        _config = config;
        _log = log;
    }

    public async Task RunAsync()
    {
        // The free database may still be waking up, so try a few times before giving up.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await MigrateAsync();
                return;
            }
            catch (Exception e) when (attempt < 10)
            {
                _log.LogWarning("Database not ready (attempt {Attempt}): {Message}", attempt, e.Message);
                await Task.Delay(3000);
            }
        }
    }

    private async Task MigrateAsync()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "Data");
        await using var conn = await _db.OpenConnectionAsync();

        await ExecAsync(conn, await File.ReadAllTextAsync(Path.Combine(dir, "schema.sql")));

        await using (var check = new NpgsqlCommand("SELECT NOT EXISTS (SELECT 1 FROM users)", conn))
        {
            if ((bool)(await check.ExecuteScalarAsync())!)
            {
                _log.LogInformation("Empty database, loading seed data");
                await ExecAsync(conn, await File.ReadAllTextAsync(Path.Combine(dir, "seed.sql")));
            }
        }

        var demo = _config["DEMO_PASSWORD"];
        if (string.IsNullOrEmpty(demo))
        {
            demo = "ketemu123";
        }
        var hash = _hasher.HashPassword(new User(), demo);
        await using var cmd = new NpgsqlCommand("UPDATE users SET password_hash = @hash WHERE password_hash = 'PENDING'", conn);
        cmd.Parameters.AddWithValue("hash", hash);
        var n = await cmd.ExecuteNonQueryAsync();
        if (n > 0)
        {
            _log.LogInformation("Set the demo password for {Count} seeded accounts", n);
        }
    }

    private static async Task ExecAsync(NpgsqlConnection conn, string sql)
    {
        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }
}
