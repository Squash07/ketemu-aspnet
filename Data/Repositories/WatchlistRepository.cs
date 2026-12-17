using Ketemu.Models;
using Npgsql;

namespace Ketemu.Data.Repositories;

/// <summary>All SQL for the watchlist table (saved items with a private note).</summary>
public class WatchlistRepository
{
    private readonly NpgsqlDataSource _db;

    public WatchlistRepository(NpgsqlDataSource db)
    {
        _db = db;
    }

    /// <summary>A user's saved items, most recently saved first.</summary>
    public async Task<List<WatchlistEntry>> ListByUserAsync(int userId)
    {
        await using var cmd = _db.CreateCommand(
            "SELECT " + ItemRepository.Columns + ", w.note, w.created_at " + ItemRepository.From +
            "JOIN watchlist w ON w.item_id = i.id WHERE w.user_id = @u ORDER BY w.created_at DESC, i.id DESC");
        cmd.Parameters.AddWithValue("u", userId);
        var list = new List<WatchlistEntry>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new WatchlistEntry
            {
                Item = ItemRepository.Read(r),
                Note = r.IsDBNull(21) ? null : r.GetString(21),
                CreatedAt = r.GetDateTime(22),
            });
        }
        return list;
    }

    public async Task<bool> IsWatchingAsync(int userId, int itemId)
    {
        await using var cmd = _db.CreateCommand("SELECT EXISTS (SELECT 1 FROM watchlist WHERE user_id = @u AND item_id = @item)");
        cmd.Parameters.AddWithValue("u", userId);
        cmd.Parameters.AddWithValue("item", itemId);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    /// <summary>Saves the item. Saving it twice does nothing.</summary>
    public async Task AddAsync(int userId, int itemId)
    {
        await using var cmd = _db.CreateCommand(
            "INSERT INTO watchlist (user_id, item_id) VALUES (@u, @item) ON CONFLICT (user_id, item_id) DO NOTHING");
        cmd.Parameters.AddWithValue("u", userId);
        cmd.Parameters.AddWithValue("item", itemId);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Returns false when the item is not in the watchlist.</summary>
    public async Task<bool> UpdateNoteAsync(int userId, int itemId, string? note)
    {
        await using var cmd = _db.CreateCommand("UPDATE watchlist SET note = @note WHERE user_id = @u AND item_id = @item");
        cmd.Parameters.AddWithValue("note", (object?)note ?? DBNull.Value);
        cmd.Parameters.AddWithValue("u", userId);
        cmd.Parameters.AddWithValue("item", itemId);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task RemoveAsync(int userId, int itemId)
    {
        await using var cmd = _db.CreateCommand("DELETE FROM watchlist WHERE user_id = @u AND item_id = @item");
        cmd.Parameters.AddWithValue("u", userId);
        cmd.Parameters.AddWithValue("item", itemId);
        await cmd.ExecuteNonQueryAsync();
    }
}
