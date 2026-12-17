using Ketemu.Models;
using Npgsql;

namespace Ketemu.Data.Repositories;

/// <summary>All SQL for the users table. Every value goes in as a parameter.</summary>
public class UserRepository
{
    private const string Columns = "id, nrp, full_name, email, password_hash, phone, role, created_at";
    private readonly NpgsqlDataSource _db;

    public UserRepository(NpgsqlDataSource db)
    {
        _db = db;
    }

    public Task<User?> FindByIdAsync(int id) =>
        FindOneAsync($"SELECT {Columns} FROM users WHERE id = @v", id);

    public Task<User?> FindByEmailAsync(string email) =>
        FindOneAsync($"SELECT {Columns} FROM users WHERE email = lower(@v)", email);

    public async Task<bool> EmailTakenAsync(string email, int exceptId = 0)
    {
        await using var cmd = _db.CreateCommand("SELECT EXISTS (SELECT 1 FROM users WHERE email = lower(@email) AND id <> @id)");
        cmd.Parameters.AddWithValue("email", email);
        cmd.Parameters.AddWithValue("id", exceptId);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<bool> NrpTakenAsync(string nrp, int exceptId = 0)
    {
        await using var cmd = _db.CreateCommand("SELECT EXISTS (SELECT 1 FROM users WHERE nrp = @nrp AND id <> @id)");
        cmd.Parameters.AddWithValue("nrp", nrp);
        cmd.Parameters.AddWithValue("id", exceptId);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<int> CreateAsync(User u)
    {
        await using var cmd = _db.CreateCommand(
            "INSERT INTO users (nrp, full_name, email, password_hash, phone, role) " +
            "VALUES (@nrp, @name, lower(@email), @hash, @phone, 'student') RETURNING id");
        cmd.Parameters.AddWithValue("nrp", u.Nrp);
        cmd.Parameters.AddWithValue("name", u.FullName);
        cmd.Parameters.AddWithValue("email", u.Email);
        cmd.Parameters.AddWithValue("hash", u.PasswordHash);
        cmd.Parameters.AddWithValue("phone", (object?)u.Phone ?? DBNull.Value);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task UpdateProfileAsync(User u)
    {
        await using var cmd = _db.CreateCommand(
            "UPDATE users SET nrp = @nrp, full_name = @name, email = lower(@email), phone = @phone WHERE id = @id");
        cmd.Parameters.AddWithValue("nrp", u.Nrp);
        cmd.Parameters.AddWithValue("name", u.FullName);
        cmd.Parameters.AddWithValue("email", u.Email);
        cmd.Parameters.AddWithValue("phone", (object?)u.Phone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("id", u.Id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdatePasswordAsync(int id, string hash)
    {
        await using var cmd = _db.CreateCommand("UPDATE users SET password_hash = @hash WHERE id = @id");
        cmd.Parameters.AddWithValue("hash", hash);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Deletes the account. Items, claims, comments, watchlist and notifications go with it (ON DELETE CASCADE).</summary>
    public async Task DeleteAsync(int id)
    {
        await using var cmd = _db.CreateCommand("DELETE FROM users WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<int> CountAdminsAsync()
    {
        await using var cmd = _db.CreateCommand("SELECT count(*) FROM users WHERE role = 'admin'");
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    /// <summary>Number of items the user posted, and how many of them are returned.</summary>
    public async Task<(int Posted, int Returned)> StatsAsync(int id)
    {
        await using var cmd = _db.CreateCommand(
            "SELECT count(*), count(*) FILTER (WHERE status = 'returned') FROM items WHERE reporter_id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return ((int)r.GetInt64(0), (int)r.GetInt64(1));
    }

    /// <summary>Admin user search by name, email or NRP. Admins come first, then by name.</summary>
    public async Task<List<User>> SearchAsync(string? q, int limit, int offset)
    {
        await using var cmd = _db.CreateCommand($"SELECT {Columns} FROM users " + SearchWhere(q) +
            "ORDER BY role, full_name, id LIMIT @limit OFFSET @offset");
        AddSearch(cmd, q);
        cmd.Parameters.AddWithValue("limit", limit);
        cmd.Parameters.AddWithValue("offset", offset);
        var list = new List<User>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add(Map(r));
        return list;
    }

    public async Task<long> CountSearchAsync(string? q)
    {
        await using var cmd = _db.CreateCommand("SELECT count(*) FROM users " + SearchWhere(q));
        AddSearch(cmd, q);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    public async Task UpdateRoleAsync(int id, string role)
    {
        await using var cmd = _db.CreateCommand("UPDATE users SET role = @role WHERE id = @id");
        cmd.Parameters.AddWithValue("role", role);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static string SearchWhere(string? q) =>
        string.IsNullOrWhiteSpace(q) ? "" : "WHERE full_name ILIKE @q OR email ILIKE @q OR nrp ILIKE @q ";

    private static void AddSearch(NpgsqlCommand cmd, string? q)
    {
        if (string.IsNullOrWhiteSpace(q)) return;
        // Escape the LIKE wildcards so "%" or "_" is searched for literally.
        var t = q.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        cmd.Parameters.AddWithValue("q", "%" + t + "%");
    }

    private async Task<User?> FindOneAsync(string sql, object value)
    {
        await using var cmd = _db.CreateCommand(sql);
        cmd.Parameters.AddWithValue("v", value);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? Map(r) : null;
    }

    private static User Map(NpgsqlDataReader r) => new()
    {
        Id = r.GetInt32(0),
        Nrp = r.GetString(1),
        FullName = r.GetString(2),
        Email = r.GetString(3),
        PasswordHash = r.GetString(4),
        Phone = r.IsDBNull(5) ? null : r.GetString(5),
        Role = r.GetString(6),
        CreatedAt = r.GetDateTime(7),
    };
}
