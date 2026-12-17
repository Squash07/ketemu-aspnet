using Ketemu.Models;
using Npgsql;

namespace Ketemu.Data.Repositories;

/// <summary>All SQL for the categories table (R19).</summary>
public class CategoryRepository
{
    private const string Select =
        "SELECT c.id, c.name, c.icon, c.created_at, (SELECT count(*) FROM items i WHERE i.category_id = c.id) FROM categories c ";

    private readonly NpgsqlDataSource _db;

    public CategoryRepository(NpgsqlDataSource db)
    {
        _db = db;
    }

    /// <summary>All categories by name, with how many items use each one.</summary>
    public async Task<List<Category>> ListAllAsync()
    {
        await using var cmd = _db.CreateCommand(Select + "ORDER BY c.name");
        return await ReadAsync(cmd);
    }

    public async Task<Category?> FindByIdAsync(int id)
    {
        await using var cmd = _db.CreateCommand(Select + "WHERE c.id = @id");
        cmd.Parameters.AddWithValue("id", id);
        return (await ReadAsync(cmd)).FirstOrDefault();
    }

    public async Task<bool> ExistsAsync(int id)
    {
        await using var cmd = _db.CreateCommand("SELECT EXISTS (SELECT 1 FROM categories WHERE id = @id)");
        cmd.Parameters.AddWithValue("id", id);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    /// <summary>True when another category already has this name (case is ignored).</summary>
    public async Task<bool> NameTakenAsync(string name, int exceptId = 0)
    {
        await using var cmd = _db.CreateCommand("SELECT EXISTS (SELECT 1 FROM categories WHERE lower(name) = lower(@name) AND id <> @id)");
        cmd.Parameters.AddWithValue("name", name);
        cmd.Parameters.AddWithValue("id", exceptId);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task CreateAsync(string name, string icon)
    {
        await using var cmd = _db.CreateCommand("INSERT INTO categories (name, icon) VALUES (@name, @icon)");
        cmd.Parameters.AddWithValue("name", name);
        cmd.Parameters.AddWithValue("icon", icon);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateAsync(int id, string name, string icon)
    {
        await using var cmd = _db.CreateCommand("UPDATE categories SET name = @name, icon = @icon WHERE id = @id");
        cmd.Parameters.AddWithValue("name", name);
        cmd.Parameters.AddWithValue("icon", icon);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>The foreign key from items is RESTRICT, so this fails while items still use the category.</summary>
    public async Task DeleteAsync(int id)
    {
        await using var cmd = _db.CreateCommand("DELETE FROM categories WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<List<Category>> ReadAsync(NpgsqlCommand cmd)
    {
        var list = new List<Category>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new Category
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                Icon = r.GetString(2),
                CreatedAt = r.IsDBNull(3) ? DateTime.MinValue : r.GetDateTime(3),
                ItemCount = (int)r.GetInt64(4),
            });
        }
        return list;
    }
}
