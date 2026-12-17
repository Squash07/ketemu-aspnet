using Ketemu.Models;
using Npgsql;

namespace Ketemu.Data.Repositories;

/// <summary>All SQL for the comments table.</summary>
public class CommentRepository
{
    private const string Select =
        "SELECT cm.id, cm.item_id, cm.author_id, u.full_name, cm.body, cm.created_at, cm.updated_at " +
        "FROM comments cm JOIN users u ON u.id = cm.author_id ";

    private readonly NpgsqlDataSource _db;

    public CommentRepository(NpgsqlDataSource db)
    {
        _db = db;
    }

    /// <summary>The thread under an item, oldest first.</summary>
    public async Task<List<Comment>> ListByItemAsync(int itemId)
    {
        await using var cmd = _db.CreateCommand(Select + "WHERE cm.item_id = @item ORDER BY cm.created_at, cm.id");
        cmd.Parameters.AddWithValue("item", itemId);
        return await ListAsync(cmd);
    }

    public async Task<Comment?> FindByIdAsync(int id)
    {
        await using var cmd = _db.CreateCommand(Select + "WHERE cm.id = @id");
        cmd.Parameters.AddWithValue("id", id);
        return (await ListAsync(cmd)).FirstOrDefault();
    }

    public static async Task<int> CreateAsync(Tx t, int itemId, int authorId, string body)
    {
        await using var cmd = t.Command("INSERT INTO comments (item_id, author_id, body) VALUES (@item, @u, @body) RETURNING id");
        cmd.Parameters.AddWithValue("item", itemId);
        cmd.Parameters.AddWithValue("u", authorId);
        cmd.Parameters.AddWithValue("body", body);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task UpdateAsync(int id, string body)
    {
        await using var cmd = _db.CreateCommand("UPDATE comments SET body = @body, updated_at = now() WHERE id = @id");
        cmd.Parameters.AddWithValue("body", body);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var cmd = _db.CreateCommand("DELETE FROM comments WHERE id = @id");
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<List<Comment>> ListAsync(NpgsqlCommand cmd)
    {
        var list = new List<Comment>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new Comment
            {
                Id = r.GetInt32(0),
                ItemId = r.GetInt32(1),
                AuthorId = r.GetInt32(2),
                AuthorName = r.GetString(3),
                Body = r.GetString(4),
                CreatedAt = r.GetDateTime(5),
                UpdatedAt = r.GetDateTime(6),
            });
        }
        return list;
    }
}
