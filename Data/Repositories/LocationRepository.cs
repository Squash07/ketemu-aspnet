using Ketemu.Models;
using Npgsql;

namespace Ketemu.Data.Repositories;

/// <summary>All SQL for the locations table: campus places and SKK posts (R20).</summary>
public class LocationRepository
{
    private const string Select =
        "SELECT l.id, l.name, l.zone, l.is_skk_post, (SELECT count(*) FROM items i WHERE i.location_id = l.id) FROM locations l ";

    private readonly NpgsqlDataSource _db;

    public LocationRepository(NpgsqlDataSource db)
    {
        _db = db;
    }

    /// <summary>All places by name, for the report form and the board filter.</summary>
    public Task<List<Location>> ListAllAsync() => ListAsync(Select + "ORDER BY l.name");

    /// <summary>SKK posts first, then the rest, for the admin table.</summary>
    public Task<List<Location>> ListForAdminAsync() => ListAsync(Select + "ORDER BY l.is_skk_post DESC, l.name");

    public Task<List<Location>> ListPostsAsync() => ListAsync(Select + "WHERE l.is_skk_post ORDER BY l.name");

    public async Task<Location?> FindByIdAsync(int id)
    {
        await using var cmd = _db.CreateCommand(Select + "WHERE l.id = @id");
        cmd.Parameters.AddWithValue("id", id);
        return (await ReadAsync(cmd)).FirstOrDefault();
    }

    public async Task<bool> NameTakenAsync(string name, int exceptId = 0)
    {
        await using var cmd = _db.CreateCommand("SELECT EXISTS (SELECT 1 FROM locations WHERE lower(name) = lower(@name) AND id <> @id)");
        cmd.Parameters.AddWithValue("name", name);
        cmd.Parameters.AddWithValue("id", exceptId);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task CreateAsync(string name, string? zone, bool skkPost)
    {
        await using var cmd = _db.CreateCommand("INSERT INTO locations (name, zone, is_skk_post) VALUES (@name, @zone, @post)");
        AddFields(cmd, name, zone, skkPost);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateAsync(int id, string name, string? zone, bool skkPost)
    {
        await using var cmd = _db.CreateCommand("UPDATE locations SET name = @name, zone = @zone, is_skk_post = @post WHERE id = @id");
        AddFields(cmd, name, zone, skkPost);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Items reported here block the delete (RESTRICT); items held here and claims that meet here lose the post (SET NULL).</summary>
    public async Task DeleteAsync(int id)
    {
        await using var cmd = _db.CreateCommand("DELETE FROM locations WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Items that this post is holding.</summary>
    public async Task<int> CountHeldItemsAsync(int id)
    {
        await using var cmd = _db.CreateCommand("SELECT count(*) FROM items WHERE held_at_id = @id");
        cmd.Parameters.AddWithValue("id", id);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    private static void AddFields(NpgsqlCommand cmd, string name, string? zone, bool skkPost)
    {
        cmd.Parameters.AddWithValue("name", name);
        cmd.Parameters.AddWithValue("zone", (object?)zone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("post", skkPost);
    }

    private async Task<List<Location>> ListAsync(string sql)
    {
        await using var cmd = _db.CreateCommand(sql);
        return await ReadAsync(cmd);
    }

    private static async Task<List<Location>> ReadAsync(NpgsqlCommand cmd)
    {
        var list = new List<Location>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new Location
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                Zone = r.IsDBNull(2) ? null : r.GetString(2),
                IsSkkPost = r.GetBoolean(3),
                ItemCount = (int)r.GetInt64(4),
            });
        }
        return list;
    }
}
